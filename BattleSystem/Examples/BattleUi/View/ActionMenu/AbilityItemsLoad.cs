using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.BattleSystem.Examples.BattleUi.View.ActionMenu
{
    /// <summary>
    /// Элемент состояния свитчера меню действий: вход в состояние — умения ходящей пешки (все её способности, кроме
    /// первой — базовой атаки) по порядку раскладываются в хранилища слотов, затем слоты показываются через оркестратор.
    /// Слот без умения получает пустые данные и не раскрывается. Умений больше, чем слотов, — лишние не показываются,
    /// предупреждение в лог. Выход из состояния — слоты прячутся (данные остаются до следующего входа). Только в игре
    /// </summary>
    [Serializable]
    public class AbilityItemsLoad : StateItem
    {
        [SerializeField] private ActionMenuOrchestrator orchestrator;

        /// <summary>
        /// Слоты умений по порядку; у каждого — хранилище данных
        /// </summary>
        [SerializeField] private ActionMenuItem[] slots = new ActionMenuItem[0];

        public override void Set()
        {
            if (!Application.isPlaying || orchestrator == null)
                return;
            Load();
            orchestrator.Show(slots);
        }

        public override void DefaultState()
        {
            if (orchestrator != null)
                orchestrator.Hide(slots);
        }

        private void Load()
        {
            var pawn = BattleBus.CurrentTurn.Pawn;
            var abilities = pawn != null ? AbilityLogicsBus.GetAbilities(pawn) : new TraitInstance[0];
            for (var slot = 0; slot < slots.Length; slot++)
                slots[slot].Storage.SetData((object)(slot + 1 < abilities.Count ? abilities[slot + 1] : null));
            for (var extra = slots.Length + 1; extra < abilities.Count; extra++)
                Debug.LogWarning($"[{nameof(AbilityItemsLoad)}] Умений больше, чем слотов ({slots.Length}): " +
                                 $"{abilities[extra]} не показано");
        }

#if UNITY_EDITOR
        public override bool IsValid() => orchestrator != null;

        public override string DropDownItemName => "Ability Items Load";

        public override string DropDownGroupName => "Battle";

        public override StateItem Clone() =>
            new AbilityItemsLoad { orchestrator = orchestrator, slots = (ActionMenuItem[])slots.Clone() };
#endif
    }
}
