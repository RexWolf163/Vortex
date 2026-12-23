using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Производное состояние записи носителя для представления: одно значение из двух осей — членства и идущего перехода
    /// (решение — по журналу корневого кадра корня перехода). Только чтение; ничего не хранит и не меняет.
    /// </summary>
    public static class CarrierDisplayController
    {
        /// <summary>Состояние записи для представления</summary>
        /// <param name="entry">Запись набора носителей пешки</param>
        public static CarrierDisplayState GetDisplayState(this CarrierEntry entry)
        {
            var forbidden = entry.TransitionRoot != null &&
                            JournalController.HasTag(entry.TransitionRoot.Metadata, JournalTags.ForbidTransition);
            return entry.Status switch
            {
                CarrierStatus.Ghost => forbidden ? CarrierDisplayState.Canceled : CarrierDisplayState.Connecting,
                _ when entry.TransitionRoot != null => forbidden
                    ? CarrierDisplayState.RemovalCanceled
                    : CarrierDisplayState.Removing,
                CarrierStatus.Active => CarrierDisplayState.Active,
                _ => CarrierDisplayState.Disabled
            };
        }
    }
}
