using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Один уровень стека <c>@gosub</c> в форме, которую можно проверить по текущей версии сценария: где стоит сама
    /// команда <c>@gosub</c>, куда она ведёт и какая помеченная строка стоит выше неё. Точку возврата (следующую
    /// команду) не хранит — её заново вычисляет плейлист Naninovel. Порядок уровней задаёт список владельца.
    /// </summary>
    /// <remarks>
    /// Индексы 0-based, как у Naninovel (<c>LineNumber = LineIndex + 1</c>); −1 — не задано.
    /// Часть формата сейва: имя типа, namespace, сборка и имена свойств пишутся в сейв — изменения только через
    /// <c>SaveReactor</c>.
    /// </remarks>
    [POCO]
    public sealed class NaniSaveGosubReturn
    {
        /// <summary>Ресурсный путь сценария, в котором стоит команда <c>@gosub</c></summary>
        public string GosubScriptPath { get; internal set; } = string.Empty;

        /// <summary>Индекс строки самой команды <c>@gosub</c> (0-based; −1 — не задано)</summary>
        public int GosubLineIndex { get; internal set; } = -1;

        /// <summary>Индекс встроенной команды самой команды <c>@gosub</c> в строке (0-based; −1 — не задано)</summary>
        public int GosubInlineIndex { get; internal set; } = -1;

        /// <summary>Сценарий цели — как записан в команде, без вычисления; пусто — тот же сценарий</summary>
        public string TargetScriptPath { get; internal set; } = string.Empty;

        /// <summary>Метка цели — как записана в команде, без вычисления; пусто — начало сценария</summary>
        public string TargetLabel { get; internal set; } = string.Empty;

        /// <summary>
        /// Ближайшая выше по тексту команда с <c>|#id|</c> или <c>meta:SAVE</c>; пустой ключ — такой команды до начала
        /// сценария нет (якорем служит начало сценария: поиск <c>@gosub</c> идёт от него)
        /// </summary>
        public NaniSaveAnchor Anchor { get; internal set; } = new();
    }
}
