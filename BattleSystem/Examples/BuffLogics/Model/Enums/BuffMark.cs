namespace Vortex.BattleSystem.Examples.BuffLogics.Model
{
    /// <summary>
    /// Признак, который даёт бафф: «дебафф» относится к самому баффу, остальные — к носителю. Значения сохраняются в
    /// пресетах — не менять, новые — в конец
    /// </summary>
    public enum BuffMark
    {
        /// <summary>Носитель заблокирован: ход пропускает</summary>
        ActionBlocked = 0,

        /// <summary>Бафф вредный: его снимает снятие дебаффов</summary>
        Debuff = 1,

        /// <summary>Носитель под щитом</summary>
        Shield = 2,

        /// <summary>Носитель — босс: добивание на него не действует</summary>
        Boss = 3,

        /// <summary>Носителю не восстанавливается мана за ход</summary>
        ManaRegenBlocked = 4
    }
}
