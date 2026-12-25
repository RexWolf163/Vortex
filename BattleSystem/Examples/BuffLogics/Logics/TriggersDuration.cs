using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Счётчик срабатываний: срок баффа в срабатываниях одной логики — ближайшей ниже по списку. После последнего бафф
    /// гаснет сразу, целиком. Ставится один или вместе со сроком в ходах либо получениях урона — тогда бафф гаснет по
    /// тому, что кончится раньше.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Срабатывание у кровотечения — его удар, у гашения — погашенная потеря здоровья, у блокировки — пропущенный
    /// ход. Срабатывания других логик того же баффа и сами ходы счётчик не тратят.</item>
    /// <item>Счётчик над гашением не тратит погашенный удар кровотечения из того же баффа: на вызванное им самим бафф
    /// сроком не отвечает.</item>
    /// <item>Прибавка к параметру действует постоянно, срабатываний у неё нет: счётчик над ней — ошибка состава.</item>
    /// <item>Над одной логикой рядом со счётчиком может стоять и условие, например шанс; порядок между ними не важен.
    /// </item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve, ClassLabel("@GetCounterTitle($property)")]
    public sealed partial class TriggersDuration : BuffDuration, IGoverningLogic
    {
        private static readonly string[] FieldKeys = { BuffFieldKeys.Remaining, BuffFieldKeys.Triggers };

        private static readonly string[] NoKinds = new string[0];

        /// <summary>Описание срока с текущей настройкой</summary>
        public override string Description => $"Срок: срабатываний логики ниже — {Count}.";

        /// <summary>Поле остатка и поле срабатываний: какое понадобится, зависит от того, есть ли другой срок</summary>
        public override IReadOnlyCollection<string> RequiredFieldKeys => FieldKeys;

        /// <summary>Ни одного: о срабатывании говорит реакция, которая исполнила эффект</summary>
        internal override IReadOnlyList<string> FrameKinds => NoKinds;

        /// <summary>Не важно: по кадрам этот срок не считают</summary>
        internal override bool NeedsHealthLoss => false;

        /// <summary>Единственный срок — общее поле остатка; есть другой — своё поле</summary>
        private protected override string GetFieldKey(TraitInstance buff) =>
            BuffStateController.GetDurations(buff).Length > 1 ? BuffFieldKeys.Triggers : BuffFieldKeys.Remaining;
    }
}
