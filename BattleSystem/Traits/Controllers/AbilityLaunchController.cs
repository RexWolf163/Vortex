using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.Traits.Bus;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Ход запуска способности: вопросы к плану, постановка шагов, продолжение шага, исходы запуска и их рассылка.
    /// Единственный писатель исхода запуска. Доступность способности спрашивает у <see cref="LaunchCheckController"/>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Признак «ждём ответа стратегии» стоит только на время вопроса к плану: к постановке шага и рассылкам он уже
    /// снят.</item>
    /// <item>Порядок на каждом конечном исходе: исход → <see cref="AbilityLaunch.CallOnFinished"/> → событие шины
    /// («оборван» и любой исход пробы — без события) → запуск отпускает действие, в том числе после исключения
    /// подписчика.</item>
    /// <item>Проба — запуск при поднятом признаке превью. Её итог полон только после действия, поэтому после первого
    /// шага любой её исход ставится по его завершении.</item>
    /// <item>По завершении действия и у боя, и у пробы проверяется, не испорчено ли оно, у пробы — ещё не отменена ли она: и
    /// то и другое возможно после ответа плана «конец». Действие у запуска из логики общее, поэтому обрыв любого корня в
    /// нём обрывает все запуски, которые ждут его завершения.</item>
    /// <item>Продолжение шага приходит от основы вне логик и до отметки завершения корня, поэтому действие первого корня ещё
    /// не завершено и подписка на его завершение принимается; следующий шаг берёт всю общую часть первого корня и
    /// входит в то же действие. Исключение в продолжении из него не выходит: запуск оборван, исключение передаётся в
    /// общий обработчик необработанных исключений UniTask последним оператором.</item>
    /// <item>Обработчик завершения действия исключения не перехватывает: живучесть подписчиков — забота потребителя.</item>
    /// <item>Запуски не хранятся: контекст и запуск живут в замыкании продолжения и обработчика завершения действия.</item>
    /// </list>
    /// </remarks>
    internal static class AbilityLaunchController
    {
        /// <summary>Черта — способность</summary>
        /// <param name="ability">Черта</param>
        /// <param name="paramName">Имя параметра для исключения</param>
        /// <returns>Та же черта</returns>
        /// <exception cref="ArgumentException">null или не способность</exception>
        internal static TraitInstance AsAbility(TraitInstance ability, string paramName) =>
            ability is { Definition: AbilityDefinition }
                ? ability
                : throw new ArgumentException($"«{ability}» — не способность.", paramName);

        /// <summary>
        /// Запуск способности: не из стратегии, проверка запуска ответила «да», выбранные цели — из допустимых; затем
        /// контекст, вопрос к плану и первый шаг
        /// </summary>
        /// <param name="ability">Способность</param>
        /// <param name="candidates">Кандидаты в цели для проверки</param>
        /// <param name="selectedTargets">Выбранные цели</param>
        /// <param name="callerData">Данные спрашивающего</param>
        /// <returns>Запуск — оконченный или идущий</returns>
        internal static AbilityLaunch Launch(TraitInstance ability, IReadOnlyList<BasePawn> candidates,
            IReadOnlyList<BasePawn> selectedTargets, object callerData)
        {
            var kind = PreviewController.CurrentKind;
            var launch = new AbilityLaunch(ability, kind);
            if (StrategyCallController.IsAwaiting)
            {
                TraitsTools.Error($"Запуск способности {ability} во время ответа стратегии проверки или плана: " +
                                  "стратегии только читают.");
                Finish(launch, LaunchOutcome.Aborted);
                return launch;
            }

            var answer = LaunchCheckController.Check(ability, candidates, callerData);
            if (!answer.IsAllowed)
                return Reject(launch, answer.ReasonKey);
            if (!LaunchCheckController.IsSubset(selectedTargets, answer.AllowedTargets))
                return Reject(launch, LaunchRejectReasons.InvalidTargets);

            Advance(ability, new LaunchContext(ability, selectedTargets, callerData, kind), launch);
            return launch;
        }

        /// <summary>
        /// Отклонить запуск: ошибка в лог (запуск без согласия проверки — нарушение контракта вызывающего), исход
        /// «отклонён» с ключом
        /// </summary>
        private static AbilityLaunch Reject(AbilityLaunch launch, string reasonKey)
        {
            TraitsTools.Error($"Запуск способности {launch.Ability} отклонён: {reasonKey}.");
            Finish(launch, LaunchOutcome.Rejected, reasonKey);
            return launch;
        }

        /// <summary>
        /// Спросить план и исполнить его ответ: незаданный — ошибка в лог, «оборван»; «конец» — «завершён»; иначе
        /// поставить шаг. Одинаково при запуске и в продолжении шага
        /// </summary>
        private static void Advance(TraitInstance ability, LaunchContext context, AbilityLaunch launch)
        {
            var strategy = ((AbilityDefinition)ability.Definition).LaunchPlan;
            LaunchStep step;
            using (StrategyCallController.Enter())
                step = strategy.Next(context);

            if (!step.IsDefined)
            {
                TraitsTools.Error($"План запуска способности {ability} не задал ответ на шаге {context.StepIndex}.");
                Abort(launch);
            }
            else if (step.IsEnd)
                FinishAfterAction(launch, LaunchOutcome.Completed);
            else
                PlaceStep(ability, context, launch, step);
        }

        /// <summary>
        /// Поставить шаг: предел шагов из настроек пакета больше 0 и шагов уже поставлено столько — ошибка в лог,
        /// «оборван»; иначе корень с исполнителем-способностью и продолжением, со второго шага — со всей общей частью
        /// первого корня; отказ основы (ошибка в лог пишет основа) — «оборван»; поставлен — шаг записан в контекст сразу
        /// после возврата, а проба после первого шага ждёт завершения действия: оно приходит, даже если до продолжения
        /// дело не дошло. Настройки впервые читаются при постановке шага 0 — их отказ уходит вызывающему запуска
        /// </summary>
        private static void PlaceStep(TraitInstance ability, LaunchContext context, AbilityLaunch launch,
            LaunchStep step)
        {
            var limit = TraitsSettingsController.Get().MaxLaunchSteps;
            if (limit > 0 && context.StepIndex >= limit)
            {
                TraitsTools.Error($"План запуска способности {ability} превысил предел шагов {limit}.");
                Abort(launch);
                return;
            }

            var inherit = context.FirstRoot == null ? default : RootInheritance.All(context.FirstRoot.Metadata);
            var root = ability.Owner.PlaceRoot(ability, step.CallKind, step.ActualTargets, step.ExecutorData,
                _ => Continue(ability, context, launch), inherit);
            if (root == null)
            {
                Abort(launch);
                return;
            }

            context.StepPlaced(root);
            if (launch.Action != null)
                return;

            launch.Action = root.Action;
            if (launch.Kind == CalculationKind.Preview)
                launch.Action.OnCompleted += action => Finish(launch, Resolve(action, launch.PlannedOutcome));
        }

        /// <summary>
        /// Продолжение шага: действие испорчено или проба отменена — план не спрашивают, после действия исход «оборван» или
        /// «отменён»; способность не действует — «прерван» после действия; иначе — следующий ответ плана. Исключение из
        /// продолжения не выходит
        /// </summary>
        private static void Continue(TraitInstance ability, LaunchContext context, AbilityLaunch launch)
        {
            try
            {
                if (launch.Action.IsBroken || launch.Action.IsCancelled)
                {
                    FinishAfterAction(launch, LaunchOutcome.Cancelled);
                    return;
                }

                if (!LaunchCheckController.IsActive(ability))
                {
                    FinishAfterAction(launch, LaunchOutcome.Interrupted);
                    return;
                }

                Advance(ability, context, launch);
            }
            catch (Exception exception)
            {
                if (!launch.IsFinished)
                {
                    try
                    {
                        Abort(launch);
                    }
                    catch (Exception subscriberException)
                    {
                        Publish(subscriberException);
                    }
                }

                Publish(exception);
            }
        }

        /// <summary>
        /// Оборвать запуск: у пробы после первого шага — по завершении действия, иначе сразу. Проба при этом портит своё
        /// действие: запуск мог начаться из логики, и тот, кто начал действие, иначе принял бы неполный итог за целый
        /// </summary>
        private static void Abort(AbilityLaunch launch)
        {
            if (launch.Kind == CalculationKind.Preview && launch.Action != null)
            {
                PreviewController.MarkIncomplete(launch.Action);
                FinishAfterAction(launch, LaunchOutcome.Aborted);
            }
            else
                Finish(launch, LaunchOutcome.Aborted);
        }

        /// <summary>
        /// Поставить исход по завершении действия: шагов ещё не было — действия нет, исход сразу; проба завершения уже
        /// ждёт — исход только запоминается; бой подписывается сейчас
        /// </summary>
        private static void FinishAfterAction(AbilityLaunch launch, LaunchOutcome outcome)
        {
            if (launch.Action == null)
                Finish(launch, outcome);
            else if (launch.Kind == CalculationKind.Preview)
                launch.PlannedOutcome = outcome;
            else
                launch.Action.OnCompleted += action => Finish(launch, Resolve(action, outcome));
        }

        /// <summary>
        /// Исход с учётом судьбы действия: ошибка важнее отмены, отмена — ответа плана. Отменённой бывает только проба
        /// </summary>
        private static LaunchOutcome Resolve(BattleAction action, LaunchOutcome outcome)
        {
            if (outcome == LaunchOutcome.Aborted || action.IsBroken)
                return LaunchOutcome.Aborted;
            return action.IsCancelled ? LaunchOutcome.Cancelled : outcome;
        }

        /// <summary>
        /// Конечный исход: исход → «окончен» → событие шины («оборван» и проба — без события) → действие отпущено: запуск
        /// раздан подписчикам, и сохранённый кем-то запуск держал бы журналы всех корней действия
        /// </summary>
        private static void Finish(AbilityLaunch launch, LaunchOutcome outcome, string reasonKey = null)
        {
            launch.Finish(outcome, reasonKey);
            try
            {
                launch.CallOnFinished();
                CallBus(launch);
            }
            finally
            {
                launch.Action = null;
            }
        }

        /// <summary>Событие шины по исходу запуска; «оборван» и проба — без события</summary>
        private static void CallBus(AbilityLaunch launch)
        {
            if (launch.Kind == CalculationKind.Preview)
                return;

            switch (launch.Outcome)
            {
                case LaunchOutcome.Rejected:
                    TraitsBus.CallOnLaunchRejected(launch);
                    break;
                case LaunchOutcome.Completed:
                case LaunchOutcome.Interrupted:
                    TraitsBus.CallOnLaunchCompleted(launch);
                    break;
            }
        }

        /// <summary>
        /// Передать исключение в общий обработчик необработанных исключений UniTask. Отмену UniTask публикует без
        /// исходного сообщения и стека и только при <see cref="UniTaskScheduler.PropagateOperationCanceledException"/>:
        /// исходная отмена всегда пишется ошибкой в лог, а в обработчик уходит, только если настройка включена
        /// </summary>
        private static void Publish(Exception exception)
        {
            if (exception is OperationCanceledException)
            {
                TraitsTools.Error($"Отмена в продолжении шага запуска способности: {exception}");
                if (!UniTaskScheduler.PropagateOperationCanceledException)
                    return;
            }

            UniTask.FromException(exception).Forget();
        }
    }
}
