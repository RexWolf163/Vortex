using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика цены способности: называет часть цены одного ресурса и списывает его итог. Итог с учётом влияний черт
    /// считает не она. На один ресурс в способности — не больше одной логики цены.
    /// </summary>
    /// <remarks>
    /// Если число действий за ход ограничено только ресурсами, бесплатная способность ведёт к вечному ходу. Поэтому
    /// цена маной и здоровьем меньше 1 — нарушение состава. Итог, который скидка, влияния черт или округление свели к 0,
    /// и способность вовсе без цены не запрещены: при таких правилах их ограничивают зарядом. Наследники — только в этом
    /// пакете. Требования к наследнику — как у <see cref="SlotLogic"/>.
    /// </remarks>
    [Serializable]
    public abstract partial class AbilityPrice : SlotLogic, IValueRequirement
    {
        /// <summary>Только для цен пакета</summary>
        private protected AbilityPrice()
        {
        }

        /// <summary>Значения наследника</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems) => CheckValues(problems);

        /// <summary>Назвать негодные значения настройки наследника; годны все — ничего не дописать</summary>
        /// <param name="problems">Расхождения — дописывать в конец</param>
        private protected abstract void CheckValues(List<ValueProblem> problems);

        /// <summary>Цена не меньше 1; иначе — дописать расхождение и объяснить, чем плоха бесплатная способность</summary>
        /// <param name="problems">Расхождения — дописываются в конец</param>
        /// <param name="field">Имя сериализуемого поля</param>
        /// <param name="title">Название величины с большой буквы</param>
        /// <param name="value">Значение</param>
        /// <param name="max">Наибольшее допустимое</param>
        private protected static void CheckAmount(List<ValueProblem> problems, string field, string title, int value,
            int max = int.MaxValue)
        {
            if (value < 1)
                problems.Add(new ValueProblem(field, $"{title}: {value}, а нужно не меньше 1. Если число действий за " +
                                                     "ход ограничено только ресурсами, бесплатная способность ведёт к " +
                                                     "вечному ходу."));
            else
                LogicRequirementController.CheckRange(problems, field, title, value, 1, max);
        }

        /// <summary>Ключ ресурса, которым платят</summary>
        public abstract string Resource { get; }

        /// <summary>Часть цены до влияний; ничего не меняет</summary>
        /// <param name="ability">Способность</param>
        /// <param name="owner">Пешка-владелец способности</param>
        internal abstract PricePart GetPart(TraitInstance ability, ExamplePawn owner);

        /// <summary>Списать итог своего ресурса</summary>
        /// <param name="line">Строка ответа волны с ключом <see cref="Resource"/></param>
        /// <param name="ability">Способность</param>
        /// <param name="context">Вход капсулы кадра «оплата»; цель — владелец способности</param>
        internal abstract void Pay(PriceLine line, TraitInstance ability, in CapsuleContext context);
    }
}
