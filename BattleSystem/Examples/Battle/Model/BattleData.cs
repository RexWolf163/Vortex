using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Модель боя — состояние боя одной сессии: этап, победитель, основной индекс, причина отказа, броски, расширения;
    /// закрыто от внешних читателей — последний снимок и текущий процесс. Снаружи только чтение; пишет только контроллер
    /// боя. Данные других механик добавляются расширениями (<see cref="IBattleExtension"/>), а не новыми полями.
    /// Игровой логики и событий здесь нет; исход для стороны и фаза ростера не хранятся — они производные.
    /// </summary>
    /// <remarks>
    /// Один экземпляр на сессию игры: при выключении боя контроллер очищает его, а не пересоздаёт, — ссылки на модель и
    /// индекс у читателей остаются верными.
    /// </remarks>
    public sealed class BattleData
    {
        /// <summary>Победителя нет — исход не выставлен</summary>
        public const int NoWinner = -1;

        /// <summary>Пустая модель: «выключен», победителя нет</summary>
        internal BattleData()
        {
            Index = new BattleIndex();
        }

        /// <summary>Этап боя</summary>
        public BattleState State { get; internal set; } = BattleState.Off;

        /// <summary>
        /// Номер стороны-победителя: 0 или 1 в «конце игры» и «сохранении»; <see cref="NoWinner"/> в «выключен»,
        /// «ожидании подтверждения», «загрузке» и «бою»; в «отказе» — каким был на входе в «Отказ». Пишется в одном
        /// переходе с «концом игры»
        /// </summary>
        public int Winner { get; internal set; } = NoWinner;

        /// <summary>Основной индекс — один экземпляр на сессию</summary>
        public BattleIndex Index { get; }

        /// <summary>Причина отказа; только в «отказе», иначе null</summary>
        public BattleFailureReason FailureReason { get; internal set; }

        /// <summary>Броски боя с журналом; null — боя нет или броски не запущены. На каждый бой — новые</summary>
        public RollData Rolls { get; internal set; }

        /// <summary>
        /// Расширения по точному типу — для узлов боя. Набор ставит вход в «загрузку» до оповещения о ней, снимает
        /// выключение; пока бой идёт, состав равен списку из настроек боя
        /// </summary>
        internal Dictionary<Type, IBattleExtension> Extensions { get; } = new();

        /// <summary>
        /// Расширение боя по точному типу модели. Есть с начала «загрузки» и до выключения боя. Расширений нет в
        /// «выключен», в «ожидании подтверждения» и в «отказе», если бой не дошёл до «загрузки». Пишет в модель только
        /// пакет её механики
        /// </summary>
        /// <typeparam name="T">Тип модели; по базовому типу или интерфейсу расширение не отдаётся</typeparam>
        /// <exception cref="KeyNotFoundException">
        /// Расширений сейчас нет или типа нет в списке расширений боя
        /// </exception>
        public T GetExtension<T>() where T : class, IBattleExtension =>
            Extensions.TryGetValue(typeof(T), out var extension)
                ? (T)extension
                : throw new KeyNotFoundException(
                    $"У боя в «{State}» нет расширения {typeof(T).Name}: бой не идёт, или типа нет в списке расширений " +
                    "боя в его настройках.");

        /// <summary>
        /// Последний согласованный снимок; в «ожидании подтверждения» — отложенный снимок из сохранения; в «загрузке» из
        /// снимка — сам этот снимок, и он же остаётся, если загрузка сорвалась; в «загрузке» из состава — null. Закрыт от
        /// внешних читателей: снаружи бой отдаёт его только строкой сохранения
        /// </summary>
        internal BattleSnapshot LastSnapshot { get; set; }

        /// <summary>
        /// Текущий процесс; null — процесса нет. Закрыт от внешних читателей: ход показывает загрузчик
        /// </summary>
        internal BattleProcess CurrentProcess { get; set; }

        /// <summary>
        /// Заявки изгнания, принятые в «бою» и ждущие ближайшего простоя ImpactWave; без повторов. Закрыты от внешних
        /// читателей
        /// </summary>
        internal List<BattlePawnEntry> PendingExiles { get; } = new();

        /// <summary>
        /// Заявка исхода по операции — номер стороны-победителя, ждущий ближайшего простоя; <see cref="NoWinner"/> —
        /// заявки нет. Закрыта от внешних читателей
        /// </summary>
        internal int PendingWinner { get; set; } = NoWinner;

        /// <summary>
        /// Рождающаяся пешка — готовится при рождении: основа видит её в списке доступных, записи в индексе у неё ещё
        /// нет; null — подготовки нет. Закрыта от внешних читателей
        /// </summary>
        internal ExamplePawn BirthingPawn { get; set; }

        /// <summary>
        /// Пешки, не прошедшие подготовку при рождении: остаются в модели до конца боя, но не входят в индекс, список
        /// доступных, исход, перенос и снимок; список только растёт. Закрыт от внешних читателей
        /// </summary>
        internal List<ExamplePawn> NotBorn { get; } = new();

        /// <summary>
        /// Наблюдатель — служебная пешка боя, источник обезличенных волн; null — вне боя и до первого шага процесса
        /// загрузки. Закрыт от внешних читателей модели: корни от него ставит операция шины
        /// </summary>
        internal ObserverPawn Observer { get; set; }
    }
}
