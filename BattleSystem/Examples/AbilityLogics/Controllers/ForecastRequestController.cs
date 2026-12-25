using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Запрос предрасчёта одной способности: отказ без волны, если запуск невозможен уже сейчас, иначе волна запроса и
    /// чтение её ответа и чисел.
    /// </summary>
    /// <remarks>
    /// Волна запроса — обычный корень боя, но бой она менять не должна: способность не применяется, и логики отличают
    /// запрос по <see cref="ForecastData.IsLaunch"/>. Ответила черта на запрос корнем, дочерним кадром или правкой поля —
    /// чтение ответа бросит исключение, и бой уйдёт в «Отказ»: настоящие значения уже задеты. Правку счётчика, факт и
    /// бросок чтение не увидит — не делать их на запрос обязана сама логика.
    /// </remarks>
    internal static class ForecastRequestController
    {
        /// <summary>
        /// Черновик отказа, который виден без волны; цену в этом случае никто не считал. Есть ли отказ, решает
        /// <see cref="AvailabilityController.FindRequestRefusal"/>
        /// </summary>
        /// <param name="ability">Способность</param>
        /// <param name="targets">Допустимые цели всех её видов, с суженным выбором игрока, — для волны запроса</param>
        /// <param name="selections">Из них же — что выбирает игрок, — для чтения ответа</param>
        /// <returns>Черновик с ответом «нельзя»; null — нужна волна запроса</returns>
        internal static ForecastDraft FindRefusal(TraitInstance ability, out TargetsByKind targets,
            out IReadOnlyList<TargetSelection> selections)
        {
            var kinds = AbilitySlotsController.GetComposition(ability).TargetKinds;
            var allowed = TargetsController.GetAllowed(AbilitySlotsController.GetOwner(ability), kinds);
            var reason = AvailabilityController.FindRequestRefusal(ability,
                TargetsController.GetSelectable(allowed, kinds), out var narrowed);
            targets = TargetsController.ReplaceSelectable(allowed, narrowed);
            selections = TargetsController.GetSelections(narrowed, kinds);
            return reason == null
                ? null
                : new ForecastDraft(ability, AvailabilityAnswer.Refused(reason, new PriceLine[0]), selections,
                    new ImpactNumber[0]);
        }

        /// <summary>Поставить волну запроса. Вызывать при опущенном признаке превью</summary>
        /// <param name="ability">Способность</param>
        /// <param name="targets">Допустимые цели всех её видов</param>
        /// <param name="completed">
        /// Действие запроса завершено. Отсюда уже можно ставить следующую волну; исключения основа не изолирует
        /// </param>
        /// <exception cref="InvalidOperationException">Основа отклонила корень</exception>
        internal static void Place(TraitInstance ability, TargetsByKind targets, Action<BattleAction> completed)
        {
            var hero = AbilitySlotsController.GetOwner(ability);
            var root = hero.PlaceRoot(ability, ExampleCallKinds.AbilityForecast, new[] { hero },
                ForecastData.Request(targets), null) ??
                       throw new InvalidOperationException($"{ability}: основа отклонила волну запроса предрасчёта.");
            root.Action.OnCompleted += completed;
        }

        /// <summary>Прочитать ответ и числа завершённого запроса</summary>
        /// <param name="ability">Способность</param>
        /// <param name="selections">Что выбирает игрок — из <see cref="FindRefusal"/>, а не все цели запроса</param>
        /// <param name="action">Действие запроса</param>
        /// <returns>Черновик</returns>
        /// <exception cref="InvalidOperationException">
        /// Волна сорвалась, поставила ещё корни или дочерние кадры, изменила поля, не дала ответа или несёт чужие вклады
        /// в удар
        /// </exception>
        internal static ForecastDraft Read(TraitInstance ability, IReadOnlyList<TargetSelection> selections,
            BattleAction action)
        {
            var root = action.FirstRoot;
            if (action.IsBroken)
                throw new InvalidOperationException(
                    $"{ability}: волна запроса сорвалась — {root.Status}, причина в логе выше.");
            if (action.RootLogs.Count != 1)
                throw new InvalidOperationException(
                    $"{ability}: в запросе корней {action.RootLogs.Count}, а нужен один — черта ответила на запрос " +
                    "своим корнем.");
            var log = action.RootLogs[0];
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
            return new ForecastDraft(ability, answer, selections,
                AbilityJournal.Read<ImpactNumber>(root.Metadata, ExampleJournalTags.AbilityForecast));
        }
    }
}
