using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.Config;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.Extensions.Abstractions;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Common
{
    /// <summary>
    /// Держатель иконок боя: ассеты <see cref="AbilityIconBinder"/> (способности), <see cref="BuffIconBinder"/> (баффы) и
    /// <see cref="FighterIconBinder"/> (бойцы) в полях, данные — по статик-запросам (<see cref="TryGet"/>,
    /// <see cref="TryGetBuff"/>, <see cref="TryGetFighter"/>). Синглтон: живёт в слое UI боя и грузится вместе с ним.
    /// <list type="bullet">
    /// <item>Порядок выбора у всех один: иконка из списка ассета, нет её — иконка записи в базе, нет и её — запасная
    /// иконка ассета. Держателя нет (слой не загружен) — иконок нет.</item>
    /// <item>Индекс id → иконки строится при первом запросе, у каждого ассета свой. Повтор id в ассете — ошибка в лог,
    /// остаётся первая запись.</item>
    /// </list>
    /// </summary>
    public class BattleIconsHandler : MonoBehaviourSingleton<BattleIconsHandler>
    {
        [SerializeField] private AbilityIconBinder binder;

        [SerializeField] private BuffIconBinder buffBinder;

        [SerializeField] private FighterIconBinder fighterBinder;

        private Dictionary<string, Sprite[]> _index;

        private Dictionary<string, Sprite> _buffIndex;

        private Dictionary<string, Sprite> _fighterIndex;

        /// <summary>
        /// Иконки способности по видам кнопки: обычный, наведение, нажатие, недоступна. Иконка записи — одна на все виды.
        /// Иконки нет — <c>false</c>
        /// </summary>
        /// <param name="abilityId">Guid записи способности</param>
        /// <param name="views">Иконки по видам</param>
        public static bool TryGet(string abilityId, out Sprite[] views)
        {
            views = null;
            var holder = Instance;
            if (holder == null)
                return false;
            holder._index ??= BuildIndex(holder.binder, holder.binder.List, bind => (bind.Id, bind.Views));
            // Строка без иконок ничего не переопределяет
            if (holder._index.TryGetValue(abilityId, out views) && System.Array.Exists(views, view => view != null))
                return true;
            var icon = Database.GetRecord<AbilityDefinition>(abilityId).Icon;
            views = icon != null ? new[] { icon, icon, icon, icon } : holder.binder.Fallback;
            return views != null;
        }

        /// <summary>
        /// Иконка баффа; иконки нет — <c>false</c>
        /// </summary>
        /// <param name="buffId">Guid записи баффа</param>
        /// <param name="icon">Иконка</param>
        public static bool TryGetBuff(string buffId, out Sprite icon)
        {
            icon = null;
            var holder = Instance;
            if (holder == null)
                return false;
            holder._buffIndex ??= BuildIndex(holder.buffBinder, holder.buffBinder.List, bind => (bind.Id, bind.Icon));
            icon = Choose(holder._buffIndex, buffId, Database.GetRecord<BuffDefinition>(buffId).Icon,
                holder.buffBinder.Fallback);
            return icon != null;
        }

        /// <summary>
        /// Иконка бойца; иконки нет — <c>false</c>
        /// </summary>
        /// <param name="characterId">Guid записи персонажа</param>
        /// <param name="icon">Иконка</param>
        public static bool TryGetFighter(string characterId, out Sprite icon)
        {
            icon = null;
            var holder = Instance;
            if (holder == null)
                return false;
            holder._fighterIndex ??=
                BuildIndex(holder.fighterBinder, holder.fighterBinder.List, bind => (bind.Id, bind.Icon));
            icon = Choose(holder._fighterIndex, characterId,
                Database.GetRecord<ExampleCharacterDefinition>(characterId).Icon, holder.fighterBinder.Fallback);
            return icon != null;
        }

        private static Sprite Choose(Dictionary<string, Sprite> index, string id, Sprite own, Sprite fallback)
        {
            if (index.TryGetValue(id, out var icon) && icon != null)
                return icon;
            return own != null ? own : fallback;
        }

        private static Dictionary<string, TIcon> BuildIndex<TBind, TIcon>(ScriptableObject asset, TBind[] binds,
            System.Func<TBind, (string Id, TIcon Icon)> read)
        {
            var index = new Dictionary<string, TIcon>();
            foreach (var bind in binds)
            {
                var (id, icon) = read(bind);
                if (!index.TryAdd(id, icon))
                    Debug.LogError($"[{nameof(BattleIconsHandler)}] Повтор записи {id} в {asset.name}", asset);
            }

            return index;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            _index = null;
            _buffIndex = null;
            _fighterIndex = null;
        }
#endif
    }
}
