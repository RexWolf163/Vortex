namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Исход чтения метки вёрстки <c>meta:SAVE=&lt;метка&gt;</c> у команды сценария
    /// (<see cref="NaniSaveScriptRules.ReadSaveLabel"/>). Только значение — в сейв не пишется.
    /// </summary>
    public enum NaniSaveMetaLabelState
    {
        /// <summary>Параметра <c>meta</c> нет, он не задан или в нём нет ключа <c>SAVE</c></summary>
        None = 0,

        /// <summary>Непустая метка</summary>
        Label,

        /// <summary>Пустая метка: <c>SAVE=</c> или голый <c>SAVE</c></summary>
        Empty,

        /// <summary>Значение <c>meta</c> не простой текст (выражение <c>{…}</c> и т.п.) — статически не читается</summary>
        Unparsed,
    }
}
