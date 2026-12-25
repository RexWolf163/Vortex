using System;
using System.Collections.Generic;
using UnityEditor;
using Vortex.BattleSystem.Examples.DataTests.Parts;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.DataTests
{
    /// <summary>
    /// Данные боя: один раздел Data Tests на все пакеты образца. Подгруппы отчёта — виды проблем, их объявляют части
    /// раздела (<see cref="IBattleCheckPart"/>).
    /// </summary>
    /// <remarks>
    /// Новая проверка данных боя — новая часть в списке <see cref="Parts"/>. Прогон последовательный; исключение части
    /// обрывает его целиком, отчёт остаётся прежним.
    /// </remarks>
    public sealed class BattleDataCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-examples";

        private static readonly IBattleCheckPart[] Parts =
        {
            new AbilityCompositionCheck(),
            new BuffCompositionCheck(),
            new DamageTypeCheck(),
            new HitReactionPriorityCheck(),
            new ReactionPlacementCheck(),
            new ValidatorSlotCheck(),
            new VocabularyCatalogCheck(),
            new LaunchStepLimitCheck(),
            new TurnActionCountersCheck(),
            new CombatMathSettingsCheck(),
            new CharacterBasicAttackCheck(),
            new AbilityLimitCheck(),
        };

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var run = new BattleCheckRun(settings, progress);
            var categories = new List<FindingCategory> { BattleCheckRun.Ok, BattleCheckRun.NoAsset };
            foreach (var part in Parts)
            {
                categories.AddRange(part.Problems);
                part.Run(run);
            }

            return new CheckReport(CheckId, Title, DateTime.Now, categories, run.Findings, run.ScannedFiles, 0);
        }

        [MenuItem(DataTestsMenu.Root + "Battle", false, DataTestsMenu.ChecksPriority + 61)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<BattleDataCheck>();
    }
}
