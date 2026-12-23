namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Кто определяет состав целей вида</summary>
    public enum TargetChoice
    {
        /// <summary>Цель выбирает игрок или ИИ</summary>
        Player = 0,

        /// <summary>Состав следует из положения в бою и выбранной цели</summary>
        Automatic = 1,

        /// <summary>Состав выбирает случай — при запуске, после ответа «можно»</summary>
        Random = 2
    }
}
