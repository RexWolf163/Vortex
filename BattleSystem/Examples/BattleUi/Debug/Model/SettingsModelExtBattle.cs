namespace Vortex.Core.SettingsSystem.Model
{
    public partial class SettingsModel
    {
        /// <summary>
        /// Лог-диагностика боя
        /// </summary>
        public bool BattleDebugMode { get; private set; }

        /// <summary>
        /// Пропущенные (Ignore) пункты журнала боя в лог-диагностику (BattleUi.Controllers.BattleLog)
        /// </summary>
        public bool BattleLogIgnoredDebugMode { get; private set; }
    }
}
