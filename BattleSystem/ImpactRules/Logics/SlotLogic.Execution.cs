using System;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.ImpactRules.Logics
{
    public abstract partial class SlotLogic
    {
        /// <summary>Логика понимает источник и цель вызова — по их типам</summary>
        /// <param name="source">Пешка-источник кадра</param>
        /// <param name="target">Цель</param>
        internal bool Understands(BasePawn source, BasePawn target) =>
            UnderstandsSource(source.GetType()) && UnderstandsTarget(target.GetType());

        /// <summary>Логика понимает источник такого типа</summary>
        /// <param name="pawnType">Тип пешки-источника</param>
        internal bool UnderstandsSource(Type pawnType) => Understands(SourceType, pawnType);

        /// <summary>Логика понимает цель такого типа</summary>
        /// <param name="pawnType">Тип пешки-цели</param>
        internal bool UnderstandsTarget(Type pawnType) => Understands(TargetType, pawnType);

        /// <summary>Тип пешки приводится к понимаемому; понимаемый не объявлен — подходит любая пешка</summary>
        private static bool Understands(Type understood, Type pawnType) =>
            understood == null || understood.IsAssignableFrom(pawnType);

        /// <summary>
        /// Шаг в фазе капсул на одну цель. По умолчанию — отказ: логика, объявившая виды обращения, обязана
        /// переопределить. Наследник в другой сборке пишет <c>protected override</c>.
        /// </summary>
        /// <param name="context">Вход вызова</param>
        /// <exception cref="NotSupportedException">Логика не отвечает в фазе капсул</exception>
        protected internal virtual void ExecuteCapsule(in CapsuleContext context) =>
            throw new NotSupportedException($"Логика {GetType().Name} не отвечает в фазе капсул.");

        /// <summary>
        /// Шаг в фазе реакций на кадр. По умолчанию — отказ: логика, которая стоит в списке реакций, обязана
        /// переопределить. Наследник в другой сборке пишет <c>protected override</c>.
        /// </summary>
        /// <param name="context">Вход вызова</param>
        /// <exception cref="NotSupportedException">Логика не отвечает в фазе реакций</exception>
        protected internal virtual void ExecuteReaction(in ReactionContext context) =>
            throw new NotSupportedException($"Логика {GetType().Name} не отвечает в фазе реакций.");
    }
}
