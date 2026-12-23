namespace Vortex.BattleSystem.Examples.TurnFlow.Model.Enums
{
    /// <summary>
    /// Фаза хода очереди ходов. «Начало» и «конец» длятся только пока идёт их волна, поэтому на простое ImpactWave фаза
    /// всегда «нет хода» или «управление».
    /// </summary>
    /// <remarks>
    /// Входит в формат сохранения хода по имени (только <see cref="None"/> и <see cref="Control"/>): имена и номера не
    /// менять, новые значения — только в конец.
    /// </remarks>
    internal enum TurnPhase
    {
        /// <summary>Хода нет: между ходами, до первой расстановки или бой не в «бою»</summary>
        None = 0,

        /// <summary>Идёт волна начала хода</summary>
        Start = 1,

        /// <summary>Управление у исполнителя: волна начала досчитана, ждём заявку конца хода</summary>
        Control = 2,

        /// <summary>Идёт волна конца хода</summary>
        End = 3
    }
}
