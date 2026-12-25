using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Controllers;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Удар способности: кого он задевает, шансы и урон со вкладами, сам удар, его числа для запроса предрасчёта и для
    /// показа. Шансы удар и запрос считают одинаково; урон по цели считает только удар.
    /// </summary>
    internal static class HitController
    {
        /// <summary>Кого задевает логика со своим видом цели: живые сейчас цели вида. Новый список при каждом вызове</summary>
        /// <param name="user">Логика удара или «после удара»</param>
        /// <param name="targets">Цели по видам</param>
        internal static List<ExamplePawn> GetStruck(ITargetKindUser user, TargetsByKind targets) =>
            TargetsController.GetLiving(targets, user);

        /// <summary>Логика задевает пешку: пешка — живая сейчас цель её вида</summary>
        /// <param name="user">Логика удара или «после удара»</param>
        /// <param name="targets">Цели по видам</param>
        /// <param name="pawn">Пешка</param>
        internal static bool IsStruck(ITargetKindUser user, TargetsByKind targets, ExamplePawn pawn) =>
            TargetsController.Contains(GetStruck(user, targets), pawn);

        /// <summary>Снятое ударом здоровье: меньшее из здоровья до удара и урона; изменение вверх — 0</summary>
        /// <param name="healthBefore">Здоровье до удара, ×100</param>
        /// <param name="change">Изменение здоровья в кадре удара, ×100</param>
        internal static long GetDealt(long healthBefore, long change) =>
            Math.Min(Math.Max(0, healthBefore), Math.Max(0, -change));

        /// <summary>
        /// Доля случайного вида, по которому удар задел пешку; null — итог по ней учитывается целиком. Жива ли пешка, не
        /// важно: она могла пасть от этого удара
        /// </summary>
        /// <remarks>
        /// Ищет только среди видов ударов: вид другой логики может содержать ту же пешку, а удары одну пешку не делят
        /// </remarks>
        /// <param name="composition">Состав способности</param>
        /// <param name="step">Данные шага</param>
        /// <param name="target">Цель удара</param>
        /// <exception cref="InvalidOperationException">Ни один удар способности эту пешку не задевает</exception>
        internal static RandomShare FindRandomShare(AbilityComposition composition, StepData step, ExamplePawn target)
        {
            foreach (var hit in composition.Hits)
            {
                if (!TargetsController.IsTarget(step.Targets, hit.Hit, target))
                    continue;
                var kind = hit.Hit.TargetKind.GetType();
                foreach (var share in step.RandomShares)
                    if (share.Kind == kind)
                        return share;
                return null;
            }

            throw new InvalidOperationException($"Цель удара {target} не принадлежит ни одному удару способности.");
        }

        /// <summary>
        /// Ударить: вклады → проверка уклонения → метка исхода и +1 к счётчику «удары» цели за действие → проверка крита →
        /// урон в накопитель здоровья. Увернулась — удар не засчитан, крит не проверяется, урона нет. Настройка удара
        /// сверяется, а вклады складываются до первой проверки: их ошибка от исхода не зависит
        /// </summary>
        /// <param name="logic">Логика удара</param>
        /// <param name="ability">Способность</param>
        /// <param name="target">Живая цель</param>
        /// <param name="context">Вход капсулы кадра удара</param>
        /// <exception cref="ArgumentException">Параметры урона недопустимы</exception>
        /// <exception cref="InvalidOperationException">
        /// Способность собрана неверно, удара нет в её составе, параметров урона нет, типа урона нет в настройках, или
        /// доля урона меньше 0
        /// </exception>
        internal static void Strike(AbilityHit logic, TraitInstance ability, ExamplePawn target,
            in CapsuleContext context)
        {
            var attacker = AbilitySlotsController.GetOwner(ability);
            var hit = GetHit(AbilitySlotsController.GetComposition(ability), logic);
            var measure = GetMeasure(logic, ability);
            if (AbilityHit.GetShareProblem(logic.SharePercent) is { } problem)
                throw new InvalidOperationException($"Удар {logic.GetType().Name}. {problem}");
            var power = HitContributionController.Collect(hit, ExampleJournalTags.HitPower, measure.DamageType, attacker,
                target, context.Metadata);
            var critChance = CollectCritChance(hit, measure.DamageType, attacker, target, context.Metadata);

            if (CombatMathBus.RollChance(context.Metadata, target, ImpactNumberKeys.DodgeChance,
                    GetDodgeChance(logic, target)))
            {
                AbilityJournal.Write(context.Metadata, ExampleJournalTags.HitEvaded, target);
                return;
            }

            AbilityJournal.Write(context.Metadata, ExampleJournalTags.HitLanded, target);
            target.GetCounter(BaseCounterKeys.Hits).AddAccumulator(1, context.Signature);
            var isCritical = CombatMathBus.RollChance(context.Metadata, target, ImpactNumberKeys.CritChance, critChance);
            if (isCritical)
                AbilityJournal.Write(context.Metadata, ExampleJournalTags.HitCrit, target);

            var damage = CombatMathBus.GetDamage(attacker: attacker, target: target, powerKey: measure.PowerKey,
                multiplierPercent: measure.MultiplierPercent,
                sharePercent: Math.Max(0, checked(logic.SharePercent + power)), isCritical: isCritical,
                type: measure.DamageType);
            var health = target.GetParameter(ExampleParameterKeys.Hp);
            health.WriteValueTarget(health.ValueInFrame() - damage, context);
        }

        /// <summary>
        /// Сверить параметры урона при запуске, до оплаты: запуск мог прийти без свежего запроса предрасчёта, где их уже
        /// сверили
        /// </summary>
        /// <param name="logic">Логика удара</param>
        /// <param name="ability">Способность</param>
        /// <exception cref="ArgumentException">Параметры урона недопустимы</exception>
        /// <exception cref="InvalidOperationException">
        /// Способность собрана неверно, параметров урона нет, или типа урона нет в настройках
        /// </exception>
        internal static void CheckMeasure(AbilityHit logic, TraitInstance ability) => GetMeasure(logic, ability);

        /// <summary>Число ударов и шансы уклонения и крита по каждой цели, которую удар задел бы сейчас</summary>
        /// <param name="logic">Логика удара</param>
        /// <param name="ability">Способность</param>
        /// <param name="allowed">Допустимые цели видов</param>
        /// <param name="metadata">Метаданные кадра запроса</param>
        /// <exception cref="ArgumentException">Параметры урона недопустимы</exception>
        /// <exception cref="InvalidOperationException">
        /// Способность собрана неверно, удара нет в её составе, параметров урона нет, или типа урона нет в настройках
        /// </exception>
        internal static void WriteForecast(AbilityHit logic, TraitInstance ability, TargetsByKind allowed,
            CallMetadata metadata)
        {
            var attacker = AbilitySlotsController.GetOwner(ability);
            var composition = AbilitySlotsController.GetComposition(ability);
            var hit = GetHit(composition, logic);
            var damageType = GetMeasure(logic, ability).DamageType;
            Write(null, ImpactNumberKeys.HitCount, composition.HitCount);

            foreach (var target in GetStruck(logic, allowed))
            {
                Write(target, ImpactNumberKeys.DodgeChance, GetDodgeChance(logic, target));
                Write(target, ImpactNumberKeys.CritChance,
                    CollectCritChance(hit, damageType, attacker, target, metadata));
            }

            void Write(ExamplePawn target, string key, long value) =>
                AbilityJournal.Write(metadata, ExampleJournalTags.AbilityForecast,
                    new ImpactNumber(logic.TargetKind.GetType(), target, key, null, value));
        }

        /// <summary>
        /// Урон каждого удара применения для показа: доля без вкладов, без цели и без крита. Ударов несколько — столько же
        /// одинаковых чисел
        /// </summary>
        /// <param name="logic">Логика удара</param>
        /// <param name="ability">Способность</param>
        /// <param name="values">Числа — дописываются в конец</param>
        /// <exception cref="ArgumentException">Параметры урона недопустимы</exception>
        /// <exception cref="InvalidOperationException">
        /// Способность собрана неверно, параметров урона нет, или типа урона нет в настройках
        /// </exception>
        internal static void CollectValues(AbilityHit logic, TraitInstance ability, List<AbilityValue> values)
        {
            var measure = GetMeasure(logic, ability);
            var damage = CombatMathBus.GetDamage(attacker: AbilitySlotsController.GetOwner(ability),
                powerKey: measure.PowerKey, multiplierPercent: measure.MultiplierPercent,
                sharePercent: logic.SharePercent, isCritical: false, type: measure.DamageType);
            for (var i = 0; i < AbilitySlotsController.GetComposition(ability).HitCount; i++)
                values.Add(new AbilityValue(logic.GetType(), damage));
        }

        /// <summary>Удар со вкладами из состава способности</summary>
        private static HitComposition GetHit(AbilityComposition composition, AbilityHit logic)
        {
            foreach (var hit in composition.Hits)
                if (ReferenceEquals(hit.Hit, logic))
                    return hit;
            throw new InvalidOperationException($"Удара {logic.GetType().Name} нет в составе способности.");
        }

        /// <summary>
        /// Параметры урона удара; незаполненные или с типом урона, которого нет в настройках, — исключение. От цели не
        /// зависят
        /// </summary>
        private static HitMeasure GetMeasure(AbilityHit logic, TraitInstance ability)
        {
            var measure = logic.GetMeasure(AbilitySlotsController.GetOwner(ability));
            if (measure.DamageType == null)
                throw new InvalidOperationException(
                    $"{ability}, удар {logic.GetType().Name}: параметры урона не заполнены.");
            if (!CombatMathBus.HasDamageType(measure.DamageType))
                throw new InvalidOperationException(
                    $"{ability}, удар {logic.GetType().Name}: типа урона нет в списке настроек «Математика боя» — " +
                    "выберите тип заново.");
            return measure;
        }

        /// <summary>Шанс цели увернуться, целые проценты; от удара нельзя увернуться — 0</summary>
        private static int GetDodgeChance(AbilityHit logic, ExamplePawn target) =>
            logic.CanEvade ? CombatMathBus.GetDodgeChance(target, logic.DodgeAdjustment) : 0;

        /// <summary>Шанс крита со вкладами, целые проценты; вклады оставляют след в журнале кадра</summary>
        private static int CollectCritChance(HitComposition hit, DamageType damageType, ExamplePawn attacker,
            ExamplePawn target, CallMetadata metadata) =>
            CombatMathBus.GetCritChance(attacker, HitContributionController.Collect(hit,
                ExampleJournalTags.HitCritShift, damageType, attacker, target, metadata));
    }
}
