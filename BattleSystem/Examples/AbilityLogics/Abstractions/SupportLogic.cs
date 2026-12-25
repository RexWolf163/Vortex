using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика шага «поддержка»: после всех ударов действует на каждую цель своего вида. Может назвать число для запроса
    /// предрасчёта. Условие на цель и само действие — у наследника.
    /// </summary>
    /// <remarks>
    /// О живости цели судит Pawn — <see cref="Pawn.Controllers.PawnPositionController.IsDead"/>: в пробе по слоту превью, в
    /// бою по настоящему здоровью. Записи своего кадра она видит, поэтому только что воскрешённая — уже живая.
    /// Поэтому воскрешение обычно стоит в слотах ниже лечения и маны; обратный порядок не запрещён — поднятая получит и
    /// их. Снятие или воскрешение одной пешки дважды состав способности не пропустит. Наследники — только в этом пакете.
    /// Имя поля заморожено: на нём держатся данные пресетов.
    /// </remarks>
    [Serializable]
    public abstract partial class SupportLogic : SlotLogic, ITargetKindUser, IAnsweredKindsRequirement,
        IValueRequirement
    {
        [SerializeReference, InlineProperty, Tooltip("На кого действует эта логика.")]
        private TargetKind targetKind;

        /// <summary>Только для логик пакета</summary>
        private protected SupportLogic()
        {
        }

        /// <summary>«Поддержка»; у логики с числом запроса — ещё предрасчёт</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => ForecastKey == null
            ? new[] { ExampleCallKinds.AbilitySupport }
            : new[] { ExampleCallKinds.AbilityForecast, ExampleCallKinds.AbilitySupport };

        /// <summary>Значения наследника</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems) => CheckValues(problems);

        /// <summary>Вид цели</summary>
        public TargetKind TargetKind => targetKind;

        /// <summary>Источник — пешка образца</summary>
        public sealed override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца</summary>
        public sealed override Type TargetType => typeof(ExamplePawn);

        /// <summary>Назвать негодные значения настройки наследника; годны все — ничего не дописать</summary>
        /// <param name="problems">Расхождения — дописывать в конец</param>
        private protected abstract void CheckValues(List<ValueProblem> problems);

        /// <summary>Показатель числа запроса; null — числа нет: действие логики показывает проба</summary>
        private protected virtual string ForecastKey => null;

        /// <summary>Число запроса по допустимой цели, если применить способность сейчас; null — цели логика не касается</summary>
        /// <param name="ability">Способность, в которой стоит логика</param>
        /// <param name="target">Допустимая цель вида</param>
        private protected virtual long? GetForecast(TraitInstance ability, ExamplePawn target) => null;

        /// <summary>Подействовать на цель своего вида; условие на цель проверяет сама логика</summary>
        /// <param name="target">Цель кадра</param>
        /// <param name="context">Вход капсулы кадра «поддержка»</param>
        private protected abstract void Support(ExamplePawn target, in CapsuleContext context);

        /// <summary>
        /// «Поддержка» — подействовать на цель кадра, чужую пропустить. Запрос предрасчёта — назвать числа; при запуске в
        /// кадре предрасчёта не делает ничего
        /// </summary>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="InvalidOperationException">Нет данных шага, или основа отклонила запись либо команду</exception>
        /// <exception cref="NotSupportedException">Вид обращения логике не подходит</exception>
        protected sealed override void ExecuteCapsule(in CapsuleContext context)
        {
            switch (context.Metadata.CallKind)
            {
                case ExampleCallKinds.AbilitySupport:
                    var target = (ExamplePawn)context.Target;
                    var targets = AbilityJournal.GetPlacementData<StepData>(context.Metadata).Targets;
                    if (TargetsController.IsTarget(targets, this, target))
                        Support(target, context);
                    break;
                case ExampleCallKinds.AbilityForecast when ForecastKey != null:
                    var data = AbilityJournal.GetPlacementData<ForecastData>(context.Metadata);
                    if (data.IsLaunch)
                        break;
                    var ability = AbilitySlotsController.GetExecutor(context.Metadata);
                    foreach (var allowed in TargetsController.GetPawns(data.Targets, this))
                        if (GetForecast(ability, allowed) is { } value)
                            AbilityJournal.Write(context.Metadata, ExampleJournalTags.AbilityForecast,
                                new ImpactNumber(targetKind.GetType(), allowed, ForecastKey, null, value));
                    break;
                default:
                    throw new NotSupportedException(
                        $"{GetType().Name} не отвечает на вид обращения «{context.Metadata.CallKind}».");
            }
        }
    }
}
