using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.Pawn.Model
{
    /// <summary>
    /// Общее ядро состояния боевой пешки: имя (id), ключ класса, уровень и значения волновых параметров по ключам карты
    /// (×100) — значение для расчётов: при рождении — чистая база (игровое равно ей), в сохранении — игровое; у ресурса
    /// — текущее. Значений в моменте, чистых значений сохранения и черт здесь нет.
    /// </summary>
    /// <remarks>
    /// Входит в формат сохранения боя вложенным объектом <see cref="PawnSaveData"/>: имя типа, пространство имён,
    /// сборка и имена свойств (в том числе хранилища <c>ValuesData</c>) — формат сейва, не переименовывать и не
    /// переносить. Создаёт ядро только пакет Pawn. Данные не проверены: проверяют их правила значений Pawn при рождении
    /// и загрузке.
    /// </remarks>
    [POCO]
    public sealed class PawnCore
    {
        /// <summary>Пустое ядро — для сериализатора</summary>
        public PawnCore()
        {
        }

        /// <summary>Ядро состояния; значения копируются, отсутствие значений сохраняется как отсутствие</summary>
        /// <param name="id">Имя пешки</param>
        /// <param name="classKey">Ключ класса</param>
        /// <param name="level">Уровень</param>
        /// <param name="values">Значения по ключам карты ×100</param>
        internal PawnCore(string id, string classKey, int level, IReadOnlyDictionary<string, long> values)
        {
            Id = id;
            ClassKey = classKey;
            Level = level;
            if (values == null)
                return;

            ValuesData = new Dictionary<string, long>(values.Count, StringComparer.Ordinal);
            foreach (var pair in values)
                ValuesData.Add(pair.Key, pair.Value);
        }

        /// <summary>Имя пешки — для журналов и строкового представления</summary>
        public string Id { get; private set; }

        /// <summary>Ключ класса; непрозрачен для пакета</summary>
        public string ClassKey { get; private set; }

        /// <summary>Уровень, с которым пешка вышла в бой; не меньше 1</summary>
        public int Level { get; private set; }

        /// <summary>
        /// Значения для расчётов по ключам карты ×100 — обёртка только для чтения над хранилищем, строится при каждом
        /// чтении; значений нет — null
        /// </summary>
        public IReadOnlyDictionary<string, long> Values =>
            ValuesData == null ? null : new ReadOnlyDictionary<string, long>(ValuesData);

        /// <summary>Значения — хранилище для сериализатора</summary>
        [IsPOCO]
        private Dictionary<string, long> ValuesData { get; set; }
    }
}
