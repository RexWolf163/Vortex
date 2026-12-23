namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Когда способность накладывает бафф. Значения сохраняются в пресетах — не менять</summary>
    public enum BuffApplyMode
    {
        /// <summary>Без шанса: на каждую живую цель в завершении, попадание не требуется</summary>
        Always = 0,

        /// <summary>Шанс за применение: один бросок в завершении на цель, по которой попал хоть один удар</summary>
        ChancePerUse = 1,

        /// <summary>Шанс за удар: бросок после каждого попавшего удара</summary>
        ChancePerHit = 2
    }
}
