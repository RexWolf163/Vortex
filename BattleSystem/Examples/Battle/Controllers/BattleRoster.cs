using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Список доступных пешек боя для основы и приёмник фактов расчёта: доступные — фильтр индекса по этапу (в
    /// «загрузке» все записи и рождающаяся пешка, иначе записи без изгнанных) и Наблюдатель, пока он есть; кэш,
    /// перестраивается только явным вызовом боя после изменения индекса, рождающейся пешки, Наблюдателя, изгнания и
    /// выхода из «загрузки»; фаза — «рождение» в
    /// «загрузке», иначе «бой»; факт уходит подписчикам шины. Один экземпляр на домен.
    /// </summary>
    /// <remarks>
    /// Регистрирует и снимает список в основе машина состояний. Приём факта вызывается изнутри кадра логики и
    /// исключений не выпускает: исключение подписчика ведёт бой в «Отказ» после рассылки.
    /// </remarks>
    internal sealed class BattleRoster : IPawnRoster, IFactSink
    {
        /// <summary>Единственный экземпляр</summary>
        internal static readonly BattleRoster Instance = new();

        private readonly List<BasePawn> _pawns = new();

        private BattleRoster()
        {
            Pawns = _pawns.AsReadOnly();
        }

        /// <summary>Доступные пешки — без пустых и повторов</summary>
        public IReadOnlyList<BasePawn> Pawns { get; }

        /// <summary>Приёмник фактов — сам список</summary>
        public IFactSink FactSink => this;

        /// <summary>Фаза: «рождение» в «загрузке», иначе «бой»</summary>
        public object Phase => BattleController.Data.State == BattleState.Loading
            ? ExampleRosterPhases.Birth
            : ExampleRosterPhases.Battle;

        /// <summary>
        /// Перестроить доступные пешки — фильтр индекса по этапу: в «загрузке» все записи (каждая пешка проходит
        /// подготовку, изгнанная тоже) и рождающаяся пешка, пока она есть; в остальных этапах — записи без изгнанных.
        /// Наблюдатель — во всех этапах, пока он есть: основа ставит каждый корень на весь список, поэтому он участник
        /// каждого кадра
        /// </summary>
        internal void Rebuild()
        {
            _pawns.Clear();
            var data = BattleController.Data;
            var loading = data.State == BattleState.Loading;
            var all = data.Index.All;
            for (var i = 0; i < all.Count; i++)
                if (loading || !all[i].IsExiled)
                    _pawns.Add(all[i].Pawn);
            if (loading && data.BirthingPawn != null)
                _pawns.Add(data.BirthingPawn);
            if (data.Observer != null)
                _pawns.Add(data.Observer);
        }

        /// <summary>Очистить доступные пешки</summary>
        internal void Clear() => _pawns.Clear();

        /// <summary>Факт расчёта — подписчикам шины; исключение подписчика — «Отказ» после рассылки</summary>
        /// <param name="fact">Объект факта</param>
        void IFactSink.Record(object fact)
        {
            try
            {
                BattleStateMachine.Step(() =>
                {
                    var exception = BattleBus.NotifyFact(fact);
                    if (exception != null)
                        BattleFaultController.Fail(BattleFailureSource.BattleException,
                            "подписчик факта боя бросил исключение", exception);
                });
            }
            catch (Exception exception)
            {
                BattleTools.Error($"Приём факта боя прерван исключением: {exception}");
            }
        }
    }
}
