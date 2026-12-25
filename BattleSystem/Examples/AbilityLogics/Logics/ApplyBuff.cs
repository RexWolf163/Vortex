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
    /// Наложение баффа на цели своего вида: в завершении — на каждую или только на задетую ударом — либо после каждого
    /// попадания. На мёртвую цель бафф не ложится. Шанс задаёт <see cref="Chance"/>, а возможность цели увернуться —
    /// <see cref="BuffDodge"/> в слотах прямо над ней; условий нет — ложится всегда.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Проверки идут на каждое наложение: в завершении — раз на цель, «после удара» — на каждый попавший удар.
    /// Сначала уклонение цели, затем шанс; порядок самих условий не важен.</item>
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
    public sealed partial class ApplyBuff : SlotLogic, ITargetKindUser, IAnsweredKindsRequirement, IValueRequirement,
        IConditionUser, IAbilityValueSource
    {
        [SerializeReference, InlineProperty, Tooltip("На кого ложится бафф.")]
        private TargetKind targetKind;

        [SerializeField, DbRecord(typeof(BuffDefinition), RecordTypes.Singleton), Tooltip("Какой бафф.")]
        private string buffId;

        [SerializeField, Tooltip("Сила баффа: целые проценты или единицы, не ×100; смысл и знак задаёт сам бафф. " +
                                 "От 1; 0 — только если бафф силу не использует.")]
        private int strength;

        [SerializeField, Tooltip("Когда ложится: в завершении на каждую цель, в завершении один раз на цель, по которой " +
                                 "был хоть один удачный удар, или после каждого удачного удара.")]
        private BuffApplyMode mode;

        /// <summary>Какой бафф ложится — guid его записи</summary>
        public string BuffId => buffId;

        /// <summary>Предрасчёт и шаг наложения: «после удара» или завершение</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new[]
        {
            ExampleCallKinds.AbilityForecast,
            mode == BuffApplyMode.EachHit ? ExampleCallKinds.AfterHit : ExampleCallKinds.AbilityFinish
        };

        /// <summary>Шанс и уклонение цели</summary>
        ConditionKinds IConditionUser.AllowedConditions => ConditionKinds.Chance | ConditionKinds.BuffDodge;

        /// <summary>Ни одного</summary>
        ConditionKinds IConditionUser.RequiredConditions => ConditionKinds.None;

        /// <summary>Бафф есть в Database, сила от 1, если она ему нужна; режим существует</summary>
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
        }

        /// <summary>Числа логик баффа — каждое под именем своей логики</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values)
        {
            var hero = AbilitySlotsController.GetOwner(ability);
            var slots = Database.GetRecord<BuffDefinition>(buffId).Behaviour.Slots;
            foreach (var (source, effect) in AbilityValuesController.GetBuffSources(slots))
                values.Add(new AbilityValue(source.GetType(), source.GetValue(hero, strength), effect));
        }

        /// <summary>Вид цели баффа</summary>
        public TargetKind TargetKind => targetKind;

        /// <summary>Когда накладывает</summary>
        internal BuffApplyMode Mode => mode;

        /// <summary>Источник — пешка образца</summary>
        public override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание наложения с текущими режимом и силой</summary>
        public override string Description => mode switch
        {
            BuffApplyMode.Finish => $"Завершение: бафф силой {strength} — на каждую живую цель.",
            BuffApplyMode.FinishIfHit =>
                $"Завершение: бафф силой {strength} — если по цели попал хоть один удар.",
            BuffApplyMode.EachHit => $"После каждого попадания: бафф силой {strength}.",
            _ => $"Режим {(int)mode} не существует."
        };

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
                    var conditions = GetConditions(AbilitySlotsController.GetExecutor(context.Metadata));
                    foreach (var allowed in TargetsController.GetLiving(data.Targets, this))
                        AbilityJournal.Write(context.Metadata, ExampleJournalTags.AbilityForecast, new ImpactNumber(
                            targetKind.GetType(), allowed, ImpactNumberKeys.BuffChance, buffId,
                            GetLandingChance(conditions, allowed)));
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
                        if (mode == BuffApplyMode.Finish || WasStruck(step, pawn))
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

        private LogicConditions GetConditions(TraitInstance ability) =>
            AbilitySlotsController.GetConditions(ability, this);

        /// <summary>Шанс цели увернуться от баффа, целые проценты; не уворачиваются — 0. Бывает ниже 0 и выше 100</summary>
        private static int GetDodgeChance(LogicConditions conditions, ExamplePawn target) =>
            conditions.BuffDodgeAdjustment is { } adjustment ? CombatMathBus.GetDodgeChance(target, adjustment) : 0;

        /// <summary>
        /// Шанс, что бафф ляжет, — для показа: цель не увернулась и шанс сработал. Дробный округляется вверх, чтобы
        /// возможное наложение не выглядело невозможным
        /// </summary>
        private static int GetLandingChance(LogicConditions conditions, ExamplePawn target)
        {
            var hold = 100 - Math.Clamp(GetDodgeChance(conditions, target), 0, 100);
            return (hold * conditions.ChancePercent + 99) / 100;
        }

        /// <summary>Проверить уклонение и шанс и наложить; в пробе — только событие</summary>
        private void Apply(ExamplePawn target, CallMetadata metadata)
        {
            var ability = AbilitySlotsController.GetExecutor(metadata);
            var conditions = GetConditions(ability);
            if (ImpactWaveBus.IsPreview)
            {
                CombatMathBus.WriteChanceEvent(metadata, target, ImpactNumberKeys.BuffChance,
                    GetLandingChance(conditions, target), buffId);
                return;
            }

            if (CombatMathBus.RollChance(metadata, target, ImpactNumberKeys.DodgeChance,
                    GetDodgeChance(conditions, target)) ||
                !CombatMathBus.RollChance(metadata, target, ImpactNumberKeys.BuffChance, conditions.ChancePercent))
                return;
            var hero = AbilitySlotsController.GetOwner(ability);
            if (target.AttachTrait(Database.GetRecord<BuffDefinition>(buffId), new BuffData(strength, hero)) == null)
                throw new InvalidOperationException(
                    $"Бафф «{buffId}» на пешку {target}: наложение отклонено — причина в логе.");
        }
    }
}
