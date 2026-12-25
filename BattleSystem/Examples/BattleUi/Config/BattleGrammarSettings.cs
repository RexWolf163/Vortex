using UnityEngine;
using Vortex.BattleSystem.Examples.Grammar;
using Vortex.Core.LocalizationSystem;
using Vortex.Core.LocalizationSystem.Bus;
using Vortex.Unity.CoreAssetsSystem;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Грамматические настройки боя: фразы журнала боя и имена бойцов, способностей и баффов — общие для журнала и
    /// представлений (плашка бойца, плашка способности). Ассет создаётся сам в <c>Resources/Settings</c>
    /// (<see cref="ICoreAsset"/>); доступ — <see cref="BattleGrammar.Settings"/>.
    /// <list type="bullet">
    /// <item>Ключ фразы пункта журнала — вид события (<c>BattleStart</c>, <c>TurnStart</c>, <c>SkipTurn</c>,
    /// <c>AbilityUsed</c>, <c>TriggerHeal</c>, <c>BuffApplied</c>, <c>BuffFailed</c>, <c>BuffDispelled</c>,
    /// <c>BuffExpired</c>, <c>BuffDamage</c>, <c>Death</c>, <c>Revive</c>), у удара — с исходом (<c>Hit.Damage</c>,
    /// <c>Hit.Crit</c>, <c>Hit.Dodge</c>, <c>Hit.NoDamage</c>, <c>Hit.Heal</c>, <c>Hit.Resist</c>,
    /// <c>Hit.Affected</c>), у итога — с результатом (<c>BattleResult.Win</c>, <c>BattleResult.Fail</c>).</item>
    /// <item>Слоты шаблонов: <c>{Pawn.Name}</c> — кто; <c>{Target.Name}</c> — цель (одна); <c>{Targets}</c> — цели
    /// списком; <c>{Ability.Name}</c> — способность; <c>{Buff.Name}</c> — бафф; <c>{Value}</c> — число (фактическое
    /// изменение HP).</item>
    /// <item>Теги цвета — тип способности (<c>Attack</c>, <c>Heal</c>, <c>Resist</c>, <c>Default</c>): им окрашиваются
    /// способность и число.</item>
    /// <item>Имя — перевод ключа по паттерну от имени записи; перевода нет — имя самой записи.</item>
    /// </list>
    /// </summary>
    public class BattleGrammarSettings : ScriptableObject, ICoreAsset
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
#if UNITY_EDITOR
        /// <summary>Самопроверка для Data Tests: ассет в папках <c>Resources</c> должен быть один.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => SelfCheckResourcesDuplicates.Check(this);
#endif

        [SerializeField] private PhraseTemplates logPhrases = new(DefaultPhrases(), DefaultColors());

        [SerializeField, Tooltip("Ключ имени бойца; {0} — имя записи бойца")]
        private string fighterNamePattern = "UIBattle.Chars.{0}.Name";

        [SerializeField, Tooltip("Ключ имени способности; {0} — имя записи способности")]
        private string abilityNamePattern = "Ability.{0}.Name";

        [SerializeField, Tooltip("Ключ имени баффа; {0} — имя записи баффа")]
        private string buffNamePattern = "Buff.{0}.Name";

        public PhraseTemplates LogPhrases => logPhrases;

        /// <summary>Ключ имени бойца</summary>
        /// <param name="recordName">Имя записи персонажа</param>
        public string FighterNameKey(string recordName) => string.Format(fighterNamePattern, recordName);

        /// <summary>Ключ имени способности</summary>
        /// <param name="recordName">Имя записи способности</param>
        public string AbilityNameKey(string recordName) => string.Format(abilityNamePattern, recordName);

        /// <summary>Ключ имени баффа</summary>
        /// <param name="recordName">Имя записи баффа</param>
        public string BuffNameKey(string recordName) => string.Format(buffNamePattern, recordName);

        /// <summary>Имя бойца на текущем языке; перевода нет — имя записи</summary>
        /// <param name="recordName">Имя записи персонажа</param>
        public string GetFighterName(string recordName) => Translate(FighterNameKey(recordName), recordName);

        /// <summary>Имя способности на текущем языке; перевода нет — имя записи</summary>
        /// <param name="recordName">Имя записи способности</param>
        public string GetAbilityName(string recordName) => Translate(AbilityNameKey(recordName), recordName);

        /// <summary>Имя баффа на текущем языке; перевода нет — имя записи</summary>
        /// <param name="recordName">Имя записи баффа</param>
        public string GetBuffName(string recordName) => Translate(BuffNameKey(recordName), recordName);

        private static string Translate(string key, string recordName) =>
            Localization.HasTranslate(key) ? key.Translate() : recordName;

        private static PhraseTemplate[] DefaultPhrases()
        {
            string[] keys =
            {
                "BattleStart", "TurnStart", "SkipTurn", "AbilityUsed", "TriggerHeal",
                "Hit.Damage", "Hit.Crit", "Hit.Dodge", "Hit.NoDamage", "Hit.Heal", "Hit.Resist", "Hit.Affected",
                "BuffApplied", "BuffFailed", "BuffDispelled", "BuffExpired", "BuffDamage",
                "Death", "Revive", "BattleResult.Win", "BattleResult.Fail"
            };
            var phrases = new PhraseTemplate[keys.Length];
            for (var i = 0; i < keys.Length; i++)
                phrases[i] = new PhraseTemplate(keys[i], $"UIBattle.Log.{keys[i]}");
            return phrases;
        }

        private static TagColor[] DefaultColors() => new[]
        {
            new TagColor("Attack", new Color(1f, 0.35f, 0.35f)),
            new TagColor("Heal", new Color(0.4f, 1f, 0.45f)),
            new TagColor("Resist", new Color(0.45f, 0.75f, 1f)),
            new TagColor("Default", new Color(1f, 0.85f, 0.4f))
        };
    }
}
