using System;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Виды условий, под которыми работает логика способности или баффа</summary>
    [Flags]
    public enum ConditionKinds
    {
        /// <summary>Ни одного</summary>
        None = 0,

        /// <summary>Шанс сработать</summary>
        Chance = 1,

        /// <summary>Здоровье цели ниже порога</summary>
        HealthThreshold = 2,

        /// <summary>Цель не увернулась от баффа</summary>
        BuffDodge = 4
    }
}
