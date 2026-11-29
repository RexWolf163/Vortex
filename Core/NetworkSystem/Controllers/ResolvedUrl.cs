namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Итог сборки адреса запроса: адрес для отправки, нормализованный адрес для масок, признак http.
    /// </summary>
    internal sealed class ResolvedUrl
    {
        /// <summary>Адрес для отправки: основа, путь и параметры.</summary>
        public string Url { get; }

        /// <summary>
        /// Адрес для проверки масок: <c>схема://хост[:порт]/путь</c> — без параметров, схема и хост
        /// в нижнем регистре, порт по умолчанию убран, регистр пути сохранён.
        /// </summary>
        public string MaskInput { get; }

        /// <summary>Схема адреса — http (не https).</summary>
        public bool IsHttp { get; }

        /// <summary>Создать итог сборки адреса.</summary>
        internal ResolvedUrl(string url, string maskInput, bool isHttp)
        {
            Url = url;
            MaskInput = maskInput;
            IsHttp = isHttp;
        }
    }
}
