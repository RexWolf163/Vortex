using System;
using System.Collections.Generic;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Метаданные одного экземпляра баффа: значения по номерам ключей и таблица имён ключей (несохраняемые привязки,
    /// ставит связывание) и сырьё сохранения. Только состояние: правила чтения, записи и разбора сохранения —
    /// итерация 5.
    /// </summary>
    /// <remarks>
    /// В сохранении (отклонение О-26) — массив записей «имя ключа + <see cref="KeySeparator"/> + строка сохранения
    /// <see cref="MetaValue"/>». До связывания сохранение отдаёт сырьё как есть, после — собирает записи из заданных
    /// значений в порядке номеров. Сеттер сохранения только складывает сырьё и сбрасывает связывание: разбор
    /// (необъявленные ключи, недостающие, повторы) — при связывании правилами баффов, не здесь — сериализатор глотает
    /// исключения сеттера.
    /// </remarks>
    [POCO]
    public sealed class BuffMetadata
    {
        /// <summary>Разделитель имени ключа и строки значения в записи сохранения; в именах ключей запрещён</summary>
        public const char KeySeparator = '=';

        private string[] _raw = new string[0];
        private string[] _keyNames;

        /// <summary>Значения по номерам ключей — несохраняемая привязка; до связывания — null</summary>
        internal MetaValue[] Values;

        /// <summary>Пустые метаданные без связывания</summary>
        public BuffMetadata()
        {
        }

        /// <summary>Имена ключей по номерам — несохраняемая привязка; до связывания — null</summary>
        public IReadOnlyList<string> KeyNames => _keyNames;

        /// <summary>Метаданные связаны с таблицей имён ключей описания</summary>
        public bool IsBound => _keyNames != null;

        /// <summary>Сырьё сохранения — записи как загружены; для связывания</summary>
        internal IReadOnlyList<string> Raw => _raw;

        /// <summary>
        /// Записи сохранения; не null. До связывания — сырьё как есть; после — записи заданных значений в порядке номеров.
        /// Запись складывает сырьё и сбрасывает связывание.
        /// </summary>
        [IsPOCO]
        internal string[] Saved
        {
            get => IsBound ? Collect() : _raw;
            set
            {
                _raw = value ?? new string[0];
                _keyNames = null;
                Values = null;
            }
        }

        /// <summary>
        /// Связать с таблицей имён ключей описания и массивом значений по тем же номерам
        /// </summary>
        /// <param name="keyNames">Имена ключей по номерам</param>
        /// <param name="values">Значения по номерам</param>
        /// <exception cref="ArgumentException">Длины таблицы имён и значений различаются</exception>
        /// <remarks>После связывания сырьё отбрасывается — источник значений один (массив значений).</remarks>
        internal void Bind(string[] keyNames, MetaValue[] values)
        {
            if (keyNames == null || values == null || keyNames.Length != values.Length)
                throw new ArgumentException("Таблица имён ключей и значения метаданных не совпадают по длине.");
            _keyNames = keyNames;
            Values = values;
            _raw = new string[0];
        }

        private string[] Collect()
        {
            var count = 0;
            for (var i = 0; i < Values.Length; i++)
                if (Values[i].IsSet)
                    count++;
            var records = new string[count];
            var next = 0;
            for (var i = 0; i < Values.Length; i++)
                if (Values[i].IsSet)
                    records[next++] = _keyNames[i] + KeySeparator + Values[i].ToSaveString();
            return records;
        }
    }
}
