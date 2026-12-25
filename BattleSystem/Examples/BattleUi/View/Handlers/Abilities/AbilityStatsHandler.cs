using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.Config;
using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Common;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.LocalizationSystem;
using Vortex.Core.LocalizationSystem.Bus;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.StateSwitcher;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Abilities
{
    /// <summary>
    /// Показ способности из хранилища (<see cref="source"/>).
    /// <list type="bullet">
    /// <item>Числа (<see cref="blocks"/>) — ряд блоков «иконка — текст» по группам (<see cref="groups"/>), в их порядке;
    /// лишние блоки выключаются. Групп больше, чем блоков, — ошибка в лог, лишние не показываются.</item>
    /// <item>Тип (<see cref="kind"/>, <see cref="AbilityKind"/>) — <see cref="AbilityValuesCache.GetKind(TraitInstance)"/>.</item>
    /// <item>Название (<see cref="nameText"/>) — общее с журналом боя
    /// (<see cref="BattleGrammarSettings.GetAbilityName"/>). Переводит хэндлер, поэтому локализация на UIComponent
    /// названия выключена.</item>
    /// <item>Описание (<see cref="desc"/>) — ключ по паттерну <see cref="descPattern"/>; <c>{ключ группы}</c> в переводе
    /// заменяется числами группы. Переводит хэндлер, поэтому локализация на UIComponent описания выключена. Нет группы
    /// или её чисел у способности — ошибка в лог, ключ остаётся в тексте.</item>
    /// <item>Иконки — из держателя иконок (<see cref="BattleIconsHandler"/>): в графику <see cref="nameText"/> и
    /// <see cref="desc"/> по позициям 0–3 — виды кнопки обычный, наведение, нажатие, недоступна. Иконок нет — графика
    /// очищается.</item>
    /// <item>Способности нет — тип по умолчанию, блоков нет, название, описание и иконки пустые.</item>
    /// <item>Обновление — при смене содержимого хранилища, чисел способностей владельца и языка.</item>
    /// </list>
    /// </summary>
    public class AbilityStatsHandler : MonoBehaviour
    {
        /// <summary>
        /// Видов кнопки с иконкой: обычный, наведение, нажатие, недоступна
        /// </summary>
        private const int IconViews = 4;

        /// <summary>
        /// Паттерн ключа описания, пока на префабе не задан свой
        /// </summary>
        public const string DescPattern = "Ability.{0}.Desc";

        /// <summary>
        /// Хранилище со способностью
        /// </summary>
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour source;

        /// <summary>
        /// Как показывать числа
        /// </summary>
        [SerializeField] private AbilityValueGroups groups;

        /// <summary>
        /// Блоки «иконка — текст» по порядку
        /// </summary>
        [SerializeField] private UIComponent[] blocks = new UIComponent[0];

        /// <summary>
        /// Название способности (локализация на UIComponent выключена — переводит хэндлер)
        /// </summary>
        [SerializeField] private UIComponent nameText;

        /// <summary>
        /// Описание способности (локализация на UIComponent выключена — переводит хэндлер)
        /// </summary>
        [SerializeField] private UIComponent desc;

        /// <summary>
        /// Паттерн ключа описания от имени записи способности
        /// </summary>
        [SerializeField] private string descPattern = DescPattern;

        /// <summary>
        /// Тип способности
        /// </summary>
        [SerializeField, StateSwitcher(typeof(AbilityKind))]
        private UIStateSwitcher kind;

        private TraitInstance _ability;

        private IDataStorage Storage => (IDataStorage)source;

        private void OnEnable()
        {
            Storage.OnUpdateLink += Relink;
            Localization.OnLocalizationChanged += Refresh;
            AbilityValuesCache.OnUpdated += OnValuesUpdated;
            Relink();
        }

        private void OnDisable()
        {
            Storage.OnUpdateLink -= Relink;
            Localization.OnLocalizationChanged -= Refresh;
            AbilityValuesCache.OnUpdated -= OnValuesUpdated;
        }

        private void Relink()
        {
            _ability = Storage.GetData<TraitInstance>();
            Refresh();
        }

        private void OnValuesUpdated(ExamplePawn pawn)
        {
            if (_ability != null && _ability.Owner == pawn)
                Refresh();
        }

        private void Refresh()
        {
            if (_ability == null)
            {
                Show(AbilityKind.Default, new AbilityValue[0], string.Empty, string.Empty, null);
                return;
            }

            var values = AbilityValuesCache.Get(_ability);
            var recordName = Database.GetRecord<AbilityDefinition>(_ability.PresetId).Name;
            BattleIconsHandler.TryGet(_ability.PresetId, out var icons);
            Show(AbilityValuesCache.GetKind(_ability), values, BattleGrammar.Settings.GetAbilityName(recordName),
                Describe(recordName, values), icons);
        }

        private void Show(AbilityKind type, IReadOnlyList<AbilityValue> values, string title, string description,
            Sprite[] icons)
        {
            kind.Set(type);
            ShowBlocks(values);
            nameText.SetText(title);
            desc.SetText(description);
            SetIcons(nameText, icons);
            SetIcons(desc, icons);
        }

        private void ShowBlocks(IReadOnlyList<AbilityValue> values)
        {
            var shown = AbilityTextController.GetBlocks(groups, values);
            if (shown.Count > blocks.Length)
                Debug.LogError($"[{nameof(AbilityStatsHandler)}] {_ability}: групп с числами {shown.Count}, а блоков "
                               + $"{blocks.Length}.", this);
            for (var i = 0; i < blocks.Length; i++)
            {
                blocks[i].gameObject.SetActive(i < shown.Count);
                if (i >= shown.Count)
                    continue;
                blocks[i].SetText(shown[i].Text);
                blocks[i].SetSprite(shown[i].Group.Icon);
            }
        }

        /// <summary>
        /// Переведённое описание с подставленными числами. Чисел ещё нет — пусто: они придут с первым предрасчётом
        /// </summary>
        private string Describe(string recordName, IReadOnlyList<AbilityValue> values)
        {
            if (values.Count == 0)
                return string.Empty;
            var key = string.Format(descPattern, recordName);
            if (!Localization.HasTranslate(key))
                return string.Empty;
            var text = AbilityTextController.Describe(key.Translate(), groups, values, out var missing);
            if (missing.Count > 0)
                Debug.LogError($"[{nameof(AbilityStatsHandler)}] Описание {key}: у способности нет чисел групп "
                               + $"«{string.Join(", ", missing)}».", this);
            return text;
        }

        /// <summary>
        /// Иконки по видам кнопки — в графику компонента по позициям 0–3; иконок нет — пусто
        /// </summary>
        private static void SetIcons(UIComponent component, Sprite[] icons)
        {
            for (var view = 0; view < IconViews; view++)
                component.SetSprite(icons?[view], view);
        }
    }
}
