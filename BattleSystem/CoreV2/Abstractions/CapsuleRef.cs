namespace Vortex.BattleSystem.CoreV2.Abstractions
{
    /// <summary>
    /// Капсула, привязанная к носителю: элемент списка реакторов, опрашиваемых и отложенных вызовов. Входа обращения
    /// здесь нет. <c>default</c> — «капсулы нет»: вызов владельца — запись
    /// корневой операции ядра на стеке вызовов; капсулой корневого кадра и вложенного вызова не принимается. Тождество
    /// носителя двух ссылок — <see cref="IsSameCarrier"/>. Не сохраняется.
    /// </summary>
    public readonly struct CapsuleRef
    {
        /// <summary>
        /// Привязка капсулы
        /// </summary>
        /// <param name="capsule">Капсула описания</param>
        /// <param name="bearer">Носитель — модель, на которой искать носителя логики; при <see cref="Model.Enums.CallKind.Apply"/>
        /// на новом экземпляре — непрозрачная заявка правил носителя (для баффа — сила и «врождённый», О-89)</param>
        /// <param name="carrierId">Id носителя логики; null — только при <see cref="Model.Enums.CallKind.Apply"/> на новом
        /// экземпляре; у капсул со слот-логиками (способность, владелец с логиками) — непустой (О-95)</param>
        public CapsuleRef(Capsule capsule, object bearer, string carrierId)
        {
            Capsule = capsule;
            Bearer = bearer;
            CarrierId = carrierId;
        }

        /// <summary>Капсула описания</summary>
        internal Capsule Capsule { get; }

        /// <summary>
        /// Носитель — модель, на которой искать носителя логики; при применении на новом экземпляре — заявка правил
        /// носителя (О-89)
        /// </summary>
        public object Bearer { get; }

        /// <summary>Id носителя логики; null — только при применении на новом экземпляре (О-95)</summary>
        public string CarrierId { get; }

        /// <summary>
        /// Тот же носитель логики: тот же носитель по ссылке и тот же id носителя (порядковое сравнение) — одно место
        /// правила тождества носителя для ядра (механизм капсулы, запрет снятия исполняемого на стеке)
        /// </summary>
        /// <param name="bearer">Носитель другой ссылки или входа</param>
        /// <param name="carrierId">Id носителя логики другой ссылки или входа</param>
        internal bool IsSameCarrier(object bearer, string carrierId) =>
            ReferenceEquals(Bearer, bearer) && string.Equals(CarrierId, carrierId, System.StringComparison.Ordinal);
    }
}
