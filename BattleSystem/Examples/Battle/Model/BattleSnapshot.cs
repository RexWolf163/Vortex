using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Снимок боя — согласованное состояние боя на простое ImpactWave в формате сохранения: этап, победитель, записи
    /// пешек, состояние хода от его поставщика, зерно и журнал бросков, расширения модели боя. Закрыт от внешних
    /// читателей: снаружи бой отдаёт его только строкой сохранения. Выбора, какой снимок отдавать, упаковки в строку
    /// и проверки загруженного здесь нет.
    /// </summary>
    /// <remarks>
    /// Формат сохранения: имя типа, пространство имён, сборка и имена свойств (<c>State</c>, <c>Winner</c>,
    /// <c>EntriesData</c>, <c>TurnState</c>, <c>Seed</c>, <c>JournalData</c>, <c>ExtensionsData</c>), а также типы
    /// и свойства самих расширений не переименовывать и не переносить. Этап — только
    /// <see cref="BattleState.Battle"/> (победитель −1) или <see cref="BattleState.EndGame"/> (победитель 0 или 1);
    /// загруженные значения проверяет загрузка боя.
    /// </remarks>
    [POCO]
    internal sealed class BattleSnapshot
    {
        /// <summary>Пустой снимок — для сериализатора</summary>
        public BattleSnapshot()
        {
        }

        /// <summary>Снимок боя; списки записей копируются</summary>
        /// <param name="state">Этап боя</param>
        /// <param name="winner">Номер стороны-победителя; −1 — исхода нет</param>
        /// <param name="entries">Записи пешек в порядке номеров</param>
        /// <param name="turnState">Состояние хода строкой поставщика; null — слот пуст</param>
        /// <param name="seed">Зерно бросков</param>
        /// <param name="journal">Журнал бросков по порядку</param>
        /// <param name="extensions">Копии расширений модели боя: снимок берёт массив себе</param>
        internal BattleSnapshot(BattleState state, int winner, IReadOnlyList<BattleSnapshotEntry> entries,
            string turnState, int seed, IReadOnlyList<RollRecord> journal, IBattleExtension[] extensions)
        {
            ExtensionsData = extensions;
            State = state;
            Winner = winner;
            EntriesData = new BattleSnapshotEntry[entries.Count];
            for (var i = 0; i < EntriesData.Length; i++)
                EntriesData[i] = entries[i];
            TurnState = turnState;
            Seed = seed;
            JournalData = new RollRecord[journal.Count];
            for (var i = 0; i < JournalData.Length; i++)
                JournalData[i] = journal[i];
        }

        /// <summary>Этап боя</summary>
        public BattleState State { get; private set; }

        /// <summary>Номер стороны-победителя: 0 или 1 в конце игры; −1 — исхода нет</summary>
        public int Winner { get; private set; }

        /// <summary>
        /// Записи пешек в порядке номеров — обёртка только для чтения над хранилищем, строится при каждом чтении; нет —
        /// null
        /// </summary>
        public IReadOnlyList<BattleSnapshotEntry> Entries =>
            EntriesData == null ? null : Array.AsReadOnly(EntriesData);

        /// <summary>Состояние хода строкой поставщика; null — слот пуст</summary>
        public string TurnState { get; private set; }

        /// <summary>Зерно бросков на момент снимка</summary>
        public int Seed { get; private set; }

        /// <summary>Журнал бросков по порядку — обёртка только для чтения над хранилищем; нет — null</summary>
        public IReadOnlyList<RollRecord> Journal => JournalData == null ? null : Array.AsReadOnly(JournalData);

        /// <summary>
        /// Расширения модели боя; элемент null — модель не распознана. Хранилища нет — без расширений
        /// </summary>
        public IReadOnlyList<IBattleExtension> Extensions => ExtensionsData ?? new IBattleExtension[0];

        /// <summary>Расширения модели боя — хранилище для сериализатора</summary>
        [IsPOCO]
        private IBattleExtension[] ExtensionsData { get; set; }

        /// <summary>Журнал бросков — хранилище для сериализатора</summary>
        [IsPOCO]
        private RollRecord[] JournalData { get; set; }

        /// <summary>Записи пешек — хранилище для сериализатора</summary>
        [IsPOCO]
        private BattleSnapshotEntry[] EntriesData { get; set; }
    }
}
