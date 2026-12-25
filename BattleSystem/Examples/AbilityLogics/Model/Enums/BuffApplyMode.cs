namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Когда способность накладывает бафф. Шанса здесь нет: его задаёт условие <see cref="Logics.Chance"/>. Значения
    /// сохраняются в пресетах — не менять
    /// </summary>
    public enum BuffApplyMode
    {
        /// <summary>В завершении, на каждую живую цель; попадание не требуется</summary>
        Finish = 0,

        /// <summary>В завершении, один раз на цель, по которой попал хоть один удар</summary>
        FinishIfHit = 1,

        /// <summary>После каждого попавшего удара</summary>
        EachHit = 2
    }
}
