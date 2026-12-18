using Vortex.BattleSystem.CoreV2.Abstractions;

namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Результат построения описания баффа: таблица имён ключей метаданных, карты «локальный номер ключа → индекс
    /// значения» по слотам, признак «модификаторы вне боя» и капсула описания. Неизменяем после конструктора;
    /// строят правила баффов. Позиция слота: основной список — <c>0..Logics.Count-1</c>, слот «вне боя» —
    /// <c>Logics.Count</c>. Не сохраняется.
    /// </summary>
    internal sealed class BuiltBuffDefinition
    {
        /// <summary>
        /// Построенное описание
        /// </summary>
        /// <param name="keyNames">Имена ключей метаданных по индексу значения — общая таблица всех экземпляров</param>
        /// <param name="ownKeyMaps">По позиции слота: локальный номер своего ключа → индекс значения</param>
        /// <param name="foreignKeyMaps">По позиции слота: локальный номер читаемого чужого ключа → индекс значения</param>
        /// <param name="modifiersOutOfBattle">Модификаторы баффа участвуют в пересчёте вне боя</param>
        /// <param name="capsule">Капсула описания — создаётся один раз</param>
        internal BuiltBuffDefinition(string[] keyNames, int[][] ownKeyMaps, int[][] foreignKeyMaps,
            bool modifiersOutOfBattle, Capsule capsule)
        {
            KeyNames = keyNames;
            OwnKeyMaps = ownKeyMaps;
            ForeignKeyMaps = foreignKeyMaps;
            ModifiersOutOfBattle = modifiersOutOfBattle;
            Capsule = capsule;
        }

        /// <summary>Имена ключей метаданных по индексу значения</summary>
        internal string[] KeyNames { get; }

        /// <summary>По позиции слота: локальный номер своего ключа → индекс значения</summary>
        internal int[][] OwnKeyMaps { get; }

        /// <summary>По позиции слота: локальный номер читаемого чужого ключа → индекс значения</summary>
        internal int[][] ForeignKeyMaps { get; }

        /// <summary>Модификаторы баффа участвуют в пересчёте вне боя</summary>
        internal bool ModifiersOutOfBattle { get; }

        /// <summary>Капсула описания</summary>
        internal Capsule Capsule { get; }
    }
}
