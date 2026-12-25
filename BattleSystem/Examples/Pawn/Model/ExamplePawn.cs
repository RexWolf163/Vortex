using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Examples.Pawn.Model.Enums;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.Extensions.LogicExtensions.Actions;

namespace Vortex.BattleSystem.Examples.Pawn.Model
{
    /// <summary>
    /// Боевая пешка образца — участник расчёта с постоянной картой волновых параметров, именем, классом и уровнем.
    /// Хранит стадию жизни, боевое положение и значения в моменте; писатели этих данных — операции пакета Pawn и логики
    /// владельца механики через сеттер пакета. Данные других механик добавляются расширениями
    /// (<see cref="IPawnExtension"/>), а не новыми полями. Игровой логики в модели нет.
    /// </summary>
    /// <remarks>
    /// Создаётся только операциями создания пакета Pawn (при рождении или загрузке); между боями не переиспользуется.
    /// Начальные значения волновых параметров задаются при создании, дальше их меняет расчёт;
    /// индивидуальных счётчиков действия у пешки нет.
    /// </remarks>
    public sealed class ExamplePawn : BasePawn
    {
        private static readonly IReadOnlyList<string> NoCounters = Array.AsReadOnly(new string[0]);

        private static readonly IReadOnlyList<string> MomentKeys = Array.AsReadOnly(new[]
        {
            ExampleParameterKeys.Attack, ExampleParameterKeys.Ability, ExampleParameterKeys.Luck,
            ExampleParameterKeys.Speed
        });

        private readonly Dictionary<string, long> _moments = new(StringComparer.Ordinal);

        /// <summary>Пешка с картой образца; имя и класс сохраняются как есть — их проверяет операция создания</summary>
        /// <param name="id">Имя пешки</param>
        /// <param name="classKey">Ключ класса; null — класс не задан</param>
        /// <param name="level">Уровень, не меньше 1</param>
        /// <param name="extensions">Набор расширений этой пешки: точный тип → модель</param>
        /// <param name="values">Игровые значения и значения ресурсов ×100 по ключам карты</param>
        /// <param name="pureValues">Чистая база ×100 по ключам карты, кроме ресурсов</param>
        internal ExamplePawn(string id, string classKey, int level,
            IReadOnlyDictionary<Type, IPawnExtension> extensions, IReadOnlyDictionary<string, long> values,
            IReadOnlyDictionary<string, long> pureValues)
            : base(ExamplePawnMap.Definitions, NoCounters, values, pureValues)
        {
            Id = id;
            ClassKey = classKey;
            Level = level;
            Extensions = extensions;
            foreach (var key in MomentKeys)
                _moments.Add(key, 0);
            Moments = new ReadOnlyDictionary<string, long>(_moments);
        }

        /// <summary>Имя пешки — в журналах и строковом представлении; в бою не меняется</summary>
        public string Id { get; }

        /// <summary>Ключ класса; непрозрачен для пакета; null — класс не задан; в бою не меняется</summary>
        public string ClassKey { get; }

        /// <summary>
        /// Уровень, с которым пешка вышла в бой, не меньше 1; в бою не меняется. Параметры по нему уже посчитаны
        /// </summary>
        public int Level { get; }

        /// <summary>Стадия жизни; пишут только операции пакета Pawn. Открыта на чтение для представления</summary>
        public PawnLifecycle Lifecycle { get; internal set; } = PawnLifecycle.Created;

        /// <summary>
        /// Боевое положение — устоявшееся состояние между волнами; пишет только пересчёт положения пакета. До первого
        /// пересчёта — <see cref="PawnPosition.Undefined"/>. Внутри волны решения принимаются не по нему, а по предикатам
        /// </summary>
        public PawnPosition Position { get; internal set; } = PawnPosition.Undefined;

        /// <summary>
        /// Значения в моменте по ключам основных параметров (×100, прибавка; вне способности — 0) — вид только для чтения
        /// для узлов пакета
        /// </summary>
        internal IReadOnlyDictionary<string, long> Moments { get; }

        /// <summary>Расширения по точному типу — для узлов пакета; состав в бою не меняется</summary>
        internal IReadOnlyDictionary<Type, IPawnExtension> Extensions { get; }

        /// <summary>
        /// Смена положения: пешка, прежнее и новое положение. Многоразовое. Первое событие — из
        /// <see cref="PawnPosition.Undefined"/>: это установка положения, а не смена. Исключения подписчиков не
        /// изолируются: исключение обрывает рассылку остальным, положение к этому моменту уже записано
        /// </summary>
        public event Action<ExamplePawn, PawnPosition, PawnPosition> OnPositionChanged;

        /// <summary>Значение в моменте по ключу основного параметра (×100)</summary>
        /// <param name="key">Ключ: attack, ability, luck или speed</param>
        /// <exception cref="KeyNotFoundException">У ключа нет значения в моменте</exception>
        public long GetMoment(string key) =>
            key != null && _moments.TryGetValue(key, out var value)
                ? value
                : throw new KeyNotFoundException($"У пешки {Id} нет значения в моменте по ключу «{key}».");

        /// <summary>
        /// Расширение пешки по точному типу модели. Пишет в модель только контроллер её механики
        /// </summary>
        /// <typeparam name="T">Тип модели; по базовому типу или интерфейсу расширение не отдаётся</typeparam>
        /// <exception cref="KeyNotFoundException">Типа нет в списке расширений пешки</exception>
        public T GetExtension<T>() where T : class, IPawnExtension =>
            Extensions.TryGetValue(typeof(T), out var extension)
                ? (T)extension
                : throw new KeyNotFoundException(
                    $"У пешки {Id} нет расширения {typeof(T).Name} — добавьте его в список расширений пешки.");

        /// <summary>Строковое представление — имя пешки</summary>
        public override string ToString() => Id;

        /// <summary>Записать значение в моменте по ключу основного параметра; набор ключей не расширяется</summary>
        /// <param name="key">Ключ: attack, ability, luck или speed</param>
        /// <param name="value">Значение ×100</param>
        /// <exception cref="KeyNotFoundException">У ключа нет значения в моменте</exception>
        internal void SetMoment(string key, long value)
        {
            if (key == null || !_moments.ContainsKey(key))
                throw new KeyNotFoundException($"У пешки {Id} нет значения в моменте по ключу «{key}».");
            _moments[key] = value;
        }

        /// <summary>
        /// Разослать смену положения; вызывает только пересчёт положения — после записи <see cref="Position"/>
        /// </summary>
        /// <param name="previous">Прежнее положение</param>
        internal void CallOnPositionChanged(PawnPosition previous) => OnPositionChanged.Fire(this, previous, Position);
    }
}
