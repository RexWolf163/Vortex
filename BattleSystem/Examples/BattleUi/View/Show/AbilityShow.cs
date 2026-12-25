using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Show
{
    /// <summary>
    /// Показ применения способности: кто применил, что и чем кончилось для каждой цели. Копия итога расчёта — бой к
    /// моменту показа уже ушёл дальше. У каждого применения свой объект: ссылка отличает одно применение от другого
    /// </summary>
    /// <remarks>
    /// Живёт в <see cref="BattleShowBus"/>: создаётся завершённым применением, закрывается концом анимации, новым
    /// применением или выходом из боя. Закрытый показ остаётся последним до следующего — места его целей ещё нужны
    /// анимации, которая возвращает пешку. В сохранение не попадает
    /// </remarks>
    public sealed class AbilityShow
    {
        /// <summary>Применивший</summary>
        public ExamplePawn Caster { get; }

        /// <summary>Способность — guid её записи</summary>
        public string AbilityId { get; }

        /// <summary>Цели в порядке первого касания расчётом</summary>
        public IReadOnlyList<AbilityShowTarget> Targets { get; }

        /// <summary>
        /// Изменение здоровья применившего ценой способности и вампиризмом, со знаком, ×100. Попаданием не считается
        /// </summary>
        public long OwnHealthChange { get; }

        /// <summary>Сколько здоровья применивший вернул нанесённым уроном — часть <see cref="OwnHealthChange"/>, ×100</summary>
        public long OwnHeal { get; }

        /// <summary>Анимация применившего началась</summary>
        public bool IsStarted { get; internal set; }

        /// <summary>Изменение здоровья применившего уже на экране</summary>
        public bool IsOwnChangeShown { get; internal set; }

        /// <summary>Показ окончен: всё, что случилось, показано</summary>
        public bool IsClosed { get; internal set; }

        internal AbilityShow(ExamplePawn caster, string abilityId, IReadOnlyList<AbilityShowTarget> targets,
            long ownHealthChange, long ownHeal)
        {
            Caster = caster;
            AbilityId = abilityId;
            Targets = targets;
            OwnHealthChange = ownHealthChange;
            OwnHeal = ownHeal;
        }

        /// <summary>
        /// Пешку применение уже изменило, но на экране этого ещё нет: то, что о ней показано, обновлять рано
        /// </summary>
        /// <param name="pawn">Пешка</param>
        public bool IsWaiting(ExamplePawn pawn)
        {
            if (pawn == Caster && !IsOwnChangeShown)
                return true;
            foreach (var target in Targets)
                if (target.Pawn == pawn)
                    return !target.IsShown;
            return false;
        }
    }
}
