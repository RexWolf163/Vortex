using System.Collections.Generic;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests.Parts
{
    /// <summary>
    /// Слот валидатора настроек основы: в нём стоит валидатор Logic base. Пустой слот выключает правило лимита ресурса
    /// молча — ошибка; другой валидатор — предупреждение (замена — право проекта, но правило Logic base тогда не
    /// действует).
    /// </summary>
    internal sealed class ValidatorSlotCheck : IBattleCheckPart
    {
        private static readonly FindingCategory EmptySlot = new("empty-slot", "Слот валидатора пуст",
            FindingSeverity.Error);

        private static readonly FindingCategory OtherValidator = new("other-validator", "В слоте другой валидатор",
            FindingSeverity.Warning);

        /// <inheritdoc />
        public IReadOnlyList<FindingCategory> Problems { get; } = new[] { EmptySlot, OtherValidator };

        /// <inheritdoc />
        public void Run(BattleCheckRun run)
        {
            if (!run.TryLoadSettings<BattleSystemImpactRulesSettings>(BattleSystemImpactRulesSettings.ResourcePath,
                    out var asset))
                return;

            const string expected = nameof(ResourceLimitValidator);
            var location = BattleCheckRun.Locate(asset, nameof(asset.Validator));
            var validator = asset.Validator;
            if (validator == null)
                run.Add(location, expected, EmptySlot,
                    $"слот пуст — правило лимита ресурса не действует; поставить {expected} с приоритетом 0");
            else if (validator is ResourceLimitValidator)
                run.Add(location, expected, BattleCheckRun.Ok);
            else
                run.Add(location, expected, OtherValidator,
                    $"в слоте {validator.GetType().Name} — правило лимита ресурса Logic base не действует");
        }
    }
}
