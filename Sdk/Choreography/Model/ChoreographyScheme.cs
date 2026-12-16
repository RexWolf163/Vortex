using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Sdk.Choreography.Model
{
    /// <summary>
    /// Схема хореографии: имена точек-состояний и цепочки (<see cref="ChoreographyChain"/>), ссылающиеся на точки
    /// по индексу. В рантайме не меняется.
    /// <list type="bullet">
    /// <item>Точка с индексом <see cref="DefaultPointIndex"/> — закреплённая начальная <see cref="DefaultPointName"/>;
    /// в цепочки не входит.</item>
    /// <item>Слой точки у хореографа — дочерний объект с именем точки; индекс точки — индекс в списке слоёв.</item>
    /// <item>Нарушения правил показывает самопроверка; загруженные данные не исправляются.</item>
    /// </list>
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public sealed partial class ChoreographyScheme
    {
        /// <summary>Имя закреплённой начальной точки</summary>
        public const string DefaultPointName = "[Default]";

        /// <summary>Индекс закреплённой начальной точки</summary>
        public const int DefaultPointIndex = 0;

        [SerializeField, Tooltip("Имена точек-состояний. Элемент 0 — закреплённая начальная точка [Default].")]
        [ListDrawerSettings(IsReadOnly = true, OnTitleBarGUI = "DrawPointsTitleBar",
            OnBeginListElementGUI = "BeginPointRow", OnEndListElementGUI = "EndPointRow")]
        private string[] points = { DefaultPointName };

        [SerializeField, Tooltip("Цепочки, запускаемые командами.")]
        [OnInspectorGUI("BindChains", false)]
        private ChoreographyChain[] chains = new ChoreographyChain[0];

        /// <summary>Имена точек-состояний; элемент <see cref="DefaultPointIndex"/> — <see cref="DefaultPointName"/></summary>
        public IReadOnlyList<string> Points => points;

        /// <summary>Цепочки, запускаемые командами</summary>
        public IReadOnlyList<ChoreographyChain> Chains => chains;

        /// <summary>Имя точки годно: не пустое и не из одних пробелов</summary>
        internal static bool IsValidPointName(string name) => !string.IsNullOrWhiteSpace(name);

        /// <summary>Имя команды годно: не пустое и не из одних пробелов</summary>
        internal static bool IsValidCommand(string command) => !string.IsNullOrWhiteSpace(command);

        /// <summary>
        /// Индекс точки годен для цепочки: не начальная точка и в пределах словаря из <paramref name="pointCount"/> точек
        /// </summary>
        internal static bool IsValidChainPointIndex(int index, int pointCount) =>
            index > DefaultPointIndex && index < pointCount;
    }
}
