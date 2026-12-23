using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Запрос предрасчёта одной способности: отказ без волны, если запуск невозможен уже сейчас, иначе волна запроса и
    /// чтение её ответа и чисел. Проб выбора не ставит.
    /// </summary>
    /// <remarks>
    /// Волна запроса считается видом «проба», но это не проба выбора: способность она не применяет, и логики отличают её
    /// по <see cref="ForecastData.IsLaunch"/>. Вид нужен, чтобы запрос не мог задеть бой: поля, наборы черт и броски
    /// основа в пробе защищает сама. Черта, которая ответила на запрос наложением, получит отказ и ошибку в лог.
    /// </remarks>
    internal static class ForecastRequestController
    {
        /// <summary>
        /// Черновик отказа, который виден без волны; цену в этом случае никто не считал. Есть ли отказ, решает
        /// <see cref="AvailabilityController.FindRequestRefusal"/>
        /// </summary>
        /// <param name="ability">Способность</param>
        /// <param name="targets">Допустимые цели всех её видов, с суженным выбором игрока, — для волны запроса</param>
        /// <param name="selectable">Из них — только строки, которые выбирает игрок, — для чтения ответа</param>
        /// <returns>Черновик с ответом «нельзя»; null — нужна волна запроса</returns>
        internal static ForecastDraft FindRefusal(TraitInstance ability, out TargetsByKind targets,
            out TargetsByKind selectable)
        {
            var kinds = AbilitySlotsController.GetComposition(ability).TargetKinds;
            var allowed = TargetsController.GetAllowed(AbilitySlotsController.GetOwner(ability), kinds);
            var reason = AvailabilityController.FindRequestRefusal(ability,
                TargetsController.GetSelectable(allowed, kinds), out selectable);
            targets = TargetsController.ReplaceSelectable(allowed, selectable);
            return reason == null
                ? null
                : new ForecastDraft(ability, AvailabilityAnswer.Refused(reason, new PriceLine[0]), selectable,
                    new ImpactNumber[0], new AbilityTrial[0]);
        }

        /// <summary>Поставить волну запроса. Вызывать, когда основа разрешает начать пробу</summary>
        /// <param name="ability">Способность</param>
        /// <param name="targets">Допустимые цели всех её видов</param>
        /// <param name="completed">
        /// Действие запроса завершено — в том числе отменено боевым запуском. Отсюда уже можно ставить следующую волну;
        /// исключения основа не изолирует
        /// </param>
        /// <exception cref="InvalidOperationException">Основа отклонила корень</exception>
        internal static void Place(TraitInstance ability, TargetsByKind targets, Action<BattleAction> completed)
        {
            var hero = AbilitySlotsController.GetOwner(ability);
            var root = hero.PlaceRoot(ability, ExampleCallKinds.AbilityForecast, new[] { hero },
                ForecastData.Request(targets), null, kind: CalculationKind.Preview) ??
                       throw new InvalidOperationException($"{ability}: основа отклонила волну запроса предрасчёта.");
            root.Action.OnCompleted += completed;
        }

        /// <summary>Прочитать ответ и числа завершённого запроса. Отменённый не читают</summary>
        /// <param name="ability">Способность</param>
        /// <param name="selectable">
        /// Суженные строки на выбор игрока — из <see cref="FindRefusal"/>, а не все цели запроса: по ним строят пробы
        /// </param>
        /// <param name="action">Действие запроса</param>
        /// <returns>Черновик без проб</returns>
        /// <exception cref="InvalidOperationException">
        /// Волна сорвалась, поставила ещё корни или дочерние кадры, изменила поля, не дала ответа или несёт чужие вклады
        /// в удар
        /// </exception>
        internal static ForecastDraft Read(TraitInstance ability, TargetsByKind selectable, BattleAction action)
        {
            var root = action.FirstRoot;
            if (action.IsBroken)
                throw new InvalidOperationException(
                    $"{ability}: волна запроса сорвалась — {root.Status}, причина в логе выше.");
            if (action.PreviewLogs.Count != 1)
                throw new InvalidOperationException(
                    $"{ability}: в запросе корней {action.PreviewLogs.Count}, а нужен один — черта ответила на запрос " +
                    "своим корнем.");
            var log = action.PreviewLogs[0];
            if (log.Frames.Count != 1)
                throw new InvalidOperationException(
                    $"{ability}: в волне запроса кадров {log.Frames.Count}, а нужен один — черта ответила на запрос " +
                    "дочерним кадром.");
            if (log.Frames[0].Changes.Count > 0)
                throw new InvalidOperationException(
                    $"{ability}: волна запроса изменила поля пешек, полей — {log.Frames[0].Changes.Count}. Запрос только " +
                    "спрашивает: платить и бить можно при запуске.");

            HitContributionController.CheckAuthors(root.Metadata, ability);
            var answer = AvailabilityController.FindAnswer(root.Metadata) ?? throw new InvalidOperationException(
                $"{ability}: волна запроса не дала ответа о доступности — в способности нет «итога доступности».");
            return new ForecastDraft(ability, answer, selectable,
                AbilityJournal.Read<ImpactNumber>(root.Metadata, ExampleJournalTags.AbilityForecast),
                new AbilityTrial[0]);
        }
    }
}
