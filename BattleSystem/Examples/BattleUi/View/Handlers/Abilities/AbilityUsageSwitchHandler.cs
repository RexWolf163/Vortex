using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Attributes;
using Vortex.Unity.UI.UIComponents.Parts;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Abilities
{
    /// <summary>
    /// Свитчер <see cref="UIComponent"/> по доступности способности из хранилища (<see cref="source"/>): её можно применить
    /// — состояние <see cref="availableState"/>, иначе (например, базовая атака за ход уже применена, не хватает маны или
    /// некого выбрать целью) — <see cref="spentState"/>.
    /// <list type="bullet">
    /// <item>Свитчер — часть компонента под номером <see cref="position"/>.</item>
    /// <item>Ответ — из последнего предрасчёта способности. Он устарел — состояние прежнее до пересчёта: пока бой считает
    /// удар, кнопки не мигают. Предрасчёта ещё не было — недоступна.</item>
    /// <item>Обновление — при смене содержимого хранилища и при пересчёте предрасчётов владельца. При включении —
    /// сразу.</item>
    /// <item>Способности нет — ничего.</item>
    /// </list>
    /// </summary>
    public class AbilityUsageSwitchHandler : MonoBehaviour
    {
        /// <summary>
        /// Хранилище со способностью
        /// </summary>
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour source;

        [SerializeField] private UIComponent component;

        /// <summary>
        /// Номер свитчера в компоненте
        /// </summary>
        [SerializeField, UIComponentLink(typeof(UIComponentSwitcher), "component")]
        private int position;

        /// <summary>
        /// Состояние свитчера, пока способность доступна
        /// </summary>
        [SerializeField] private int availableState = 1;

        /// <summary>
        /// Состояние свитчера, когда способность недоступна
        /// </summary>
        [SerializeField] private int spentState;

        private TraitInstance _ability;

        private IDataStorage Storage => (IDataStorage)source;

        private void OnEnable()
        {
            Storage.OnUpdateLink += Relink;
            AbilityLogicsBus.OnForecastsUpdated += OnForecastsUpdated;
            Relink();
        }

        private void OnDisable()
        {
            Storage.OnUpdateLink -= Relink;
            AbilityLogicsBus.OnForecastsUpdated -= OnForecastsUpdated;
        }

        private void Relink()
        {
            _ability = Storage.GetData<TraitInstance>();
            Refresh();
        }

        private void OnForecastsUpdated(ExamplePawn pawn)
        {
            if (_ability != null && _ability.Owner == pawn)
                Refresh();
        }

        private void Refresh()
        {
            if (_ability == null)
                return;
            var isAllowed = AbilityLogicsBus.GetForecast(_ability) is { Answer: { IsAllowed: true } };
            component.SetSwitcher(isAllowed ? availableState : spentState, position);
        }
    }
}
