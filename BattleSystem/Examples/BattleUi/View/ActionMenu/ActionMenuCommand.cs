using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using UnityEngine;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.BattleSystem.Examples.BattleUi.View.ActionMenu
{
    /// <summary>
    /// Команда пункта меню действий: нажатие кнопки пункта (мышью или её горячей клавишей) передаётся навигатору меню
    /// или — для способностей — контроллеру действий игрока. Кнопка — через <see cref="UIComponent"/> пункта
    /// (<see cref="button"/>): действие ставится при включении и снимается при выключении. Наведение указателя
    /// (<see cref="Hover"/>, <see cref="Leave"/>) передаётся контроллеру пробы
    /// </summary>
    public class ActionMenuCommand : MonoBehaviour
    {
        public enum Command
        {
            /// <summary>
            /// Перейти на уровень <see cref="level"/>
            /// </summary>
            Open,

            /// <summary>
            /// Вернуться на прошлый уровень
            /// </summary>
            Back,

            /// <summary>
            /// Передать ход
            /// </summary>
            SkipTurn,

            /// <summary>
            /// Применить способность из хранилища <see cref="source"/>: нужны цели — начинается их указание
            /// (<see cref="PlayerChoiceController.Select"/>). Навигатор не нужен
            /// </summary>
            SelectAbility,

            /// <summary>
            /// Отменить указание целей (<see cref="PlayerChoiceController.Cancel"/>) — «Назад» уровня целеуказания.
            /// Навигатор не нужен: уровень вернёт мост режима (<see cref="TargetingLevelHandler"/>)
            /// </summary>
            CancelTargeting,
        }

        /// <summary>
        /// UIComponent кнопки пункта
        /// </summary>
        [SerializeField] private UIComponent button;

        [SerializeField] private ActionMenuNavigator navigator;

        [SerializeField] private Command command;

        /// <summary>
        /// Уровень (имя состояния свитчера уровней) для <see cref="Command.Open"/>
        /// </summary>
        [SerializeField] private string level;

        /// <summary>
        /// Хранилище со способностью для <see cref="Command.SelectAbility"/> (например, хранилище пункта)
        /// </summary>
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour source;

        /// <summary>Способность пункта; пункт без способности или слот пуст — <c>null</c></summary>
        private TraitInstance Ability => (source as IDataStorage)?.GetData<TraitInstance>();

        private void OnEnable()
        {
            if (button != null)
                button.SetAction(Execute);
        }

        private void OnDisable()
        {
            if (button != null)
                button.SetAction(null);
            Leave();
        }

        /// <summary>Указатель вошёл на пункт</summary>
        public void Hover()
        {
            var ability = Ability;
            if (ability != null)
                PlayerTrialController.Hover(ability);
        }

        /// <summary>Указатель ушёл с пункта</summary>
        public void Leave()
        {
            var ability = Ability;
            if (ability != null)
                PlayerTrialController.Leave(ability);
        }

        private void Execute()
        {
            switch (command)
            {
                case Command.SelectAbility:
                    var ability = Ability;
                    if (ability != null)
                        PlayerChoiceController.Select(ability);
                    return;
                case Command.CancelTargeting:
                    PlayerChoiceController.Cancel();
                    return;
            }

            if (navigator == null)
                return;
            switch (command)
            {
                case Command.Open:
                    navigator.Open(level);
                    break;
                case Command.Back:
                    navigator.Back();
                    break;
                case Command.SkipTurn:
                    navigator.SkipTurn();
                    break;
            }
        }
    }
}
