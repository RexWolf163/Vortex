using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.Choreography.Model
{
    /// <summary>
    /// Цепочка хореографии: команда и упорядоченные индексы точек схемы-владельца (<see cref="ChoreographyScheme"/>).
    /// Команда запускает проход по точкам в этом порядке; повторы точек допустимы.
    /// Правила индексов (без нулевой точки, в пределах словаря) и уникальность команды проверяет схема-владелец.
    /// В рантайме не меняется
    /// </summary>
    [Serializable, HideReferenceObjectPicker, ClassLabel("$command")]
    public sealed partial class ChoreographyChain
    {
        [SerializeField, Tooltip("Имя команды, запускающей цепочку. Уникально в схеме.")]
        private string command;

        [SerializeField, Tooltip("Индексы точек схемы по порядку прохода. Нулевая точка недопустима, повторы допустимы.")]
        [ValueDropdown("GetPointItems"), ListDrawerSettings(ElementColor = "GetPointColor")]
        private int[] points = new int[0];

        /// <summary>Имя команды, запускающей цепочку</summary>
        public string Command => command;

        /// <summary>Индексы точек схемы по порядку прохода</summary>
        public IReadOnlyList<int> Points => points;
    }
}
