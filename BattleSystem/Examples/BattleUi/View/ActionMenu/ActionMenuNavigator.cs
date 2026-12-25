using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using UnityEngine;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View.ActionMenu
{
    /// <summary>
    /// Навигация по уровням меню действий: уровень — состояние свитчера уровней (по имени).
    /// <list type="bullet">
    /// <item><see cref="Open"/> — перейти на уровень, текущий уходит в историю.</item>
    /// <item><see cref="Back"/> — вернуться на прошлый уровень; истории нет — ничего.</item>
    /// <item><see cref="SkipTurn"/> — передать ход бойца игрока; передан — меню возвращается на <see cref="rootLevel"/>.</item>
    /// <item>Включение меню — история сбрасывается, уровень <see cref="rootLevel"/>.</item>
    /// </list>
    /// </summary>
    public class ActionMenuNavigator : MonoBehaviour
    {
        [SerializeField] private UIStateSwitcher switcher;

        /// <summary>
        /// Уровень при включении меню и после передачи хода
        /// </summary>
        [SerializeField] private string rootLevel = "Root";

        private readonly Stack<string> _history = new();

        private void OnEnable() => ResetToRoot();

        /// <summary>
        /// Перейти на уровень <paramref name="level"/>; текущий — в историю
        /// </summary>
        public void Open(string level)
        {
            var current = CurrentLevel;
            if (current == level)
                return;
            if (current != null)
                _history.Push(current);
            switcher.Set(level);
        }

        /// <summary>
        /// Вернуться на прошлый уровень
        /// </summary>
        public void Back()
        {
            if (_history.Count > 0)
                switcher.Set(_history.Pop());
        }

        /// <summary>
        /// Передать ход (<see cref="PlayerChoiceController.EndTurn"/>)
        /// </summary>
        public void SkipTurn()
        {
            if (PlayerChoiceController.EndTurn())
                ResetToRoot();
        }

        /// <summary>
        /// Сбросить историю и встать на <see cref="rootLevel"/>
        /// </summary>
        public void ResetToRoot()
        {
            _history.Clear();
            switcher.Set(rootLevel);
        }

        /// <summary>
        /// Текущий уровень (имя состояния свитчера уровней); не выставлен — <c>null</c>
        /// </summary>
        public string CurrentLevel =>
            switcher.State >= 0 && switcher.State < switcher.States.Length ? switcher.States[switcher.State].Name : null;
    }
}
