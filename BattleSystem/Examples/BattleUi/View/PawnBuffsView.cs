using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.DatabaseSystem.Attributes;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.PoolSystem;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Баффы бойца из хранилища (<see cref="PawnShowData"/>) — элементами пула <see cref="pool"/>: по элементу на бафф,
    /// ключ и данные элемента — сам бафф (<see cref="TraitInstance"/>; в элементе его показывает <see cref="BuffView"/>).
    /// <list type="bullet">
    /// <item>Сверка с баффами бойца: снятые — элементы возвращаются в пул, новые — добавляются в конец, уже показанные
    /// остаются на месте. Бафф с истёкшим сроком и бафф из <see cref="buffBlackList"/> не показываются. Срок не
    /// выводится.</item>
    /// <item>Сверяется при привязке бойца и по <see cref="BattleShowBus.OnShownChanged"/>; пока удар, который коснулся
    /// бойца, не показан, баффы остаются прежними.</item>
    /// <item>Отвязка и выключение — пул очищается.</item>
    /// </list>
    /// </summary>
    public class PawnBuffsView : DataStorageView<PawnShowData>
    {
        [SerializeField] private Pool pool;

        [InfoBox("Баффы, которые здесь не показываются. Сюда — служебные баффы. Пусто — показываются все.")]
        [SerializeField, DbRecord(typeof(BuffDefinition))]
        private string[] buffBlackList = new string[0];

        protected override void Init()
        {
            base.Init();
            if (Data != null)
                BattleShowBus.OnShownChanged += SyncShown;
        }

        protected override void DeInit()
        {
            BattleShowBus.OnShownChanged -= SyncShown;
            pool.Clear();
            base.DeInit();
        }

        /// <summary>
        /// Привязан боец — показать его баффы
        /// </summary>
        protected override void OnDataUpdated() => Sync();

        private void SyncShown()
        {
            if (BattleShowBus.PlayingShow is not { } show || !show.IsWaiting(Data.Pawn))
                Sync();
        }

        /// <summary>
        /// Сверка элементов пула с баффами бойца
        /// </summary>
        private void Sync()
        {
            var buffs = GetBuffs();
            pool.RemoveByCallback(key => !buffs.Contains(key));
            foreach (var buff in buffs)
                pool.AddItem((object)buff);
        }

        private List<TraitInstance> GetBuffs()
        {
            var buffIds = Database.GetRecords<BuffDefinition>().Select(buff => buff.GuidPreset).Except(buffBlackList)
                .ToHashSet();
            return Data.Pawn.Carriers.Select(entry => entry.Carrier).OfType<TraitInstance>()
                .Where(trait => buffIds.Contains(trait.PresetId) && trait.GetValue(BuffFieldKeys.Remaining) > 0)
                .ToList();
        }
    }
}
