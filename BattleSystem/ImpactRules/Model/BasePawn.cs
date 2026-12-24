using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Execution;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Пешка — участник и источник ImpactWave: параметры по карте наследника, ключи индивидуальных счётчиков, упорядоченный
    /// набор носителей логик со статусами, наборы счётчиков идущих действий, слот постоянной капсулы и списки полей и
    /// реакций для оркестратора. Модель чистая: набор носителей, статусы, списки полей и реакций и капсулу меняют только
    /// контроллеры пешки (набор носителей, список полей, команды), наборы счётчиков — только действие, значения — только
    /// ImpactWave.
    /// </summary>
    /// <remarks>
    /// Карта параметров и ключи счётчиков проверяются при создании: нарушение — исключение. Интерфейс участника
    /// реализован явно: им пользуется только оркестратор. Списки полей и реакций для оркестратора не меняются в пределах
    /// кадра — их заменяет целиком контроллер пешки вне кадра.
    /// </remarks>
    public abstract class BasePawn : IImpactSource
    {
        private readonly Dictionary<string, Parameter> _byKey = new(StringComparer.Ordinal);
        private readonly List<Parameter> _parameters = new();

        /// <summary>
        /// Пешка с картой параметров, ключами индивидуальных счётчиков наследника и начальными значениями параметров.
        /// Начальные значения задаются только здесь: дальше их меняет расчёт.
        /// </summary>
        /// <param name="map">Карта параметров; копируется</param>
        /// <param name="counterKeys">Ключи индивидуальных счётчиков (пусто — только счётчики основы); копируются</param>
        /// <param name="values">
        /// Значения для расчётов ×100 по ключам карты: игровое (обычный, ограничитель) или единственное (ресурс);
        /// null — все нули
        /// </param>
        /// <param name="pureValues">Чистые значения ×100 обычных и ограничителей по ключам карты; null — все нули</param>
        /// <exception cref="ArgumentNullException">Нет карты или списка ключей</exception>
        /// <exception cref="ArgumentException">Карта или ключи нарушают правила основы</exception>
        /// <exception cref="KeyNotFoundException">В переданных значениях нет ключа карты</exception>
        protected BasePawn(IReadOnlyList<ParameterDefinition> map, IReadOnlyList<string> counterKeys,
            IReadOnlyDictionary<string, long> values = null, IReadOnlyDictionary<string, long> pureValues = null)
        {
            if (map == null)
                throw new ArgumentNullException(nameof(map));
            if (counterKeys == null)
                throw new ArgumentNullException(nameof(counterKeys));
            foreach (var (path, message) in ParameterMapRules.Violations(map))
                throw new ArgumentException($"Карта параметров{path}: {message}", nameof(map));
            foreach (var (path, message) in CounterKeyRules.Violations(counterKeys))
                throw new ArgumentException($"Ключи счётчиков{path}: {message}", nameof(counterKeys));

            var keys = new string[counterKeys.Count];
            for (var i = 0; i < keys.Length; i++)
                keys[i] = counterKeys[i];
            CounterKeys = Array.AsReadOnly(keys);

            var fields = new List<ImpactField>();
            foreach (var definition in map)
            {
                var parameter = new Parameter(definition, values == null ? 0 : values[definition.Key],
                    pureValues == null || !definition.HasPure ? 0 : pureValues[definition.Key]);
                _byKey.Add(definition.Key, parameter);
                _parameters.Add(parameter);
                if (parameter.Pure != null)
                    fields.Add(parameter.Pure);
                fields.Add(parameter.Value);
            }

            foreach (var parameter in _parameters)
                if (parameter.Definition.IsResource)
                    parameter.Limiter = _byKey[parameter.Definition.LimiterKey];

            ParameterFields = Array.AsReadOnly(fields.ToArray());
            FieldArray = fields.ToArray();
            Carriers = CarrierEntries.AsReadOnly();

            CapsuleSlot = new PawnCapsule(this);
            BaseReactions = Array.AsReadOnly(new IImpactReaction[]
            {
                BaseEffectsReaction.ForApply(this), BaseEffectsReaction.ForRemove(this), new ValidatorReaction(this)
            });
            ReactionList.AddRange(BaseReactions);
        }

        /// <summary>Параметры в порядке карты</summary>
        public IReadOnlyList<Parameter> Parameters => _parameters;

        /// <summary>Ключи индивидуальных счётчиков пешки — в наборе счётчиков каждого действия вместе с ключами основы</summary>
        public IReadOnlyList<string> CounterKeys { get; }

        /// <summary>
        /// Набор носителей в порядке подключения — записи (носитель, статус) только для чтения; меняет только контроллер
        /// пешки
        /// </summary>
        /// <remarks>
        /// Живое представление, не снимок: состав записей меняется и посреди кадра — <c>AttachCarrier</c> добавляет
        /// призрака, <c>RejectGhost</c> убирает его, в том числе из логики и из синхронного кода под ней (подписчики
        /// фактов и событий). Логика, перебирающая набор и вызывающая под перебором команды пешки или запись факта,
        /// перебирает копию (<c>new List&lt;CarrierEntry&gt;(pawn.Carriers)</c>): изменение набора под перебором —
        /// исключение перечислителя, и расчёт уходит в сбой. Членство действующих и отключённых посреди кадра не меняется.
        /// </remarks>
        public IReadOnlyList<CarrierEntry> Carriers { get; }

        /// <summary>
        /// Набор <see cref="Carriers"/> или статус одного из носителей изменился. Приходит при завершении корня, один раз на
        /// пешку, сколько бы изменений ни было; носитель, отменённый до завершения корня, тоже даёт событие
        /// </summary>
        /// <remarks>
        /// Приходит вне логик. Заполнение вне расчёта (<c>FillCarrier</c>) само события не поднимает — о нём сообщит
        /// ближайший корень: начальный набор подписчик читает сам. О собственных полях носителя (заряды, длительность) не
        /// сообщает. Исключение подписчика срывает завершение корня, как и у подписчиков самого корня.
        /// </remarks>
        public event Action<BasePawn> OnCarriersChanged;

        /// <summary>Разослать <see cref="OnCarriersChanged"/></summary>
        internal void CallOnCarriersChanged() => OnCarriersChanged?.Invoke(this);

        /// <summary>Записи набора носителей; меняет только контроллер пешки</summary>
        internal List<CarrierEntry> CarrierEntries { get; } = new();

        /// <summary>Наборы счётчиков идущих действий; подключает и снимает только действие</summary>
        internal List<PawnActionCounters> CounterSets { get; } = new();

        /// <summary>Поля параметров в порядке карты — неизменная часть списка полей</summary>
        internal IReadOnlyList<ImpactField> ParameterFields { get; }

        /// <summary>
        /// Поля для ImpactWave: параметры, поля носителей набора, поля наборов счётчиков. Заменяет целиком только
        /// контроллер пешки, вне кадра
        /// </summary>
        internal ImpactField[] FieldArray { get; set; }

        /// <summary>
        /// Реакции для ImpactWave; при создании — реакции основы, дальше перестраивает только контроллер списка реакций
        /// пешки, вне корня
        /// </summary>
        internal List<IImpactReaction> ReactionList { get; } = new();

        /// <summary>
        /// Реакции основы пешки — эффекты наложения, эффекты снятия и валидатор; всегда в конце списка реакций
        /// </summary>
        internal IReadOnlyList<IImpactReaction> BaseReactions { get; }

        /// <summary>Постоянная капсула пешки; назначается при создании</summary>
        internal IImpactCapsule CapsuleSlot { get; }

        /// <summary>Параметр по ключу (порядково)</summary>
        /// <param name="key">Ключ</param>
        /// <exception cref="KeyNotFoundException">Параметра нет в карте</exception>
        public Parameter GetParameter(string key) =>
            _byKey.TryGetValue(key, out var parameter)
                ? parameter
                : throw new KeyNotFoundException($"Параметра «{key}» нет в карте пешки.");

        /// <summary>Параметр по ключу, если есть</summary>
        /// <param name="key">Ключ</param>
        /// <param name="parameter">Параметр или null</param>
        public bool TryGetParameter(string key, out Parameter parameter) => _byKey.TryGetValue(key, out parameter);

        IReadOnlyList<ImpactField> IImpactParticipant.Fields => FieldArray;

        IReadOnlyList<IImpactReaction> IImpactParticipant.Reactions => ReactionList;

        IImpactCapsule IImpactSource.Capsule => CapsuleSlot;
    }
}
