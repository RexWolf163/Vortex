using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View.ActionMenu
{
    /// <summary>
    /// Элемент состояния свитчера меню действий: вход в состояние — базовая атака ходящей пешки (первая из её
    /// способностей) кладётся в хранилище пункта (<see cref="item"/>). Хода нет — пустые данные, пункт не раскрывается.
    /// <list type="bullet">
    /// <item>Только загрузка данных: показывает пункт элемент набора пунктов (<see cref="ActionMenuItemsSwitch"/>) того же
    /// состояния; пункт сам раскрывается, когда в хранилище появились данные. Ставить в состоянии перед ним.</item>
    /// <item>Выход из состояния — ничего: данные остаются до следующего входа.</item>
    /// <item>Только в игре.</item>
    /// </list>
    /// </summary>
    [Serializable]
    public class BaseAttackLoad : StateItem
    {
        /// <summary>
        /// Пункт базовой атаки; у него — хранилище данных
        /// </summary>
        [SerializeField] private ActionMenuItem item;

        public override void Set()
        {
            if (!Application.isPlaying)
                return;
            var pawn = BattleBus.CurrentTurn.Pawn;
            item.Storage.SetData((object)(pawn != null ? AbilityLogicsBus.GetAbilities(pawn)[0] : null));
        }

        public override void DefaultState()
        {
        }

#if UNITY_EDITOR
        public override bool IsValid() => item != null && item.Storage != null;

        public override string DropDownItemName => "Base Attack Load";

        public override string DropDownGroupName => "Battle";

        public override StateItem Clone() => new BaseAttackLoad { item = item };
#endif
    }
}
