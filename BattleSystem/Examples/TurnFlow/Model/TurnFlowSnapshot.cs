using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.TurnFlow.Model.Enums;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.TurnFlow.Model
{
    /// <summary>
    /// Формат состояния хода в снимке боя: сделана ли первая расстановка отсчётов, фаза хода, номер ходящей пешки в
    /// основном индексе боя и номера пешек, оживлённых и ждущих новой расстановки отсчёта (пусто — таких нет). Отсчётов
    /// здесь нет — они в состоянии пешек того же снимка.
    /// </summary>
    /// <remarks>
    /// Формат сохранения: имена типа, пространства имён, сборки и свойств (<c>IsCountdownSet</c>, <c>Phase</c>,
    /// <c>MoverNumber</c>, <c>PendingCountdownSetData</c>) не переименовывать и не переносить; новые свойства — только
    /// в конец. Строка без поля отметок читается как «отметок нет». Проверок здесь нет — фазу (только «нет хода» или
    /// «управление»), номера (из индекса, без повторов) и их согласованность проверяет разбор строки.
    /// </remarks>
    [POCO]
    internal sealed class TurnFlowSnapshot
    {
        /// <summary>Пустой снимок для сериализатора: расстановки нет, хода нет, отметок нет</summary>
        public TurnFlowSnapshot()
        {
            MoverNumber = -1;
            PendingCountdownSetData = new int[0];
        }

        /// <summary>Снимок со значениями; номера отметок копируются в том же порядке</summary>
        /// <param name="isCountdownSet">Первая расстановка отсчётов сделана</param>
        /// <param name="phase">Фаза хода: «нет хода» или «управление»</param>
        /// <param name="moverNumber">Номер ходящей пешки в основном индексе; −1 — хода нет</param>
        /// <param name="pendingCountdownSetNumbers">Номера пешек, ждущих новой расстановки отсчёта</param>
        internal TurnFlowSnapshot(bool isCountdownSet, TurnPhase phase, int moverNumber,
            IReadOnlyList<int> pendingCountdownSetNumbers)
        {
            IsCountdownSet = isCountdownSet;
            Phase = phase;
            MoverNumber = moverNumber;
            PendingCountdownSetData = new int[pendingCountdownSetNumbers.Count];
            for (var i = 0; i < PendingCountdownSetData.Length; i++)
                PendingCountdownSetData[i] = pendingCountdownSetNumbers[i];
        }

        /// <summary>Первая расстановка отсчётов сделана</summary>
        public bool IsCountdownSet { get; private set; }

        /// <summary>Фаза хода на простое: «нет хода» или «управление»</summary>
        public TurnPhase Phase { get; private set; }

        /// <summary>Номер ходящей пешки в основном индексе боя; −1 — хода нет</summary>
        public int MoverNumber { get; private set; }

        /// <summary>
        /// Номера пешек, ждущих новой расстановки отсчёта, — обёртка только для чтения над хранилищем, строится при
        /// каждом чтении; хранилища нет (повреждённая строка) — null
        /// </summary>
        public IReadOnlyList<int> PendingCountdownSetNumbers =>
            PendingCountdownSetData == null ? null : Array.AsReadOnly(PendingCountdownSetData);

        /// <summary>Номера пешек, ждущих новой расстановки отсчёта, — хранилище для сериализатора</summary>
        [IsPOCO]
        private int[] PendingCountdownSetData { get; set; }
    }
}
