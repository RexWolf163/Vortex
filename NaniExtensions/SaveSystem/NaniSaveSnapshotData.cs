using System.Collections.Generic;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Снимок позиции и сцены идущей цепочки сценариев Naninovel в сейве: откуда и с какой сценой продолжить
    /// цепочку после загрузки. Снимок бывает только у цепочки, запущенной с сохранением позиции.
    /// «Снимок есть» ⇔ непустой <see cref="ChainRootScript"/> (<c>string.IsNullOrEmpty</c>: из сейва может прийти
    /// <c>null</c>); при пустом корне остальные поля не значимы. Пустой <see cref="ScriptPath"/> при непустом корне —
    /// <b>точка отката</b>: позицию сохранить нельзя было, есть только корень, источник и переменные старта — загрузка
    /// начинает цепочку с начала с ними.
    /// </summary>
    /// <remarks>
    /// <see cref="ChainRootScript"/> объявлен последним: при обрыве загрузки на любом свойстве корень останется пустым,
    /// и снимок будет считаться отсутствующим, а не частичным.
    /// Часть формата сейва: переименование типа, namespace, сборки или свойства и смена типа свойства — только через
    /// <c>SaveReactor</c>; добавление и удаление свойств совместимы.
    /// </remarks>
    public sealed class NaniSaveSnapshotData : GameModel.IGameData
    {
        /// <summary>GUID квеста-источника. Пусто — цепочка своего механизма разработчика (источника-квеста нет)</summary>
        public string SourceQuestGuid { get; internal set; } = string.Empty;

        /// <summary>
        /// Порядковый номер (0-based) <c>WaitStopNaniScript</c>, ловящей корень, среди <c>WaitStop</c> квеста-источника;
        /// −1 — нет
        /// </summary>
        public int SourceWaitStopOrdinal { get; internal set; } = -1;

        /// <summary>Ресурсный путь сценария, в котором стоит позиция</summary>
        public string ScriptPath { get; internal set; } = string.Empty;

        /// <summary>
        /// Якорь текущей команды (реплика или метка вёрстки). Не значим, если позиция — выбор
        /// (<see cref="VisibleChoiceIds"/> непуст)
        /// </summary>
        public NaniSaveAnchor Anchor { get; internal set; } = new();

        /// <summary>Резерв: индекс строки текущей команды плеера (0-based; −1 — не задано)</summary>
        public int LineIndex { get; internal set; } = -1;

        /// <summary>
        /// Тела стабильных id (<c>|#id|</c>, без разделителей) видимых вариантов выбора в порядке показа. Непусто —
        /// позиция — выбор
        /// </summary>
        public List<string> VisibleChoiceIds { get; internal set; } = new();

        /// <summary>Выбранные варианты открытых вложенных блоков выбора; порядок не значим</summary>
        public List<NaniSavePickedChoice> PickedChoices { get; internal set; } = new();

        /// <summary>Стек <c>@gosub</c>: от дна к вершине</summary>
        public List<NaniSaveGosubReturn> GosubReturns { get; internal set; } = new();

        /// <summary>
        /// Состояние сцены — JSON состояния сервисов Naninovel (фоны, персонажи, принтеры без текста, звук без голоса,
        /// камера). Формат Naninovel 1.20
        /// </summary>
        public string SceneStateJson { get; internal set; } = string.Empty;

        /// <summary>Переменные Naninovel на момент запуска цепочки — для отката «корень с начала»</summary>
        public List<NaniSaveVariable> ChainStartVariables { get; internal set; } = new();

        /// <summary>
        /// Путь, которым запущена цепочка; признак «снимок есть». Объявлен последним (см. remarks типа)
        /// </summary>
        public string ChainRootScript { get; internal set; } = string.Empty;
    }
}
