using Vortex.BattleSystem.BuffSystemV2.Model;

namespace Vortex.BattleSystem.BuffSystemV2.Logics
{
    /// <summary>
    /// Доступ логики баффа к своему экземпляру на время одного вызова: экземпляр и карты «локальный номер ключа
    /// логики → индекс в метаданных экземпляра» для своих и читаемых чужих ключей. Передаётся по <c>in</c>, не
    /// хранится (отклонение О-19). Контекста и операций здесь нет; строят состояние только правила баффов. Не
    /// сохраняется.
    /// </summary>
    public readonly struct BuffLogicState
    {
        /// <summary>
        /// Состояние доступа
        /// </summary>
        /// <param name="instance">Экземпляр баффа</param>
        /// <param name="ownKeyMap">Карта своих ключей: локальный номер → индекс метаданных</param>
        /// <param name="foreignKeyMap">Карта чужих ключей: локальный номер → индекс метаданных</param>
        internal BuffLogicState(BuffInstance instance, int[] ownKeyMap, int[] foreignKeyMap)
        {
            Instance = instance;
            OwnKeyMap = ownKeyMap;
            ForeignKeyMap = foreignKeyMap;
        }

        /// <summary>Экземпляр баффа</summary>
        public BuffInstance Instance { get; }

        /// <summary>Карта своих ключей: локальный номер → индекс метаданных</summary>
        internal int[] OwnKeyMap { get; }

        /// <summary>Карта читаемых чужих ключей: локальный номер → индекс метаданных</summary>
        internal int[] ForeignKeyMap { get; }
    }
}
