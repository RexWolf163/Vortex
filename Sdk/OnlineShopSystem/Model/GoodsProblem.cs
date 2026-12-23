namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Одно нарушение настройки товара: где и что не так. Находит <see cref="OnlineGoodsRules"/>.
    /// </summary>
    internal readonly struct GoodsProblem
    {
        /// <summary>Путь от товара по его свойствам, например <c>Components[1].Items[0]</c></summary>
        internal string Path { get; }

        /// <summary>Что не так</summary>
        internal string Message { get; }

        internal GoodsProblem(string path, string message)
        {
            Path = path;
            Message = message;
        }
    }
}
