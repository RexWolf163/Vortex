using System;
using System.Text;
using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Controllers;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Операции метаданных экземпляра (ТЗ 1.2; И-М1; отклонения О-19, О-26, О-55): связывание по сырью сохранения
    /// (необъявленные ключи — предупреждение в лог, недостающие — «не задано», повтор ключа и битая запись —
    /// исключение) и пустое связывание; чтение своих и объявленных чужих ключей логикой («задано?» без исключения,
    /// число из нечисловой строки — исключение с именем ключа); запись своего ключа по матрице записи; поэлементная
    /// копия значений и снимок.
    /// </summary>
    /// <remarks>
    /// Чужой ключ записать невозможно по построению: запись идёт только через карту своих ключей. Значения
    /// (<c>Values</c>) пишут только связывание и эти операции; длина не меняется. Поиска описания, капсулы, клапана и
    /// силы здесь нет. Запись в расчёте не выделяет памяти. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class BuffMetadataController
    {
        /// <summary>
        /// Связать метаданные по сырью сохранения с таблицей имён ключей построенного описания. Необъявленные ключи
        /// отбрасываются с одним предупреждением в лог на связывание; недостающие — «не задано». Порог лога для
        /// предупреждения не проверяется: у <c>Log.Print</c> нет проверки уровня — текст строится, только если
        /// необъявленные ключи есть
        /// </summary>
        /// <param name="meta">Метаданные экземпляра</param>
        /// <param name="keyNames">Таблица имён ключей построенного описания</param>
        /// <param name="instanceId">Id экземпляра — для текстов отказа и предупреждения</param>
        /// <exception cref="InvalidOperationException">Уже связаны; запись без имени или разделителя; ключ повторяется;
        /// строка значения не разбирается</exception>
        internal static void BindFromRaw(this BuffMetadata meta, string[] keyNames, string instanceId)
        {
            RequireUnbound(meta, instanceId);
            var raw = meta.Raw;
            var values = new MetaValue[keyNames.Length];
            StringBuilder undeclared = null;
            for (var i = 0; i < raw.Count; i++)
            {
                var record = raw[i];
                var separator = record == null ? -1 : record.IndexOf(BuffMetadata.KeySeparator);
                if (separator <= 0)
                    throw new InvalidOperationException(
                        $"Метаданные экземпляра «{instanceId}»: битая запись сохранения «{record}».");
                var name = record.Substring(0, separator);
                var index = IndexOf(keyNames, name);
                if (index < 0)
                {
                    undeclared ??= new StringBuilder();
                    undeclared.Append(undeclared.Length == 0 ? string.Empty : ", ").Append(name);
                    continue;
                }

                if (values[index].IsSet)
                    throw new InvalidOperationException(
                        $"Метаданные экземпляра «{instanceId}»: ключ «{name}» повторяется в сохранении.");
                values[index] = Parse(record.Substring(separator + 1), name, instanceId);
            }

            meta.Bind(keyNames, values);
            if (undeclared != null)
                Log.Print(LogLevel.Warning,
                    $"Метаданные экземпляра баффа «{instanceId}»: отброшены необъявленные ключи: {undeclared}.", null);
        }

        /// <summary>
        /// Связать пустые метаданные нового экземпляра — все значения «не задано»
        /// </summary>
        /// <param name="meta">Метаданные экземпляра</param>
        /// <param name="keyNames">Таблица имён ключей построенного описания</param>
        /// <exception cref="InvalidOperationException">Уже связаны</exception>
        internal static void BindEmpty(this BuffMetadata meta, string[] keyNames)
        {
            RequireUnbound(meta, null);
            meta.Bind(keyNames, new MetaValue[keyNames.Length]);
        }

        /// <summary>
        /// Поэлементно скопировать значения на место (заливка показанного экземпляра)
        /// </summary>
        /// <param name="target">Метаданные-приёмник</param>
        /// <param name="source">Метаданные-источник</param>
        /// <returns>Хотя бы одно значение изменилось</returns>
        /// <exception cref="InvalidOperationException">Не связаны или таблицы имён ключей различны</exception>
        internal static bool CopyValues(this BuffMetadata target, BuffMetadata source)
        {
            if (!target.IsBound || !source.IsBound || !ReferenceEquals(target.KeyNames, source.KeyNames))
                throw new InvalidOperationException(
                    "Копия метаданных: метаданные не связаны или связаны с разными описаниями.");
            var changed = false;
            var to = target.Values;
            var from = source.Values;
            for (var i = 0; i < to.Length; i++)
            {
                if (to[i] == from[i])
                    continue;
                to[i] = from[i];
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// Снимок метаданных: новый массив значений поэлементно, общая таблица имён ключей
        /// </summary>
        /// <param name="source">Метаданные-источник</param>
        /// <param name="keyNames">Таблица имён ключей построенного описания — та же, что у источника</param>
        /// <exception cref="InvalidOperationException">Источник не связан или таблица имён другая</exception>
        internal static BuffMetadata Snapshot(this BuffMetadata source, string[] keyNames)
        {
            if (!source.IsBound || !ReferenceEquals(source.KeyNames, keyNames))
                throw new InvalidOperationException(
                    "Снимок метаданных: метаданные не связаны или связаны с другим описанием.");
            var values = new MetaValue[source.Values.Length];
            for (var i = 0; i < values.Length; i++)
                values[i] = source.Values[i];
            var copy = new BuffMetadata();
            copy.Bind(keyNames, values);
            return copy;
        }

        /// <summary>
        /// Прочитать свой ключ: «задано?» без исключения
        /// </summary>
        /// <param name="state">Состояние доступа логики</param>
        /// <param name="localKey">Локальный номер своего ключа (позиция в объявлении логики)</param>
        /// <param name="value">Значение; не задано — <c>default</c></param>
        /// <returns>Значение задано</returns>
        /// <exception cref="ArgumentOutOfRangeException">Номер вне объявления</exception>
        /// <exception cref="InvalidOperationException">Метаданные не связаны</exception>
        public static bool TryReadOwn(this in BuffLogicState state, int localKey, out MetaValue value)
        {
            value = Read(state, state.OwnKeyMap, localKey, out _);
            return value.IsSet;
        }

        /// <summary>
        /// Прочитать объявленный чужой ключ: «задано?» без исключения
        /// </summary>
        /// <param name="state">Состояние доступа логики</param>
        /// <param name="localKey">Локальный номер чужого ключа (позиция в объявлении логики)</param>
        /// <param name="value">Значение; не задано — <c>default</c></param>
        /// <returns>Значение задано</returns>
        /// <exception cref="ArgumentOutOfRangeException">Номер вне объявления</exception>
        /// <exception cref="InvalidOperationException">Метаданные не связаны</exception>
        public static bool TryReadForeign(this in BuffLogicState state, int localKey, out MetaValue value)
        {
            value = Read(state, state.ForeignKeyMap, localKey, out _);
            return value.IsSet;
        }

        /// <summary>
        /// Свой ключ задан
        /// </summary>
        /// <param name="state">Состояние доступа логики</param>
        /// <param name="localKey">Локальный номер своего ключа</param>
        /// <exception cref="ArgumentOutOfRangeException">Номер вне объявления</exception>
        /// <exception cref="InvalidOperationException">Метаданные не связаны</exception>
        public static bool HasOwn(this in BuffLogicState state, int localKey) =>
            Read(state, state.OwnKeyMap, localKey, out _).IsSet;

        /// <summary>
        /// Объявленный чужой ключ задан
        /// </summary>
        /// <param name="state">Состояние доступа логики</param>
        /// <param name="localKey">Локальный номер чужого ключа</param>
        /// <exception cref="ArgumentOutOfRangeException">Номер вне объявления</exception>
        /// <exception cref="InvalidOperationException">Метаданные не связаны</exception>
        public static bool HasForeign(this in BuffLogicState state, int localKey) =>
            Read(state, state.ForeignKeyMap, localKey, out _).IsSet;

        /// <summary>
        /// Прочитать свой ключ числом. Сначала — <see cref="HasOwn"/>: «не задано» — исключение
        /// </summary>
        /// <param name="state">Состояние доступа логики</param>
        /// <param name="localKey">Локальный номер своего ключа</param>
        /// <exception cref="ArgumentOutOfRangeException">Номер вне объявления</exception>
        /// <exception cref="InvalidOperationException">Метаданные не связаны или значение не задано</exception>
        /// <exception cref="FormatException">Строка не является числом (с именем ключа)</exception>
        public static int ReadOwnInt(this in BuffLogicState state, int localKey) =>
            ReadInt(state, state.OwnKeyMap, localKey);

        /// <summary>
        /// Прочитать объявленный чужой ключ числом. Сначала — <see cref="HasForeign"/>: «не задано» — исключение
        /// </summary>
        /// <param name="state">Состояние доступа логики</param>
        /// <param name="localKey">Локальный номер чужого ключа</param>
        /// <exception cref="ArgumentOutOfRangeException">Номер вне объявления</exception>
        /// <exception cref="InvalidOperationException">Метаданные не связаны или значение не задано</exception>
        /// <exception cref="FormatException">Строка не является числом (с именем ключа)</exception>
        public static int ReadForeignInt(this in BuffLogicState state, int localKey) =>
            ReadInt(state, state.ForeignKeyMap, localKey);

        /// <summary>
        /// Записать свой ключ (И-М1). Допустимо во всех видах обращения, кроме проходов пересчёта (матрица записи)
        /// </summary>
        /// <param name="state">Состояние доступа логики</param>
        /// <param name="call">Вход текущего обращения</param>
        /// <param name="localKey">Локальный номер своего ключа</param>
        /// <param name="value">Значение; «не задано» записать нельзя</param>
        /// <exception cref="InvalidOperationException">Вид обращения не допускает записи; метаданные не
        /// связаны</exception>
        /// <exception cref="ArgumentException">Значение «не задано» (<c>default</c>)</exception>
        /// <exception cref="ArgumentOutOfRangeException">Номер вне объявления</exception>
        public static void WriteOwn(this in BuffLogicState state, in CapsuleCall call, int localKey,
            in MetaValue value)
        {
            CallWriteMatrix.RequireOwnState(call.Context);
            if (!value.IsSet)
                throw new ArgumentException("Запись метаданных: значение не задано (default).", nameof(value));
            Read(state, state.OwnKeyMap, localKey, out var index);
            state.Instance.Metadata.Values[index] = value;
        }

        private static MetaValue Read(in BuffLogicState state, int[] map, int localKey, out int index)
        {
            if (localKey < 0 || localKey >= map.Length)
                throw new ArgumentOutOfRangeException(nameof(localKey), localKey,
                    "Номер ключа метаданных вне объявления логики.");
            var meta = state.Instance.Metadata;
            if (!meta.IsBound)
                throw new InvalidOperationException(
                    $"Метаданные экземпляра «{state.Instance.Id}» не связаны с описанием.");
            index = map[localKey];
            return meta.Values[index];
        }

        private static int ReadInt(in BuffLogicState state, int[] map, int localKey)
        {
            var value = Read(state, map, localKey, out var index);
            if (!value.IsSet)
                throw new InvalidOperationException(
                    $"Метаданные «{state.Instance.Metadata.KeyNames[index]}»: значение не задано.");
            if (!value.HasNumber)
                throw new FormatException(
                    $"Метаданные «{state.Instance.Metadata.KeyNames[index]}»: значение «{value.AsString()}» не является числом.");
            return value.AsInt();
        }

        private static MetaValue Parse(string saved, string name, string instanceId)
        {
            try
            {
                return MetaValue.FromSaveString(saved);
            }
            catch (FormatException e)
            {
                throw new InvalidOperationException(
                    $"Метаданные экземпляра «{instanceId}»: ключ «{name}» — строка значения не разбирается.", e);
            }
        }

        private static void RequireUnbound(BuffMetadata meta, string instanceId)
        {
            if (meta.IsBound)
                throw new InvalidOperationException($"Метаданные экземпляра «{instanceId}» уже связаны.");
        }

        private static int IndexOf(string[] names, string name)
        {
            for (var i = 0; i < names.Length; i++)
                if (string.Equals(names[i], name, StringComparison.Ordinal))
                    return i;
            return -1;
        }
    }
}
