using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.Choreography.Model
{
    /// <summary>
    /// Цепочка хореографии: команда и упорядоченные индексы точек схемы-владельца (<see cref="ChoreographyScheme"/>).
    /// Команда запускает проход по точкам в этом порядке; повторы точек допустимы. Неуправляемая цепочка
    /// (<see cref="Uncontrolled"/>) с постановки запуска до закрытия не даёт сменить себя командой — только остановом.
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

        [SerializeField, LabelText("Неуправляемая цепочка")]
        [Tooltip("Пока цепочка идёт (с постановки запуска до закрытия), хореограф не принимает команды — они " +
                 "отбрасываются; прервать её можно только остановом (Stop) или выключением хореографа.")]
        private bool uncontrolled;

        /// <summary>Имя команды, запускающей цепочку</summary>
        public string Command => command;

        /// <summary>
        /// Неуправляемая: пока цепочка поставлена на запуск или идёт, команды хореографу отбрасываются; прервать её
        /// можно только остановом
        /// </summary>
        public bool Uncontrolled => uncontrolled;

        /// <summary>Индексы точек схемы по порядку прохода</summary>
        public IReadOnlyList<int> Points => points;
    }
}
