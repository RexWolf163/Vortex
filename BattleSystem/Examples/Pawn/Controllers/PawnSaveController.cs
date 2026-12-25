using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Pawn.Model.Enums;
using Vortex.BattleSystem.Traits.Bus;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Controllers;

namespace Vortex.BattleSystem.Examples.Pawn.Controllers
{
    /// <summary>Снятие состояния готовой пешки для сохранения боя и переноса в персонажа.</summary>
    public static class PawnSaveController
    {
        /// <summary>
        /// Снять состояние: имя, класс, значения по карте (чистое и игровое; у ресурса — одно), снимки черт и копии
        /// расширений. Значения в моменте в состояние не входят.
        /// </summary>
        /// <remarks>
        /// Порядок: стадия «готова», затем свободный ImpactWave, затем опущенный признак превью, затем пустые накопители
        /// всех полей карты — все проверки до правил значений; затем правила (ресурс не выше ограничителя, значения в
        /// моменте — 0); затем значения полей; затем снимки черт и копии расширений. Отказ — ошибка в лог с именем пешки,
        /// результат null; пешка не меняется.
        /// <para>
        /// При поднятом признаке превью состояние не снимается: расширения копируются по свойствам, а числа волновых
        /// счётчиков в это время читаются из превью и пишутся в превью — копия получила бы не настоящие числа.
        /// </para>
        /// <para>
        /// Непустой накопитель вне расчёта оставляет логика, записавшая в поле не участника своего кадра: значение без
        /// этой записи неполно, поэтому снятие отказывает.
        /// </para>
        /// </remarks>
        /// <param name="pawn">Готовая пешка</param>
        /// <returns>Состояние; null — отказ</returns>
        public static PawnSaveData TakeState(this ExamplePawn pawn)
        {
            if (pawn.Lifecycle != PawnLifecycle.Ready)
                return Fail(pawn, $"стадия «{pawn.Lifecycle}», а нужна «готова»");
            if (ImpactWaveBus.IsBusy)
                return Fail(pawn, "ImpactWave занят");
            if (ImpactWaveBus.IsPreview)
                return Fail(pawn, "поднят признак превью");
            foreach (var definition in ExamplePawnMap.Definitions)
            {
                var parameter = pawn.GetParameter(definition.Key);
                if (parameter.Value.Accumulator != 0 || (!definition.IsResource && parameter.Pure.Accumulator != 0))
                    return Fail(pawn, $"накопитель «{definition.Key}» не пуст — расчёт не закончен");
            }
            if (!PawnValueRules.CheckSnapshot(pawn))
                return null;

            var values = new Dictionary<string, long>(StringComparer.Ordinal);
            var pureValues = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var definition in ExamplePawnMap.Definitions)
            {
                var parameter = pawn.GetParameter(definition.Key);
                values.Add(definition.Key, parameter.Value.RealValue);
                if (!definition.IsResource)
                    pureValues.Add(definition.Key, parameter.Pure.RealValue);
            }

            var traits = TraitsBus.TakeSnapshot(pawn);
            if (traits == null)
                return Fail(pawn, "снимки черт не получены");

            var extensions = new List<IPawnExtension>(pawn.Extensions.Count);
            foreach (var extension in pawn.Extensions.Values)
                extensions.Add(PawnExtensionRules.Copy(extension));
            return new PawnSaveData(pawn.Id, pawn.ClassKey, pawn.Level, values, pureValues, traits,
                extensions.ToArray());
        }

        private static PawnSaveData Fail(ExamplePawn pawn, string problem)
        {
            PawnTools.Error(PawnTools.SnapshotEntry, pawn.Id, problem);
            return null;
        }
    }
}
