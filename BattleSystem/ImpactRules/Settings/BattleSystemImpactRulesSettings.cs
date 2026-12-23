using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.ImpactRules.Settings
{
    /// <summary>
    /// Ассет настроек основы: шкала приоритетов реакций (подсказка вёрстке), слот валидатора, предел длины цепочки
    /// подписей, каталог видов обращения и словарь тегов журнала кадра. Правит разработчик.
    /// </summary>
    /// <remarks>
    /// Загружает контроллер основы по <see cref="ResourcePath"/>; ассета нет — отказ. Имя типа заморожено: по нему
    /// создаётся и ищется ассет. Ряды эффектов (100) и валидатора (0) неизменяемы — их держит самопроверка; шкала в
    /// рантайме не читается, реакции основы берут значения из <see cref="ReservedPriority"/>. Каталог видов — источник
    /// выбора видов в пресетах логик; в рантайме не читается; виды резерва основы — неизменяемые записи. Словарь тегов —
    /// так же: источник выбора тегов в пресетах, в рантайме не читается, системные теги основы — неизменяемые записи.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemImpactRulesSettings), menuName = "Vortex/Settings/Battle Base")]
    public sealed partial class BattleSystemImpactRulesSettings : ScriptableObject, ICoreAsset
    {
        /// <summary>Путь ассета в Resources</summary>
        public const string ResourcePath = "Settings/" + nameof(BattleSystemImpactRulesSettings);

        /// <summary>Предел длины цепочки подписей по умолчанию</summary>
        public const int DefaultMaxChainLength = 64;

        [SerializeField, Sirenix.OdinInspector.ListDrawerSettings(CustomAddFunction = "NewBand")]
        private PriorityBand[] priorityScale =
        {
            new(PriorityBandKeys.Blocks, 800),
            new(PriorityBandKeys.Additive, 700),
            new(PriorityBandKeys.Multiplicative, 600),
            new(PriorityBandKeys.Cancel, 500),
            new(PriorityBandKeys.Result, 400),
            new(PriorityBandKeys.ResourceLimit, 300),
            new(PriorityBandKeys.Rounding, 200),
            new(PriorityBandKeys.Effects, ReservedPriority.BaseEffects),
            new(PriorityBandKeys.Validator, ReservedPriority.Validator)
        };

        [SerializeReference]
        private ValidatorLogic validator;

        [SerializeField]
        private int maxChainLength = DefaultMaxChainLength;

        [SerializeField, Sirenix.OdinInspector.ListDrawerSettings(CustomAddFunction = "NewCallKind")]
        private CallKindEntry[] callKinds =
        {
            new(CallKinds.Apply),
            new(CallKinds.ApplyEffects),
            new(CallKinds.Remove),
            new(CallKinds.RemoveEffects),
            new(CallKinds.Disable),
            new(CallKinds.Enable),
            new(CallKinds.Init),
            new(CallKinds.Reaction)
        };

        [SerializeField, Sirenix.OdinInspector.ListDrawerSettings(CustomAddFunction = "NewJournalTag")]
        private JournalTagEntry[] journalTags =
        {
            new(JournalTags.TransitionExecuted),
            new(JournalTags.ForbidTransition),
            new(JournalTags.PlacementData),
            new(JournalTags.EffectsExecuted),
            new(JournalTags.CalculationKind)
        };

        /// <summary>Шкала приоритетов</summary>
        public IReadOnlyList<PriorityBand> PriorityScale => priorityScale;

        /// <summary>Каталог видов обращения — источник выбора видов в пресетах логик</summary>
        public IReadOnlyList<CallKindEntry> CallKindCatalog => callKinds;

        /// <summary>Словарь тегов журнала кадра — источник выбора тегов в пресетах логик</summary>
        public IReadOnlyList<JournalTagEntry> JournalTagCatalog => journalTags;

        /// <summary>Логика валидатора; null — проверки нет</summary>
        public ValidatorLogic Validator => validator;

        /// <summary>Предел длины цепочки подписей</summary>
        public int MaxChainLength => maxChainLength;

        /// <summary>Предел длины цепочки допустим: не меньше 1 — общее правило загрузки и самопроверки</summary>
        /// <param name="value">Предел</param>
        internal static bool IsValidMaxChainLength(int value) => value >= 1;
    }
}
