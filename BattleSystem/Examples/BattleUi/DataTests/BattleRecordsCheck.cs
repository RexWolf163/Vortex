using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Vortex.BattleSystem.Examples.BattleUi.Config;
using Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Abilities;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Character.Presets;
using Vortex.BattleSystem.Traits.Presets;

namespace Vortex.BattleSystem.Examples.BattleUi.DataTests
{
    /// <summary>
    /// Что игрок увидит о записях боя: имена и иконки способностей, баффов и персонажей, описания и числа способностей.
    /// Без перевода имени показывается имя записи, без своей иконки — запасная: это замечания
    /// </summary>
    internal static class BattleRecordsCheck
    {
        private static readonly Regex TextKey = new(@"\{([^{}]+)\}");

        internal static void Run(GameBattleCheckRun run)
        {
            var grammar = BattleGrammar.Settings;
            var groups = run.Load<AbilityValueGroups>().SelectMany(asset => asset.Groups).ToList();

            var icons = run.Load<AbilityIconBinder>().SelectMany(asset => asset.List).Select(bind => bind.Id).ToHashSet();
            var buffs = run.Load<BuffPreset>();
            var numbers = buffs.ToDictionary(buff => buff.GuidPreset, GetNumbers);
            foreach (var ability in run.Load<AbilityPreset>())
            {
                CheckText(run, ability, "имя", grammar.AbilityNameKey(ability.Name));
                CheckIcon(run, ability, ability.Icon, icons.Contains(ability.GuidPreset));
                CheckValues(run, ability, groups, numbers);
            }

            icons = run.Load<BuffIconBinder>().SelectMany(asset => asset.List).Select(bind => bind.Id).ToHashSet();
            foreach (var buff in buffs)
            {
                CheckText(run, buff, "имя", grammar.BuffNameKey(buff.Name));
                CheckIcon(run, buff, buff.Icon, icons.Contains(buff.GuidPreset));
            }

            icons = run.Load<FighterIconBinder>().SelectMany(asset => asset.List).Select(bind => bind.Id).ToHashSet();
            foreach (var character in run.Load<ExampleCharacterPreset>())
            {
                CheckText(run, character, "имя", grammar.FighterNameKey(character.Name));
                CheckIcon(run, character, character.Icon, icons.Contains(character.GuidPreset));
            }
        }

        private static void CheckText(GameBattleCheckRun run, ScriptableObject record, string what, string key)
        {
            var missing = run.Texts.GetMissing(key);
            if (missing.Count == 0)
                run.Add(record, what, GameBattleCheckRun.Ok);
            else
                run.Add(record, what, GameBattleCheckRun.NoText, $"{key}: {string.Join(", ", missing)}");
        }

        private static void CheckIcon(GameBattleCheckRun run, ScriptableObject record, Sprite own, bool isOverridden)
        {
            if (own != null || isOverridden)
                run.Add(record, "иконка", GameBattleCheckRun.Ok);
            else
                run.Add(record, "иконка", GameBattleCheckRun.NoIcon, "показывается запасная");
        }

        /// <summary>
        /// Описание есть на всех языках, и каждый <c>{ключ}</c> в нём — группа, в которую входит число одной из логик
        /// способности или её баффа; число каждой логики входит в группу
        /// </summary>
        /// <param name="numbers">Числа баффов — логика и эффект — по guid записи</param>
        private static void CheckValues(GameBattleCheckRun run, AbilityPreset ability,
            IReadOnlyList<AbilityValueGroup> groups,
            IReadOnlyDictionary<string, List<(string Logic, BuffEffect Effect)>> numbers)
        {
            var descKey = string.Format(AbilityStatsHandler.DescPattern, ability.Name);
            CheckText(run, ability, "описание", descKey);

            var sources = new HashSet<(string Logic, BuffEffect Effect)>();
            foreach (var logic in ability.Behaviour.Slots.OfType<IAbilityValueSource>())
                if (logic is not ApplyBuff buff)
                    sources.Add((logic.GetType().Name, BuffEffect.None));
                else if (numbers.TryGetValue(buff.BuffId, out var own))
                    sources.UnionWith(own);

            foreach (var (language, text) in run.Texts.Get(descKey))
            foreach (var key in TextKey.Matches(text).Select(match => match.Groups[1].Value).Distinct())
            {
                var group = groups.FirstOrDefault(entry => entry.Key == key);
                if (group != null && group.Links.Any(link => sources.Contains((link.Logic, link.Effect))))
                    run.Add(ability, $"описание {language} {{{key}}}", GameBattleCheckRun.Ok);
                else
                    run.Add(ability, $"описание {language} {{{key}}}", GameBattleCheckRun.UnknownTextKey,
                        group == null ? "группы с таким ключом нет" : "у способности нет чисел этой группы");
            }

            foreach (var source in sources)
            {
                var name = source.Effect == BuffEffect.None ? source.Logic : $"{source.Logic} / {source.Effect}";
                if (groups.Any(group => group.Links.Any(link => (link.Logic, link.Effect) == source)))
                    run.Add(ability, name, GameBattleCheckRun.Ok);
                else
                    run.Add(ability, name, GameBattleCheckRun.NoValueGroup, "число не входит в группы");
            }
        }

        /// <summary>Числа баффа: какая логика их даёт и под каким эффектом способность их называет</summary>
        private static List<(string Logic, BuffEffect Effect)> GetNumbers(BuffPreset buff) =>
            AbilityLogicsBus.GetBuffValueSources(buff.Behaviour.Slots)
                .Select(number => (number.Source.GetType().Name, number.Effect)).ToList();
    }
}
