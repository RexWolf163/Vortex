using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Правила основы при признаке превью: вид нового действия, можно ли поставить корень и менять набор носителей,
    /// отмена действия опусканием признака, отметка неполного превью. Сам признак основа не переключает — только следует
    /// за ним.
    /// </summary>
    public static class PreviewController
    {
        /// <summary>
        /// Вид действия, которое создают сейчас, — по признаку системы. Нужен тем, кто решает по виду раньше, чем действие
        /// появилось; у созданного действия вид свой — <see cref="BattleAction.Kind"/>
        /// </summary>
        public static CalculationKind CurrentKind =>
            ImpactWaveBus.IsPreview ? CalculationKind.Preview : CalculationKind.Live;

        /// <summary>
        /// Корень можно поставить: вид действия, к которому он присоединяется, совпадает с признаком системы; при
        /// поднятом признаке основа не ставит своих корней — носители не накладываются, не снимаются, не отключаются и не
        /// включаются, пешка не готовится. Нарушение — ошибка в лог
        /// </summary>
        /// <param name="joined">Действие, к которому присоединяется корень; null — корень начинает новое</param>
        /// <param name="baseOwned">Ставит сама основа — команда носителя или подготовка</param>
        internal static bool CheckRoot(BattleAction joined, bool baseOwned)
        {
            var current = CurrentKind;
            if (joined != null && joined.Kind != current)
            {
                BattleBaseTools.Error(current == CalculationKind.Preview
                    ? "Корень боевого действия при поднятом признаке превью не ставится."
                    : "Корень действия превью при опущенном признаке не ставится.");
                return false;
            }

            return !baseOwned || CheckPawnState("команда");
        }

        /// <summary>
        /// Набор носителей и готовность пешки можно менять: признак превью опущен. Нет — ошибка в лог
        /// </summary>
        /// <param name="operation">Что отклоняется — для сообщения</param>
        internal static bool CheckPawnState(string operation)
        {
            if (CurrentKind == CalculationKind.Live)
                return true;

            BattleBaseTools.Error("При поднятом признаке превью набор носителей, их статусы и готовность пешки не " +
                                  $"меняются: {operation} отклонена.");
            return false;
        }

        /// <summary>
        /// Следить за признаком превью до конца рассылки завершения действия: любое оповещение значит, что его опускали, —
        /// действие отменено. Боевому действию не нужно; повторно — ничего
        /// </summary>
        /// <remarks>
        /// Сверять признак при завершении недостаточно: из продолжения корня его можно опустить и сразу поднять снова, и
        /// старое действие сошло бы за действие нового превью. Подписка — на <c>OnUpdate</c>: действие, поставленное из
        /// оповещения о подъёме, текущую рассылку уже не получит, а <c>OnUpdateData</c> приходит следом и отменило бы его.
        /// </remarks>
        internal static void Watch(BattleAction action)
        {
            if (action.Kind == CalculationKind.Live || action.PreviewWatcher != null)
                return;

            action.PreviewWatcher = _ =>
            {
                action.Cancel();
                Unwatch(action);
            };
            ImpactWaveBus.IsPreview.OnUpdate += action.PreviewWatcher;
        }

        /// <summary>
        /// Сверить действие с признаком перед завершением: превью при опущенном признаке отменено. Оповещение до действия
        /// может не дойти — его оборвёт исключение более раннего подписчика
        /// </summary>
        internal static void CancelIfLowered(BattleAction action)
        {
            if (action.Kind == CalculationKind.Preview && CurrentKind == CalculationKind.Live)
                action.Cancel();
        }

        /// <summary>Больше не следить за признаком; не следили — ничего</summary>
        internal static void Unwatch(BattleAction action)
        {
            if (action.PreviewWatcher == null)
                return;

            ImpactWaveBus.IsPreview.OnUpdate -= action.PreviewWatcher;
            action.PreviewWatcher = null;
        }

        /// <summary>
        /// Превью неполно — запрос отклонил предел цепочки подписей, сорвался подписчик его корня или система выше основы не
        /// довела до конца свою часть действия: отмечается испорченным, его корни считаются дальше. Боевое действие этим
        /// не портится (почему — <see cref="BattleAction.IsBroken"/>). Обрыв корня пределом волны отмечает делегат корня, у
        /// любого вида расчёта
        /// </summary>
        /// <param name="action">Действие; боевое — ничего</param>
        public static void MarkIncomplete(BattleAction action)
        {
            if (action.Kind == CalculationKind.Preview)
                action.Break();
        }
    }
}
