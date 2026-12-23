using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.ImpactRules.Execution
{
    /// <summary>
    /// Подписи основы. Автор — носитель основы: в логе правки основы отличимы от правок логик исполнителя. Составляет их
    /// только <see cref="Of"/>; подписи записей капсулы (+1 к счётчикам действия), реакций эффектов наложения и снятия и
    /// реакции валидатора хранятся готовыми.
    /// </summary>
    internal static class BaseSignatures
    {
        /// <summary>Записи капсулы в корне наложения</summary>
        internal static readonly object Apply = Of(CallKinds.Apply);

        /// <summary>Записи капсулы в корне снятия</summary>
        internal static readonly object Remove = Of(CallKinds.Remove);

        /// <summary>Реакция эффектов наложения — автор кадров «эффекты наложения»</summary>
        internal static readonly Signature ApplyEffectsReaction = Of(CallKinds.ApplyEffects);

        /// <summary>Реакция эффектов снятия — автор кадров «эффекты снятия»</summary>
        internal static readonly Signature RemoveEffectsReaction = Of(CallKinds.RemoveEffects);

        /// <summary>Реакция валидатора</summary>
        internal static readonly Signature ValidatorReaction = Of(CallKinds.Reaction);

        /// <summary>Упакованная подпись реакции валидатора</summary>
        internal static readonly object ValidatorReactionBoxed = ValidatorReaction;

        /// <summary>Подпись основы для вида кадра</summary>
        /// <param name="callKind">Вид кадра, из которого основа пишет</param>
        internal static Signature Of(string callKind) => new(BaseCarrier.Instance, callKind);
    }
}
