namespace Vortex.Sdk.OnlineShopSystem.Model.Enums
{
    /// <summary>
    /// Чем кончился приём одного платежа к праву на товар. Записано ли право на диск, исход не говорит: после сбоя
    /// записи платёж <see cref="AlreadyAccepted"/>, а право существует только в памяти.
    /// </summary>
    internal enum PaymentAcceptance
    {
        /// <summary>Не принят: в id есть символ, с которым его нельзя хранить</summary>
        Rejected = 0,

        /// <summary>Добавлен к праву на этот товар</summary>
        Accepted = 1,

        /// <summary>Уже числится за этим товаром; ничего не изменено</summary>
        AlreadyAccepted = 2,

        /// <summary>Уже числится за другим товаром; ничего не изменено</summary>
        AcceptedForOtherItem = 3
    }
}
