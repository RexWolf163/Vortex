using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.Character.Presets;
using Vortex.BattleSystem.Traits.Presets;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Персонажи: в обычной атаке каждого ровно один удар обычной атаки (<see cref="BasicAttackHit"/>)
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Персонаж без обычной атаки пропускается: проверять нечего, а о незаданной атаке сообщает самопроверка
    /// пресета (раздел Self Checks).</item>
    /// <item>Обычная атака ищется среди пресетов способностей по guid, удары считаются в её слотах поведения: только
    /// оттуда их берёт бой. Остальные ошибки её сборки, в том числе пустой слот, называет
    /// <see cref="AbilityCompositionCheck"/>: норма здесь говорит только о числе ударов.</item>
    /// <item>Пресеты в папках, исключённых из проверок, не видны: обычная атака оттуда даст «пресет не найден».</item>
    /// </list>
    /// </remarks>
    internal sealed class CharacterBasicAttackCheck : IBattleCheckPart
    {
        private static readonly FindingCategory NoPreset = new("character-attack-no-preset",
            "Персонажи: пресет обычной атаки не найден", FindingSeverity.Error);

        private static readonly FindingCategory WrongHits = new("character-attack-hits",
            "Персонажи: в обычной атаке не один удар обычной атаки", FindingSeverity.Error);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { NoPreset, WrongHits };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            var characters = run.FindPresets(typeof(ExampleCharacterPreset));
            if (characters.Count == 0)
                return;

            // Обычная атака у персонажей бывает общей: каждая способность проверяется один раз за прогон
            var verdicts = new Dictionary<string, (FindingCategory, string)>(StringComparer.Ordinal);
            foreach (var (_, ability) in run.Load<AbilityPreset>(run.FindPresets(typeof(AbilityPreset))))
                verdicts[ability.GuidPreset] = CheckAbility(ability);

            foreach (var (path, character) in run.Load<ExampleCharacterPreset>(characters))
            {
                var guid = character.Composition.BasicAttack;
                if (string.IsNullOrEmpty(guid))
                    continue;

                var (category, details) = FindVerdict(guid, verdicts);
                run.Add(new FindingLocation(path, 0, $"{nameof(ExampleCharacterPreset)} «{character.name}»",
                    "composition.basicAttack"), character.name, category, details);
            }
        }

        /// <summary>Годится ли способность в обычные атаки: вид находки и пояснение, у нормы — без пояснения</summary>
        private static (FindingCategory Category, string Details) CheckAbility(AbilityPreset ability)
        {
            var count = ability.Behaviour.Slots.Count(logic => logic is BasicAttackHit);
            return count == 1
                ? (BattleCheckRun.Ok, null)
                : (WrongHits, $"в способности «{ability.name}» ударов {nameof(BasicAttackHit)}: {count}, нужен ровно " +
                              "один — по нему считают способности от обычной атаки");
        }

        private static (FindingCategory Category, string Details) FindVerdict(string guid,
            IReadOnlyDictionary<string, (FindingCategory, string)> verdicts) =>
            verdicts.TryGetValue(guid, out var verdict)
                ? verdict
                : (NoPreset, $"пресета способности с guid «{guid}» среди проверяемых ассетов нет");
    }
}
