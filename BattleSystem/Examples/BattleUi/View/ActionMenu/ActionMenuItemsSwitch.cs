using System;
using UnityEngine;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View.ActionMenu
{
    /// <summary>
    /// Элемент состояния свитчера меню действий: вход в состояние — показ набора пунктов лесенкой через оркестратор,
    /// выход — набор прячется. Пункт, который есть и в старом, и в новом наборе, остаётся показанным
    /// </summary>
    [Serializable]
    public class ActionMenuItemsSwitch : StateItem
    {
        [SerializeField] private ActionMenuOrchestrator orchestrator;

        [SerializeField] private ActionMenuItem[] items = new ActionMenuItem[0];

        public override void Set()
        {
            if (orchestrator != null)
                orchestrator.Show(items);
        }

        public override void DefaultState()
        {
            if (orchestrator != null)
                orchestrator.Hide(items);
        }

#if UNITY_EDITOR
        public override bool IsValid() => orchestrator != null;

        public override string DropDownItemName => "Action Menu Items";

        public override string DropDownGroupName => "Battle";

        public override StateItem Clone() =>
            new ActionMenuItemsSwitch { orchestrator = orchestrator, items = (ActionMenuItem[])items.Clone() };
#endif
    }
}
