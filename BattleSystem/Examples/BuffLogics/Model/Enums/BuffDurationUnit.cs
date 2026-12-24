namespace Vortex.BattleSystem.Examples.BuffLogics.Model
{
    /// <summary>Чем меряется остаток баффа. Значения сохраняются в пресетах — не менять, новые — в конец</summary>
    public enum BuffDurationUnit
    {
        /// <summary>Концы хода носителя, в том числе пропущенного</summary>
        OwnerTurns = 0,

        /// <summary>Полученные удары: удар способности или реакции, снявший носителю здоровье</summary>
        HitsTaken = 1
    }
}
