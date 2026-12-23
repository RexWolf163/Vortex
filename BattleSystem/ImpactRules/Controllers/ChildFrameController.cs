using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Постановка дочернего кадра из реакции: проверка, что вызов этой реакции идёт, действующий исполнитель, цели кадра —
    /// пешки основы, запрос — сборщику реакции. Метаданные кадра, проверки вида и фактических целей — у
    /// <see cref="CallMetadataController"/>.
    /// </summary>
    public static class ChildFrameController
    {
        /// <summary>
        /// Поставить дочерний кадр из реакции (атомарная инициация): источник — пешка владельца реакции, цели — цели
        /// кадра, метаданные — общая часть кадра, цепочка + подпись реакции. Вход принимается только во время вызова
        /// этой реакции; сохранённый вход отклоняется. Виды резерва основы этим входом не ставятся.
        /// </summary>
        /// <param name="context">Вход реакции</param>
        /// <param name="executor">
        /// Исполнитель дочернего кадра — действующий носитель из набора пешки-владельца реакции: призрак и отключённый
        /// не считаются
        /// </param>
        /// <param name="callKind">Вид обращения</param>
        /// <param name="actualTargets">Фактические цели — из целей кадра</param>
        /// <param name="executorData">
        /// Данные исполнителя — запись журнала дочернего кадра до его логик («данные постановщика»); null — без записи
        /// </param>
        /// <returns>
        /// Прошёл проверки основы и передан сборщику; нет — нарушение контракта (ошибка в лог). Отказ сборщика
        /// ImpactWave — в его логе
        /// </returns>
        public static bool RequestChildFrame(in ReactionContext context, ILogicCarrier executor, string callKind,
            IReadOnlyList<BasePawn> actualTargets, object executorData)
        {
            if (BaseState.Frame is not { Requests: { } requests } frame ||
                !ReferenceEquals(requests, context.Requests))
            {
                BattleBaseTools.Error("Дочерний кадр не из текущего вызова реакции.");
                return false;
            }

            if (executor == null)
            {
                BattleBaseTools.Error("Дочерний кадр без исполнителя.");
                return false;
            }

            if (context.OwnerPawn.FindEntry(executor)?.IsExpectedFor(callKind, null) != true)
            {
                BattleBaseTools.Error($"Исполнитель дочернего кадра {executor} не действует в наборе пешки " +
                                      $"{context.OwnerPawn}: призрак и отключённый не считаются.");
                return false;
            }

            return AddChildFrame(frame, requests, context.OwnerPawn, context.Targets, executor, callKind,
                actualTargets, executorData, false);
        }

        /// <summary>
        /// Внутренний вход основы: дочерний кадр эффектов наложения или снятия из реакции эффектов — исполнитель тот же,
        /// фактическая цель — пешка-источник, цели кадра — цели текущего кадра. Только виды кадра резерва основы.
        /// </summary>
        /// <returns>Передан сборщику; нет — нарушение (ошибка в лог)</returns>
        internal static bool RequestBaseFrame(BasePawn pawn, IReadOnlyList<object> frameTargets,
            ILogicCarrier executor, string callKind)
        {
            if (BaseState.Frame is not { Requests: { } requests } frame)
            {
                BattleBaseTools.Error("Кадр эффектов основы вне вызова реакции.");
                return false;
            }

            return AddChildFrame(frame, requests, pawn, frameTargets, executor, callKind, new[] { pawn }, null, true);
        }

        /// <summary>
        /// Общая часть постановки: цели кадра — пешки основы, метаданные из кадра реакции, запрос — сборщику текущей
        /// реакции
        /// </summary>
        private static bool AddChildFrame(in CurrentFrame frame, IImpactRequestCollector requests, BasePawn source,
            IReadOnlyList<object> targets, ILogicCarrier executor, string callKind,
            IReadOnlyList<BasePawn> actualTargets, object executorData, bool baseOwned)
        {
            var frameTargets = new IImpactParticipant[targets.Count];
            var framePawns = new BasePawn[targets.Count];
            for (var i = 0; i < frameTargets.Length; i++)
            {
                if (targets[i] is not BasePawn pawn)
                {
                    BattleBaseTools.Error("Цель кадра — не пешка основы.");
                    return false;
                }

                frameTargets[i] = pawn;
                framePawns[i] = pawn;
            }

            var metadata = CallMetadataController.ForChildFrame(frame, framePawns, executor, callKind, actualTargets,
                executorData, baseOwned);
            if (metadata == null)
                return false;

            requests.Add(new ImpactRequest(source, frameTargets, metadata));
            return true;
        }
    }
}
