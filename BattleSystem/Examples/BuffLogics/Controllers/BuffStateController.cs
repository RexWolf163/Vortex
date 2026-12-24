using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.BuffLogics.Controllers
{
    /// <summary>
    /// Состояние баффа — остаток, сила и номер типа урона: запись, уменьшение и гашение. Какое число записать и когда
    /// гасить, решает вызывающий.
    /// </summary>
    /// <remarks>
    /// Поля хранят ×100. Остаток и номер типа передают сюда целыми, силу — уже ×100. Пишут только из капсулы. Отказ
    /// основы — исключение с именем баффа.
    /// </remarks>
    internal static class BuffStateController
    {
        /// <summary>Логики черты на время одного вопроса; между вопросами пуст</summary>
        private static readonly List<SlotLogic> LogicBuffer = new();

        /// <summary>
        /// Черта — бафф, который ещё не погашен. Баффом считается черта, чья логика отвечает на кадр «остаток баффа».
        /// Вопрос о любой черте пешки; о своём баффе — <see cref="IsExtinguished"/>
        /// </summary>
        /// <remarks>Призраков и отключённых не отсеивает — это дело вызывающего</remarks>
        /// <param name="trait">Черта</param>
        /// <exception cref="InvalidOperationException">На кадр «остаток баффа» отвечает больше одной логики</exception>
        internal static bool IsUnextinguishedBuff(TraitInstance trait) =>
            FindRemainingLogic(trait) != null && !IsExtinguished(trait);

        /// <summary>
        /// Логика черты, которая отвечает на кадр «остаток баффа»; null — такой нет, черта не бафф. Срок ли это, проверяет
        /// вызывающий
        /// </summary>
        /// <param name="trait">Черта, в том числе не бафф</param>
        /// <exception cref="InvalidOperationException">На этот кадр отвечает больше одной логики</exception>
        internal static SlotLogic FindRemainingLogic(TraitInstance trait)
        {
            try
            {
                ((ILogicCarrier)trait).CollectLogics(ExampleCallKinds.BuffRemaining, LogicBuffer);
                if (LogicBuffer.Count > 1)
                    throw new InvalidOperationException(
                        $"{trait}: на кадр «остаток баффа» отвечает логик: {LogicBuffer.Count}, а должна одна — срок.");
                return LogicBuffer.Count == 0 ? null : LogicBuffer[0];
            }
            finally
            {
                LogicBuffer.Clear();
            }
        }

        /// <summary>Бафф погашен: остатка нет</summary>
        /// <param name="buff">Бафф</param>
        /// <exception cref="KeyNotFoundException">Поле остатка не объявлено в пресете</exception>
        internal static bool IsExtinguished(TraitInstance buff) => buff.GetValue(BuffFieldKeys.Remaining) <= 0;

        /// <summary>Номер типа урона, от 1</summary>
        /// <param name="buff">Бафф с полем типа урона</param>
        /// <exception cref="KeyNotFoundException">Поле типа урона не объявлено в пресете</exception>
        internal static int GetDamageTypeNumber(TraitInstance buff) =>
            (int)(buff.GetValue(BuffFieldKeys.DamageType) / FixedPoint.Scale);

        /// <summary>Записать остаток</summary>
        /// <param name="buff">Бафф</param>
        /// <param name="count">Концов хода или полученных ударов, целое от 1</param>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="ArgumentOutOfRangeException">Меньше 1</exception>
        /// <exception cref="InvalidOperationException">Основа отклонила запись</exception>
        internal static void SetRemaining(TraitInstance buff, int count, in CapsuleContext context)
        {
            RequirePositive(buff, count, nameof(count), "остаток");
            SetValue(buff, BuffFieldKeys.Remaining, count * FixedPoint.Scale, in context);
        }

        /// <summary>Записать силу</summary>
        /// <param name="buff">Бафф</param>
        /// <param name="scaledValue">Сила ×100, не меньше 0</param>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="ArgumentOutOfRangeException">Меньше 0</exception>
        /// <exception cref="InvalidOperationException">Основа отклонила запись</exception>
        internal static void SetStrength(TraitInstance buff, long scaledValue, in CapsuleContext context)
        {
            if (scaledValue < 0)
                throw new ArgumentOutOfRangeException(nameof(scaledValue), scaledValue, $"{buff}: сила меньше 0.");
            SetValue(buff, BuffFieldKeys.Strength, scaledValue, in context);
        }

        /// <summary>Записать номер типа урона</summary>
        /// <param name="buff">Бафф</param>
        /// <param name="number">Номер типа в списке Combat math, от 1</param>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="ArgumentOutOfRangeException">Меньше 1</exception>
        /// <exception cref="InvalidOperationException">Основа отклонила запись</exception>
        internal static void SetDamageTypeNumber(TraitInstance buff, int number, in CapsuleContext context)
        {
            RequirePositive(buff, number, nameof(number), "номер типа урона");
            SetValue(buff, BuffFieldKeys.DamageType, number * FixedPoint.Scale, in context);
        }

        /// <summary>
        /// Уменьшить остаток на 1; последнюю единицу снимает гашение с причиной «истёк». Погашенный — ничего
        /// </summary>
        /// <param name="buff">Бафф</param>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="InvalidOperationException">Основа отклонила запись или снятие</exception>
        internal static void Decrease(TraitInstance buff, in CapsuleContext context)
        {
            if (buff.GetValue(BuffFieldKeys.Remaining) <= FixedPoint.Scale)
                Extinguish(buff, ExampleRemovalReasons.Expired, in context);
            else
                AddValue(buff, BuffFieldKeys.Remaining, -FixedPoint.Scale, in context);
        }

        /// <summary>
        /// Погасить бафф: обнулить остаток и поставить снятие с причиной. В пробе — только обнулить: наложение и снятие
        /// основа при ней отклоняет. Погашенный — ничего, поэтому причину называет первый
        /// </summary>
        /// <param name="buff">Действующий бафф; у новичка до конца его наложения снятие отклоняется</param>
        /// <param name="reason">Ключ причины снятия</param>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="ArgumentException">Причина пуста</exception>
        /// <exception cref="InvalidOperationException">Основа отклонила запись или снятие</exception>
        internal static void Extinguish(TraitInstance buff, string reason, in CapsuleContext context)
        {
            if (string.IsNullOrEmpty(reason))
                throw new ArgumentException($"{buff}: гашение без причины снятия.", nameof(reason));
            if (IsExtinguished(buff))
                return;

            SetValue(buff, BuffFieldKeys.Remaining, 0, in context);
            if (!ImpactWaveBus.IsPreview && buff.DetachTrait(reason) == null)
                throw new InvalidOperationException($"{buff}: основа отклонила снятие с причиной «{reason}».");
        }

        private static void SetValue(TraitInstance buff, string key, long value, in CapsuleContext context) =>
            AddValue(buff, key, value - buff.GetValue(key), in context);

        private static void AddValue(TraitInstance buff, string key, long delta, in CapsuleContext context)
        {
            if (!buff.AddToField(key, delta, in context))
                throw new InvalidOperationException($"{buff}: основа отклонила запись поля «{key}».");
        }

        private static void RequirePositive(TraitInstance buff, int value, string parameter, string title)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(parameter, value, $"{buff}: {title} меньше 1.");
        }
    }
}
