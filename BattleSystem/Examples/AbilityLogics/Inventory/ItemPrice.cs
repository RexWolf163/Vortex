using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Sdk.InventorySystem.Controllers;
using Vortex.Sdk.ItemsSystem.Model;
using Vortex.Sdk.ShopSystem.InventoryBridge;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Inventory
{
    /// <summary>
    /// Цена предметом из инвентаря игрока: монетами, зельями, ключами — чем именно, задаёт поле. Предметы списываются
    /// сразу при оплате.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Платит только сторона игрока. Противнику доступно 0: своего инвентаря у него нет, и такую способность он не
    /// применит.</item>
    /// <item>Проба предметы не тратит: инвентарь — не поле пешки, вернуть его опусканием признака превью нельзя.</item>
    /// <item>Списанное не возвращается, чем бы ни кончился бой.</item>
    /// <item>Пока идёт бой, предметы цены тратит только он. Потратит другая система между ответом «можно» и оплатой —
    /// бой уйдёт в «Отказ»; изменит их посреди хода — доступность способности обновится со следующим предрасчётом.</item>
    /// <item>Инвентарь меняется при оплате, а снимок боя — когда применение доиграно. В сохранении, сделанном между ними,
    /// предметы уже списаны, а бой — до применения.</item>
    /// <item>Имена полей заморожены: на них держатся данные пресетов.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed class ItemPrice : AbilityPrice
    {
        private const int PlayerSide = 0;

        [SerializeField, DbRecord(typeof(ItemModel), RecordTypes.MultiInstance), Tooltip("Чем платят.")]
        private string itemGuid;

        [SerializeField, Min(1), Tooltip("Сколько единиц предмета стоит применение; не меньше 1.")]
        private int amount = 1;

        /// <summary>Описание цены с текущей суммой</summary>
        public override string Description => $"Цена: {amount} ед. предмета из инвентаря игрока.";

        /// <summary>Ресурс — сам предмет: цены разными предметами в одной способности не мешают друг другу</summary>
        public override string Resource => itemGuid;

        /// <summary>Сумма и запас предмета у игрока</summary>
        internal override PricePart GetPart(TraitInstance ability, ExamplePawn owner) =>
            new(Resource, amount, GetAvailable(owner));

        /// <summary>Списать предметы; в пробе — ничего</summary>
        /// <exception cref="InvalidOperationException">Инвентаря нет, или предметов меньше, чем в ответе волны</exception>
        internal override void Pay(PriceLine line, TraitInstance ability, in CapsuleContext context)
        {
            if (ImpactWaveBus.IsPreview)
                return;
            var inventory = TradingInventory.GetInventory();
            if (inventory == null || !inventory.RemoveCount(itemGuid, line.Total))
                throw new InvalidOperationException(
                    $"Оплата {ability}: инвентарь не списал предмет «{itemGuid}» ({line.Total}), хотя ответ волны — «можно».");
        }

        /// <summary>Сумма не меньше 1, предмет выбран и есть в Database</summary>
        private protected override void CheckValues(List<ValueProblem> problems)
        {
            CheckAmount(problems, nameof(amount), "Цена, предметы", amount);
            if (string.IsNullOrEmpty(itemGuid))
                problems.Add(new ValueProblem(nameof(itemGuid), "Предмет цены не выбран."));
            else if (!Database.GetMultiInstancePresets<ItemModel>().Contains(itemGuid))
                problems.Add(new ValueProblem(nameof(itemGuid), $"Предмета «{itemGuid}» в Database нет."));
        }

        /// <summary>Запас предмета; у противника и вне боя — 0</summary>
        private long GetAvailable(ExamplePawn owner)
        {
            if (BattleBus.Data.Index.GetByPawn(owner)?.Side != PlayerSide)
                return 0;
            var inventory = TradingInventory.GetInventory();
            if (inventory != null)
                return inventory.CountOf(itemGuid);
            AbilityLogicsTools.Error("Цена предметом: на запрос инвентаря игрока никто не ответил — предметов нет.");
            return 0;
        }
    }
}
