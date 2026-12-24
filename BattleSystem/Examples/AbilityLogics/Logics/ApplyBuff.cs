using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.LogicBase.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Наложение баффа на цели своего вида: без шанса, с одним броском за применение или с броском после каждого
    /// попадания. На мёртвую цель бафф не ложится.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Живость проверяется в момент решения. Цель, которую позже в той же волне убьёт чужая черта, бафф
    /// получит.</item>
    /// <item>В режиме «за удар» логика стоит в слотах ниже добивания того же вида цели: иначе бафф лёг бы на цель,
    /// которую тут же добьют. Обратный порядок состав способности не пропустит.</item>
    /// <item>Запрос предрасчёта называет шанс только живым сейчас. Бафф на пешку, которую воскресит эта же способность,
    /// покажет лишь проба.</item>
    /// <item>Бафф ложится отдельным корнем того же действия — раньше следующего удара. Сила и пешка-источник едут в нём
    /// как <see cref="BuffData"/>.</item>
    /// <item>В пробе бафф не накладывается и при 100 %: пишется событие с шансом.</item>
    /// <item>Имена полей заморожены: на них держатся данные пресетов.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class ApplyBuff : SlotLogic, ITargetKindUser, IAnsweredKindsRequirement, IValueRequirement
    {
        [SerializeReference, InlineProperty, Tooltip("На кого ложится бафф.")]
        private TargetKind targetKind;

        [SerializeField, DbRecord(typeof(BuffDefinition), RecordTypes.Singleton), Tooltip("Какой бафф.")]
        private string buffId;

        [SerializeField, Tooltip("Сила баффа: целые проценты или единицы, не ×100; смысл и знак задаёт сам бафф. " +
                                 "От 1; 0 — только если бафф силу не использует.")]
        private int strength;

        [SerializeField, Tooltip("Когда ложится: всегда в завершении, один бросок за применение, если был хоть один " +
                                 "удачный удар, или бросок после каждого удачного удара.")]
        private BuffApplyMode mode;

        [SerializeField,
         Range(LogicRequirementController.MinChancePercent, LogicRequirementController.MaxChancePercent),
         Tooltip("Шанс наложить, целые проценты. В режиме без шанса не действует.")]
        private int chancePercent = 100;

        /// <summary>Предрасчёт и шаг наложения: «после удара» у шанса за удар, иначе завершение</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new[]
        {
            ExampleCallKinds.AbilityForecast,
            mode == BuffApplyMode.ChancePerHit ? ExampleCallKinds.AfterHit : ExampleCallKinds.AbilityFinish
        };

        /// <summary>
        /// Бафф есть в Database, сила от 1, если она ему нужна; режим существует; шанс от 1 до 100, если он действует
        /// </summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems)
        {
            var buff = FindBuff(buffId);
            if (buff == null)
                problems.Add(new ValueProblem(nameof(buffId), string.IsNullOrEmpty(buffId)
                    ? "Бафф не задан."
                    : $"Баффа «{buffId}» в Database нет: запись удалена, это не бафф или она не одиночная."));
            else if (strength < 1 && NeedsStrength(buff))
                problems.Add(new ValueProblem(nameof(strength),
                    $"Сила — {strength}, а баффу «{buff.Name}» она нужна: целое от 1. Направление задаёт сам бафф."));
            if (!Enum.IsDefined(typeof(BuffApplyMode), mode))
                problems.Add(new ValueProblem(nameof(mode), $"Режима наложения {(int)mode} не существует."));
            if (mode != BuffApplyMode.Always)
                LogicRequirementController.CheckChance(problems, nameof(chancePercent), "Шанс наложить, %",
                    chancePercent);
        }

        /// <summary>Вид цели баффа</summary>
        public TargetKind TargetKind => targetKind;

        /// <summary>Когда накладывает</summary>
        internal BuffApplyMode Mode => mode;

        /// <summary>Источник — пешка образца</summary>
        public override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание наложения с текущими режимом, шансом и силой</summary>
        public override string Description => mode switch
        {
            BuffApplyMode.Always => $"Завершение: бафф силой {strength} — на каждую живую цель.",
            BuffApplyMode.ChancePerUse =>
                $"Завершение: бафф силой {strength} с шансом {chancePercent} % — если по цели попал хоть один удар.",
            BuffApplyMode.ChancePerHit =>
                $"После каждого попадания: бафф силой {strength} с шансом {chancePercent} %.",
            _ => $"Режим {(int)mode} не существует."
        };

        private int Chance => mode == BuffApplyMode.Always ? 100 : chancePercent;

        /// <summary>
        /// Запрос предрасчёта — назвать шанс по каждой живой допустимой цели; «после удара» — наложить на цель кадра;
        /// завершение — на цели своего вида
        /// </summary>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="InvalidOperationException">
        /// Нет данных шага, бафф не найден, или основа отклонила запись либо наложение
        /// </exception>
        /// <exception cref="NotSupportedException">Вид обращения наложению не подходит</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            switch (context.Metadata.CallKind)
            {
                case ExampleCallKinds.AbilityForecast:
                    var data = AbilityJournal.GetPlacementData<ForecastData>(context.Metadata);
                    if (data.IsLaunch)
                        break;
                    foreach (var allowed in TargetsController.GetLiving(data.Targets, this))
                        AbilityJournal.Write(context.Metadata, ExampleJournalTags.AbilityForecast, new ImpactNumber(
                            targetKind.GetType(), allowed, ImpactNumberKeys.BuffChance, buffId, Chance));
                    break;
                case ExampleCallKinds.AfterHit:
                    var hit = AbilityJournal.GetPlacementData<StepData>(context.Root.Metadata);
                    var target = (ExamplePawn)context.Target;
                    if (HitController.IsStruck(this, hit.Targets, target))
                        Apply(target, context.Metadata);
                    break;
                case ExampleCallKinds.AbilityFinish:
                    var step = AbilityJournal.GetPlacementData<StepData>(context.Metadata);
                    foreach (var pawn in TargetsController.GetLiving(step.Targets, this))
                        if (mode == BuffApplyMode.Always || WasStruck(step, pawn))
                            Apply(pawn, context.Metadata);
                    break;
                default:
                    throw new NotSupportedException(
                        $"{nameof(ApplyBuff)} не отвечает на вид обращения «{context.Metadata.CallKind}».");
            }
        }

        /// <summary>Запись баффа; null — её нет</summary>
        /// <remarks>
        /// Ищет в базе, загруженной в память. Вне игры она может отстать от ассетов: самопроверка её не перечитывает, а
        /// проверка данных «Battle» перечитывает перед обходом — ответ о только что созданном или
        /// удалённом баффе зависит от того, шла ли она раньше
        /// </remarks>
        private static BuffDefinition FindBuff(string id)
        {
            foreach (var buff in Database.GetRecords<BuffDefinition>())
                if (buff.GuidPreset == id)
                    return buff;
            return null;
        }

        /// <summary>В поведении баффа есть логика, которой нужна сила из способности</summary>
        private static bool NeedsStrength(BuffDefinition buff)
        {
            foreach (var logic in buff.Behaviour.Slots)
                if (logic is IBuffStrengthUser)
                    return true;
            return false;
        }

        /// <summary>По пешке попал хоть один удар применения</summary>
        private static bool WasStruck(StepData step, ExamplePawn pawn)
        {
            foreach (var row in step.Summary)
                if (row.IsLanded && ReferenceEquals(row.Target, pawn))
                    return true;
            return false;
        }

        /// <summary>Проверить шанс и наложить; в пробе — только событие</summary>
        private void Apply(ExamplePawn target, CallMetadata metadata)
        {
            if (ImpactWaveBus.IsPreview)
            {
                CombatMathBus.WriteChanceEvent(metadata, target, ImpactNumberKeys.BuffChance, Chance, buffId);
                return;
            }

            if (!CombatMathBus.RollChance(metadata, target, ImpactNumberKeys.BuffChance, Chance))
                return;
            var hero = AbilitySlotsController.GetOwner(AbilitySlotsController.GetExecutor(metadata));
            if (target.AttachTrait(Database.GetRecord<BuffDefinition>(buffId), new BuffData(strength, hero)) == null)
                throw new InvalidOperationException(
                    $"Бафф «{buffId}» на пешку {target}: наложение отклонено — причина в логе.");
        }
    }
}
