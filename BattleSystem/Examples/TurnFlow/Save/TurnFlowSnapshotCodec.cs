using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.TurnFlow.Model;
using Vortex.BattleSystem.Examples.TurnFlow.Model.Enums;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.TurnFlow.Save
{
    /// <summary>
    /// Запись и разбор строки состояния хода в снимке боя. Разбор проверяет строку и переводит номера в записи
    /// основного индекса; модель не пишет.
    /// </summary>
    /// <remarks>
    /// Допустимая строка: фаза — «нет хода» или «управление»; «нет хода» ⇔ номер −1; номер ходящей и номера отметок —
    /// из индекса; отметки — не пусто как значение, без повторов; без первой расстановки хода нет. Допустимы отметки
    /// при отсутствии расстановки, ходящая среди отметок и мёртвая или изгнанная ходящая. Нарушение — исключение:
    /// загрузка боя уходит в «Отказ».
    /// </remarks>
    internal static class TurnFlowSnapshotCodec
    {
        /// <summary>Строка состояния хода</summary>
        /// <param name="data">Состояние очереди ходов на простое</param>
        /// <exception cref="InvalidOperationException">Фаза «начало» или «конец» — на простое её не бывает</exception>
        internal static string Write(TurnFlowData data)
        {
            if (data.Phase != TurnPhase.None && data.Phase != TurnPhase.Control)
                throw new InvalidOperationException($"Снимок хода в фазе {data.Phase}: на простое фаза — только " +
                                                    "«нет хода» или «управление».");
            var numbers = new List<int>(data.PendingCountdownSet.Count);
            foreach (var entry in data.PendingCountdownSet)
                numbers.Add(entry.Number);
            var mover = data.Phase == TurnPhase.Control ? data.Mover.Number : -1;
            return new TurnFlowSnapshot(data.IsCountdownSet, data.Phase, mover, numbers).SerializeProperties()
                .Compress();
        }

        /// <summary>Разобрать и проверить строку состояния хода</summary>
        /// <param name="text">Непустая строка</param>
        /// <param name="index">Основной индекс боя</param>
        /// <param name="isCountdownSet">Первая расстановка сделана</param>
        /// <param name="mover">Запись ходящей; null — хода нет</param>
        /// <param name="pending">Записи пешек, ждущих расстановки, — новый список</param>
        /// <exception cref="InvalidOperationException">Строка не разбирается или недопустима</exception>
        internal static void Read(string text, BattleIndex index, out bool isCountdownSet, out BattlePawnEntry mover,
            out List<BattlePawnEntry> pending)
        {
            var snapshot = text.Decompress()?.DeserializeProperties<TurnFlowSnapshot>() ??
                           throw Fail("строка не разбирается");
            if (snapshot.Phase != TurnPhase.None && snapshot.Phase != TurnPhase.Control)
                throw Fail($"фаза {snapshot.Phase} — допустимы только «нет хода» и «управление»");
            if ((snapshot.Phase == TurnPhase.None) != (snapshot.MoverNumber == -1))
                throw Fail($"фаза {snapshot.Phase} не согласована с номером ходящей {snapshot.MoverNumber}");
            if (!snapshot.IsCountdownSet && snapshot.Phase != TurnPhase.None)
                throw Fail("ход есть, а первой расстановки не было");

            isCountdownSet = snapshot.IsCountdownSet;
            mover = snapshot.MoverNumber == -1 ? null : Entry(index, snapshot.MoverNumber);

            var numbers = snapshot.PendingCountdownSetNumbers ?? throw Fail("отметок нет как значения");
            pending = new List<BattlePawnEntry>(numbers.Count);
            foreach (var number in numbers)
            {
                var entry = Entry(index, number);
                if (pending.Contains(entry))
                    throw Fail($"повтор номера {number} в отметках");
                pending.Add(entry);
            }
        }

        private static BattlePawnEntry Entry(BattleIndex index, int number) =>
            index.GetByNumber(number) ?? throw Fail($"номера {number} нет в основном индексе");

        private static InvalidOperationException Fail(string problem) =>
            new($"Состояние хода в снимке недопустимо: {problem}.");
    }
}
