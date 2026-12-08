using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Выбранный вариант открытого вложенного блока выбора: какой вариант выбран и где, по подсказке, продолжить после
    /// блока. Путь сценария не хранит — блок всегда в сценарии позиции (продолжение блока в другом сценарии Naninovel
    /// не поддерживает, а <c>@gosub</c> внутри вложенных блоков вне модели).
    /// </summary>
    /// <remarks>
    /// Часть формата сейва: имя типа, namespace, сборка и имена свойств пишутся в сейв — изменения только через
    /// <c>SaveReactor</c>.
    /// </remarks>
    [POCO]
    public sealed class NaniSavePickedChoice
    {
        /// <summary>
        /// Тело стабильного id (<c>|#id|</c>, без разделителей) строки <c>@choice</c> выбранного варианта. У вариантов
        /// выбора бывает только стабильный id — метка вёрстки для них не используется.
        /// </summary>
        public string ChoiceId { get; internal set; } = string.Empty;

        /// <summary>
        /// Подсказка: индекс строки точки продолжения после блока (0-based; −1 — подсказки нет). Точка продолжения
        /// пересчитывается по текущему сценарию, номер — только для сверки.
        /// </summary>
        public int ContinueLineIndex { get; internal set; } = -1;
    }
}
