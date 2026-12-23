using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Execution;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Метаданные запросов — единый построитель для корня и дочернего кадра: причина из текущего кадра основы, перенос
    /// общей части, рост цепочки подписей, одна проверка вида (резерв основы), проверка целей; проверка подписи в
    /// цепочке. Цепочка и фактические цели хранятся неизменяемыми копиями; данные исполнителя не наследуются. Дочерний
    /// кадр ставит <see cref="ChildFrameController"/>.
    /// </summary>
    public static class CallMetadataController
    {
        // Содержимое записи вида расчёта — общие объекты: запись есть в журнале каждого кадра
        private static readonly object LiveKind = CalculationKind.Live;
        private static readonly object PreviewKind = CalculationKind.Preview;

        /// <summary>
        /// Метаданные корня и ссылка на него. Причина: идёт логика — общая часть её кадра, цепочка + подпись реакции
        /// (если кадр — реакция), действие кадра; вне логик — свежий корень: цепочка пуста, приёмник фактов и фаза от
        /// владельца расчёта (списка доступных пешек), кроме частей, взятых вызывающим из метаданных другого корня; взятая цепочка присоединяет к
        /// действию источника (завершённое — ошибка), иначе — новое действие без наборов счётчиков (их подключает
        /// команда после постановки). В конец — подпись корня (исполнитель + вид). Исполнителя может не быть — капсула
        /// запишет «цель недоступна», а в подписи корня автором стоит носитель основы: цепочка растёт и без исполнителя;
        /// вид обязателен. Вид расчёта корня — вид его действия, у нового действия — запрошенный. При отказе ничего не
        /// изменено, кроме одного: отказ по пределу цепочки отмечает пробу испорченной.
        /// </summary>
        /// <param name="roster">Список доступных пешек — приёмник фактов и фаза свежего корня</param>
        /// <param name="fieldSnapshot">Снимок доступных пешек на момент постановки — по нему проверяются фактические цели</param>
        /// <param name="inherit">Части метаданных другого корня; только вне логик</param>
        /// <param name="baseOwned">Ставит сама основа — вид обязан быть из резерва; иначе — обязан быть не из резерва</param>
        /// <param name="kind">Вид расчёта нового действия</param>
        /// <returns>Метаданные (со ссылкой на новый корень и действием) или null — нарушение контракта (ошибка в лог)</returns>
        internal static CallMetadata ForRoot(IPawnRoster roster, IReadOnlyList<BasePawn> fieldSnapshot,
            in RootInheritance inherit, ILogicCarrier executor, string callKind, IReadOnlyList<BasePawn> actualTargets,
            object executorData, bool baseOwned, CalculationKind kind = CalculationKind.Live)
        {
            if (!CheckKind(callKind, baseOwned ? KindOwner.BaseRoot : KindOwner.Consumer) ||
                !ValidateTargets(actualTargets, fieldSnapshot))
                return null;

            if ((inherit.Source == null) != (inherit.Parts == InheritedParts.None))
            {
                BattleBaseTools.Error("Наследование метаданных без источника или без частей.");
                return null;
            }

            CallMetadata metadata;
            if (BaseState.Frame is { } frame)
            {
                if (inherit.Source != null)
                {
                    BattleBaseTools.Error("Корень из логики с переданными метаданными: причина берётся из кадра логики.");
                    return null;
                }

                if (!PreviewController.CheckRoot(frame.Metadata.Action, kind, baseOwned))
                    return null;

                metadata = BuildFromFrame(frame, true, executor, callKind, actualTargets, executorData);
            }
            else
            {
                var source = inherit.Source;
                var parts = inherit.Parts;
                var joinsChain = (parts & InheritedParts.Chain) != 0;
                if (joinsChain && (source.Action == null || source.Action.IsCompleted))
                {
                    BattleBaseTools.Error("Переданная цепочка принадлежит завершённому действию: корень не ставится.");
                    return null;
                }

                if (joinsChain && source.Action.IsCancelled)
                {
                    BattleBaseTools.Error("Переданная цепочка принадлежит отменённой пробе: корень не ставится.");
                    return null;
                }

                if (!PreviewController.CheckRoot(joinsChain ? source.Action : null, kind, baseOwned))
                    return null;

                metadata = Build(joinsChain ? source.Chain : null, null,
                    (parts & InheritedParts.FactSink) != 0 ? source.FactSink : roster.FactSink,
                    (parts & InheritedParts.Phase) != 0 ? source.Phase : roster.Phase,
                    executor, callKind, actualTargets, executorData, null,
                    joinsChain ? source.Action : new BattleAction(kind));
            }

            return metadata;
        }

        /// <summary>
        /// Текущий кадр логики — только чтение: позволяет любому коду (подписчику фактов, обработчику события периферии)
        /// узнать, что он вызван под логикой и его команды пешки станут поддействием этого действия с его цепочкой
        /// </summary>
        /// <param name="metadata">Метаданные текущего кадра (через них — цепочка, корень и действие); null — кадра нет</param>
        /// <returns>Идёт ли кадр логики</returns>
        public static bool TryGetCurrentFrame(out CallMetadata metadata)
        {
            metadata = BaseState.Frame?.Metadata;
            return metadata != null;
        }

        /// <summary>
        /// Метаданные дочернего кадра: общая часть кадра реакции, его корень и действие, цепочка + подпись реакции.
        /// При отказе ничего не изменено, кроме одного: отказ по пределу цепочки отмечает пробу испорченной.
        /// </summary>
        /// <param name="frame">Кадр реакции, которая ставит запрос</param>
        /// <param name="framePawns">Цели дочернего кадра — по ним проверяются фактические цели</param>
        /// <param name="baseOwned">Ставит сама основа — вид обязан быть видом кадра её резерва; иначе — не из резерва</param>
        /// <returns>Метаданные или null — нарушение контракта (ошибка в лог)</returns>
        internal static CallMetadata ForChildFrame(in CurrentFrame frame, IReadOnlyList<BasePawn> framePawns,
            ILogicCarrier executor, string callKind, IReadOnlyList<BasePawn> actualTargets, object executorData,
            bool baseOwned) =>
            CheckKind(callKind, baseOwned ? KindOwner.BaseFrame : KindOwner.Consumer) &&
            ValidateTargets(actualTargets, framePawns)
                ? BuildFromFrame(frame, false, executor, callKind, actualTargets, executorData)
                : null;

        /// <summary>
        /// Метаданные из кадра логики: общая часть кадра (с его действием), цепочка + подпись реакции (если кадр —
        /// реакция); корень — новый для корня, корень кадра — для дочернего кадра
        /// </summary>
        private static CallMetadata BuildFromFrame(in CurrentFrame frame, bool isRoot, ILogicCarrier executor,
            string callKind, IReadOnlyList<BasePawn> actualTargets, object executorData) =>
            Build(frame.Metadata.Chain, frame.ReactionSignature, frame.Metadata.FactSink,
                frame.Metadata.Phase, executor, callKind, actualTargets, executorData,
                isRoot ? null : frame.Metadata.Root, frame.Metadata.Action);

        /// <summary>Кто ставит запрос — от этого зависят допустимые виды</summary>
        private enum KindOwner
        {
            /// <summary>Потребитель — только виды не из резерва</summary>
            Consumer,

            /// <summary>Команда основы корнем — только виды корня резерва</summary>
            BaseRoot,

            /// <summary>Реакция эффектов основы дочерним кадром — только виды кадра резерва</summary>
            BaseFrame
        }

        /// <summary>
        /// Одна проверка вида для всех входов: вид обязателен; потребители ставят только виды не из резерва, основа
        /// корнем — только виды корня, дочерним кадром — только виды кадра. Нарушение — ошибка в лог.
        /// </summary>
        private static bool CheckKind(string callKind, KindOwner owner)
        {
            if (string.IsNullOrEmpty(callKind))
            {
                BattleBaseTools.Error("Запрос без вида обращения.");
                return false;
            }

            var allowed = owner switch
            {
                KindOwner.BaseRoot => CallKinds.IsBaseRootKind(callKind),
                KindOwner.BaseFrame => CallKinds.IsBaseFrameKind(callKind),
                _ => !CallKinds.IsReserved(callKind)
            };
            if (allowed)
                return true;

            BattleBaseTools.Error(owner == KindOwner.Consumer
                ? $"Вид «{callKind}» — резерв основы: ставится только её командами."
                : $"Основа ставит {(owner == KindOwner.BaseRoot ? "корнем" : "дочерним кадром")} не тот вид «{callKind}».");
            return false;
        }

        /// <summary>Подпись есть в цепочке метаданных</summary>
        /// <param name="metadata">Метаданные</param>
        /// <param name="signature">Подпись</param>
        public static bool HasInChain(this CallMetadata metadata, Signature signature)
        {
            if (metadata.Chain == null)
                return false;
            foreach (var link in metadata.Chain)
                if (link.Equals(signature))
                    return true;
            return false;
        }

        /// <summary>
        /// Проверка фактических целей: не пусты, без пустых и повторов (по ссылке), каждая — из допустимого набора.
        /// Нарушение — ошибка в лог.
        /// </summary>
        private static bool ValidateTargets(IReadOnlyList<BasePawn> targets, IReadOnlyList<BasePawn> allowed)
        {
            if (targets == null || targets.Count == 0)
            {
                BattleBaseTools.Error("Список фактических целей пуст.");
                return false;
            }

            var allowedSet = new HashSet<BasePawn>(ReferenceEqualityComparer.Instance);
            foreach (var pawn in allowed)
                allowedSet.Add(pawn);
            var seen = new HashSet<BasePawn>(ReferenceEqualityComparer.Instance);
            foreach (var pawn in targets)
            {
                if (pawn == null || !seen.Add(pawn) || !allowedSet.Contains(pawn))
                {
                    BattleBaseTools.Error("Фактические цели содержат пустую, повтор или пешку не из доступных.");
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Сборка метаданных — единственное место, где задаются ссылка на корень, действие и первый корень нового
        /// действия: цепочка — копия исходной, подпись реакции и у нового корня — подпись его исполнителя; общая часть —
        /// переданная, фактические цели — копия; корень — корень кадра-родителя или новый. Первой в журнал кадра пишется
        /// запись вида расчёта, за ней — данные постановщика.
        /// </summary>
        /// <param name="reaction">Подпись реакции, которая ставит запрос; null — ставит не реакция</param>
        /// <param name="parentRoot">Корень кадра-родителя (дочерний кадр); null — ставится новый корень</param>
        /// <param name="action">Действие корня или кадра; у нового действия первый корень — этот</param>
        private static CallMetadata Build(IReadOnlyList<Signature> chain, Signature? reaction, IFactSink factSink,
            object phase, ILogicCarrier executor, string callKind, IReadOnlyList<BasePawn> actualTargets,
            object executorData, RootView parentRoot, BattleAction action)
        {
            // Без исполнителя автор — носитель основы: цепочка растёт на каждом корне, и цикл «факт → подписчик →
            // корень без исполнителя» упирается в предел цепочки
            var executorSignature = executor == null ? BaseSignatures.Of(callKind) : new Signature(executor, callKind);
            var links = new List<Signature>();
            if (chain != null)
                links.AddRange(chain);
            if (reaction.HasValue)
                links.Add(reaction.Value);
            if (parentRoot == null)
                links.Add(executorSignature);

            var maxChainLength = BattleBaseSettingsController.Get().MaxChainLength;
            if (links.Count > maxChainLength)
            {
                BattleBaseTools.Error($"Цепочка подписей {links.Count} длиннее предела {maxChainLength}: запрос не ставится.");
                PreviewController.MarkIncomplete(action);
                return null;
            }

            var targets = new BasePawn[actualTargets.Count];
            for (var i = 0; i < targets.Length; i++)
                targets[i] = actualTargets[i];

            var metadata = new CallMetadata
            {
                Chain = Array.AsReadOnly(links.ToArray()),
                FactSink = factSink,
                Phase = phase,
                Executor = executor,
                CallKind = callKind,
                ExecutorSignature = executorSignature,
                ActualTargets = Array.AsReadOnly(targets)
            };
            metadata.Root = parentRoot ?? new RootView(metadata, action);
            action.FirstRoot ??= metadata.Root;
            JournalController.AddBaseRecord(metadata, JournalTags.CalculationKind,
                action.Kind == CalculationKind.Preview ? PreviewKind : LiveKind);
            if (executorData != null)
                JournalController.AddBaseRecord(metadata, JournalTags.PlacementData, executorData);
            return metadata;
        }
    }
}
