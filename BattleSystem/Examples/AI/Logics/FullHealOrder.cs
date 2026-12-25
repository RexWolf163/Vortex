namespace Vortex.BattleSystem.Examples.AI.Logics
{
    /// <summary>
    /// Когда обычный ИИ лечит с полной отдачей тех, кто выше порога. Номера хранят ассеты: не менять, новые — в конец.
    /// </summary>
    public enum FullHealOrder
    {
        /// <summary>В общем порядке — от дорогой способности к дешёвой</summary>
        Common = 0,

        /// <summary>Раньше остальных способностей</summary>
        BeforeOthers = 1
    }
}
