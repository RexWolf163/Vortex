using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.Extensions.LogicExtensions;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Основной индекс боя — порядок пешек и поиск: записи по номерам, по пешке и по сторонам. Внутреннее хранилище
    /// пишет только контроллер боя — по шагам загрузки (при рождении запись получает только готовая пешка, при
    /// загрузке из снимка — каждая до подготовки) и очищая при выключении боя; снаружи — виды только для чтения.
    /// Добавления, снятия и выдачи номера здесь нет.
    /// </summary>
    /// <remarks>
    /// Виды живые: во время загрузки их не перебирают через шаг процесса — состав меняется между шагами. После
    /// загрузки состав не меняется. Номера подряд с 0, сторона 0 первой — по устройству писателя.
    /// </remarks>
    public sealed class BattleIndex
    {
        private static readonly IReadOnlyList<BattlePawnEntry> NoEntries =
            new ReadOnlyCollection<BattlePawnEntry>(new BattlePawnEntry[0]);

        private readonly IReadOnlyList<BattlePawnEntry>[] _sideViews;

        /// <summary>Пустой индекс</summary>
        internal BattleIndex()
        {
            Ordered = new List<BattlePawnEntry>();
            ByPawn = new Dictionary<BasePawn, BattlePawnEntry>(ReferenceEqualityComparer.Instance);
            Sides = new[] { new List<BattlePawnEntry>(), new List<BattlePawnEntry>() };
            All = new ReadOnlyCollection<BattlePawnEntry>(Ordered);
            _sideViews = new IReadOnlyList<BattlePawnEntry>[]
            {
                new ReadOnlyCollection<BattlePawnEntry>(Sides[0]), new ReadOnlyCollection<BattlePawnEntry>(Sides[1])
            };
        }

        /// <summary>Число записей</summary>
        public int Count => Ordered.Count;

        /// <summary>Все записи в порядке номеров — вид только для чтения</summary>
        public IReadOnlyList<BattlePawnEntry> All { get; }

        /// <summary>Записи в порядке номеров — хранилище писателя</summary>
        internal List<BattlePawnEntry> Ordered { get; }

        /// <summary>Записи по пешке, сравнение по ссылке — хранилище писателя</summary>
        internal Dictionary<BasePawn, BattlePawnEntry> ByPawn { get; }

        /// <summary>Записи сторон 0 и 1 в порядке номеров — хранилище писателя</summary>
        internal List<BattlePawnEntry>[] Sides { get; }

        /// <summary>Запись по номеру</summary>
        /// <param name="number">Номер в индексе</param>
        /// <returns>Запись; null — номера нет</returns>
        public BattlePawnEntry GetByNumber(int number) =>
            number >= 0 && number < Ordered.Count ? Ordered[number] : null;

        /// <summary>Запись по пешке</summary>
        /// <param name="pawn">Пешка</param>
        /// <returns>Запись; null — пешки в индексе нет</returns>
        public BattlePawnEntry GetByPawn(BasePawn pawn) =>
            pawn != null && ByPawn.TryGetValue(pawn, out var entry) ? entry : null;

        /// <summary>Записи стороны в порядке номеров — вид только для чтения</summary>
        /// <param name="side">Сторона: 0 — игрока, 1 — противника</param>
        /// <returns>Записи стороны; сторона вне 0 и 1 — пусто</returns>
        public IReadOnlyList<BattlePawnEntry> GetSide(int side) =>
            side == 0 || side == 1 ? _sideViews[side] : NoEntries;
    }
}
