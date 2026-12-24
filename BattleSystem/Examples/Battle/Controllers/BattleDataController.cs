using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Сеттеры моделей боя — единственный писатель модели боя, основного индекса, записей пешек, рождающейся и не
    /// родившихся пешек, Наблюдателя, ссылки на броски, заявок изгнания и исхода и признака паузы процесса. Проверок,
    /// логов и оповещений здесь нет: допустимость перехода по таблице состояний боя проверяет машина состояний
    /// боя — единственный вызывающий сеттеров этапа и процесса; события поднимает шина после записи.
    /// </summary>
    /// <remarks>
    /// Поля, связанные правилом, пишутся только составными сеттерами: «конец игры» — вместе с победителем, «отказ» —
    /// вместе с причиной и паузой процесса, «выключен» — полным сбросом модели. В составных сеттерах этап пишется
    /// последним. Модель и индекс очищаются, а не пересоздаются: виды только для чтения держат те же списки.
    /// </remarks>
    internal static class BattleDataController
    {
        /// <summary>
        /// Этап боя без связанных полей: ожидание подтверждения, загрузка, бой, сохранение. «Конец игры», «выключен» и
        /// «отказ» этим сеттером не пишутся — для них составные сеттеры. Вызывает только машина состояний боя после
        /// сверки перехода с таблицей состояний
        /// </summary>
        /// <param name="data">Модель боя</param>
        /// <param name="state">Этап</param>
        internal static void SetState(this BattleData data, BattleState state) => data.State = state;

        /// <summary>Переход в «конец игры»: заявки снимаются, победитель, затем этап</summary>
        /// <param name="data">Модель боя</param>
        /// <param name="winner">Номер стороны-победителя: 0 или 1</param>
        internal static void SetEndGame(this BattleData data, int winner)
        {
            data.ClearPending();
            data.Winner = winner;
            data.State = BattleState.EndGame;
        }

        /// <summary>
        /// Переход в «отказ»: причина, пауза текущего процесса (если он есть), затем этап. Победитель не меняется
        /// </summary>
        /// <param name="data">Модель боя</param>
        /// <param name="reason">Причина отказа</param>
        internal static void SetFaulted(this BattleData data, BattleFailureReason reason)
        {
            data.FailureReason = reason;
            if (data.CurrentProcess != null)
                data.CurrentProcess.IsPaused = true;
            data.State = BattleState.Faulted;
        }

        /// <summary>
        /// Переход в «выключен» — полный сброс модели: пауза текущего процесса (он завершается на ближайшей
        /// проверке), индекс, рождающаяся и не родившиеся пешки, Наблюдатель, броски, расширения, заявки, процесс,
        /// снимок, причина, победитель, затем этап
        /// </summary>
        /// <param name="data">Модель боя</param>
        internal static void SetOff(this BattleData data)
        {
            if (data.CurrentProcess != null)
                data.CurrentProcess.IsPaused = true;
            data.Index.Clear();
            data.BirthingPawn = null;
            data.NotBorn.Clear();
            data.Observer = null;
            data.Rolls = null;
            data.Extensions.Clear();
            data.ClearPending();
            data.CurrentProcess = null;
            data.LastSnapshot = null;
            data.FailureReason = null;
            data.Winner = BattleData.NoWinner;
            data.State = BattleState.Off;
        }

        /// <summary>Броски боя, полученные от логики броска</summary>
        /// <param name="data">Модель боя</param>
        /// <param name="rolls">Модель бросков</param>
        internal static void SetRolls(this BattleData data, RollData rolls) => data.Rolls = rolls;

        /// <summary>
        /// Расширения этого боя вместо прежних: задаются входом в «загрузку», снимаются выключением боя
        /// </summary>
        /// <param name="data">Модель боя</param>
        /// <param name="extensions">Набор «точный тип → модель»</param>
        internal static void SetExtensions(this BattleData data,
            IReadOnlyDictionary<Type, IBattleExtension> extensions)
        {
            data.Extensions.Clear();
            foreach (var pair in extensions)
                data.Extensions.Add(pair.Key, pair.Value);
        }

        /// <summary>Последний согласованный снимок; в «ожидании подтверждения» — отложенный</summary>
        /// <param name="data">Модель боя</param>
        /// <param name="snapshot">Снимок; null — снимка нет</param>
        internal static void SetLastSnapshot(this BattleData data, BattleSnapshot snapshot) =>
            data.LastSnapshot = snapshot;

        /// <summary>
        /// Текущий процесс. Вызывает только машина состояний боя — вместе с переходом этапа. Уходящий процесс (снятый
        /// или заменённый) ставится на паузу: процесс, который больше не текущий, всегда остановлен
        /// </summary>
        /// <param name="data">Модель боя</param>
        /// <param name="process">Процесс; null — процесса нет</param>
        internal static void SetCurrentProcess(this BattleData data, BattleProcess process)
        {
            if (data.CurrentProcess != null && !ReferenceEquals(data.CurrentProcess, process))
                data.CurrentProcess.IsPaused = true;
            data.CurrentProcess = process;
        }

        /// <summary>
        /// Новая запись в конец индекса: номер — текущее число записей. Сначала шаги, которые могут отказать
        /// (создание записи, словарь по пешке — повтор пешки отказывает), затем списки по номерам и стороны: при
        /// отказе хранилища не меняются
        /// </summary>
        /// <remarks>
        /// Предусловие вызывающего: все записи стороны 0 добавляются раньше записей стороны 1 — так номера идут подряд
        /// и сторона 0 первой. Контроллер порядок сторон не проверяет
        /// </remarks>
        /// <param name="index">Основной индекс</param>
        /// <param name="pawn">Пешка</param>
        /// <param name="side">Сторона: 0 или 1</param>
        /// <param name="guid">Guid персонажа; у мобов пусто</param>
        /// <param name="participant">Участник; null — переноса нет</param>
        /// <param name="isExiled">Признак изгнания: при загрузке из сохранения — сохранённый, иначе false</param>
        /// <returns>Новая запись</returns>
        internal static BattlePawnEntry AddEntry(this BattleIndex index, ExamplePawn pawn, int side, string guid,
            IBattleParticipant participant, bool isExiled)
        {
            var sideList = index.Sides[side];
            var entry = new BattlePawnEntry(pawn, index.Ordered.Count, side, guid, participant)
            {
                IsExiled = isExiled
            };
            index.ByPawn.Add(pawn, entry);
            index.Ordered.Add(entry);
            sideList.Add(entry);
            return entry;
        }

        /// <summary>Рождающаяся пешка: задаётся перед подготовкой при рождении, снимается по её итогу</summary>
        /// <param name="data">Модель боя</param>
        /// <param name="pawn">Пешка; null — подготовки нет</param>
        internal static void SetBirthingPawn(this BattleData data, ExamplePawn pawn) => data.BirthingPawn = pawn;

        /// <summary>Пешка, не прошедшая подготовку при рождении, — в конец списка не родившихся</summary>
        /// <param name="data">Модель боя</param>
        /// <param name="pawn">Пешка</param>
        internal static void AddNotBorn(this BattleData data, ExamplePawn pawn) => data.NotBorn.Add(pawn);

        /// <summary>Наблюдатель этого боя: задаётся первым шагом процесса загрузки, снимается выключением боя</summary>
        /// <param name="data">Модель боя</param>
        /// <param name="observer">Служебная пешка</param>
        internal static void SetObserver(this BattleData data, ObserverPawn observer) => data.Observer = observer;

        /// <summary>Изгнание записи: признак меняется с false на true</summary>
        /// <param name="entry">Запись пешки</param>
        internal static void MarkExiled(this BattlePawnEntry entry) => entry.IsExiled = true;

        /// <summary>Заявка изгнания в конец списка заявок; проверка повтора — у вызывающего</summary>
        /// <param name="data">Модель боя</param>
        /// <param name="entry">Запись пешки</param>
        internal static void AddPendingExile(this BattleData data, BattlePawnEntry entry) =>
            data.PendingExiles.Add(entry);

        /// <summary>Снятие всех заявок изгнания</summary>
        /// <param name="data">Модель боя</param>
        internal static void ClearPendingExiles(this BattleData data) => data.PendingExiles.Clear();

        /// <summary>Заявка исхода по операции</summary>
        /// <param name="data">Модель боя</param>
        /// <param name="winner">Номер стороны-победителя; <see cref="BattleData.NoWinner"/> — снять заявку</param>
        internal static void SetPendingWinner(this BattleData data, int winner) => data.PendingWinner = winner;

        /// <summary>Снятие заявок изгнания и исхода</summary>
        /// <param name="data">Модель боя</param>
        internal static void ClearPending(this BattleData data)
        {
            data.PendingExiles.Clear();
            data.PendingWinner = BattleData.NoWinner;
        }

        private static void Clear(this BattleIndex index)
        {
            index.Ordered.Clear();
            index.ByPawn.Clear();
            index.Sides[0].Clear();
            index.Sides[1].Clear();
        }
    }
}
