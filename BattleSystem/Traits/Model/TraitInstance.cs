using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Экземпляр черты на пешке: id, описание (одиночная запись), владелец и управляемые поля по ключам объявлений.
    /// Для основы — носитель логик и источник модификаторов (явные реализации), для стратегий, логик и потребителей —
    /// чтение черты: открыты только id экземпляра, id пресета, владелец и значение поля по ключу.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Создаёт только пакет (конструктор internal); наследников нет. Описание, поля и запись значений закрыты —
    /// пресет читается по id из Database, статус — в наборе носителей пешки основы.</item>
    /// <item>Стратегии проверки и плана запуска и логики-модификаторы только читают: команды пешки владельца, запись в
    /// её параметры и в поля черты, сбор модификаторов им запрещены (контракт абстракций; повторный вход в сбор
    /// модификаторов отказывает весь сбор). Пешка отдаётся типом основы со всеми его членами — иного типа чтения пешки
    /// у основы нет; запрет держится на контракте, не на типе.</item>
    /// <item>После создания не меняется: значения полей меняет только ImpactWave, статус хранит набор носителей пешки
    /// основы, поля — одни и те же экземпляры всё время жизни.</item>
    /// <item>Основе отдаёт свои данные: поля; логики поведения по виду обращения в порядке слотов (на «наложение» первой —
    /// служебная логика стартовых значений полей); реакции — список реакций, затем у баффа список сверки, как есть,
    /// без отбора. Логик не вызывает.</item>
    /// <item>Сбор модификаторов передаёт контроллеру модификаторов пакета — экземпляр логик-модификаторов не опрашивает.</item>
    /// </list>
    /// </remarks>
    public sealed class TraitInstance : ILogicCarrier, IModifierSource
    {
        private readonly TraitField[] _fields;
        private readonly Dictionary<string, TraitField> _byKey;
        private readonly IReadOnlyList<ImpactField> _managedFields;

        /// <summary>Экземпляр черты; поля — новые, сразу с начальными значениями</summary>
        /// <param name="id">Id экземпляра</param>
        /// <param name="definition">Описание черты</param>
        /// <param name="owner">Пешка-владелец</param>
        /// <param name="values">Начальные значения ×100 по всем ключам объявлений; null — все нули</param>
        /// <exception cref="ArgumentException">Пустой id или повтор ключа объявления</exception>
        /// <exception cref="ArgumentNullException">Нет описания, владельца или объявлений в описании</exception>
        /// <exception cref="KeyNotFoundException">В переданных значениях нет ключа объявления</exception>
        internal TraitInstance(string id, TraitDefinition definition, BasePawn owner,
            IReadOnlyDictionary<string, long> values)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException("Пустой id экземпляра черты.", nameof(id));
            Id = id;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Owner = owner ?? throw new ArgumentNullException(nameof(owner));

            var declarations = definition.FieldDeclarations ??
                               throw new ArgumentNullException(nameof(definition), "Описание черты без объявлений полей.");
            _fields = new TraitField[declarations.Count];
            _byKey = new Dictionary<string, TraitField>(_fields.Length, StringComparer.Ordinal);
            var managed = new ImpactField[_fields.Length];
            for (var i = 0; i < _fields.Length; i++)
            {
                var declaration = declarations[i];
                var field = new TraitField(declaration, values == null ? 0 : values[declaration.Key]);
                _byKey.Add(field.Key, field);
                _fields[i] = field;
                managed[i] = field.Field;
            }

            _managedFields = Array.AsReadOnly(managed);
        }

        /// <summary>Id экземпляра черты; сохраняется при восстановлении</summary>
        public string Id { get; }

        /// <summary>Id пресета черты в Database</summary>
        public string PresetId => Definition.GuidPreset;

        /// <summary>Пешка-владелец; задаётся при создании и не меняется</summary>
        public BasePawn Owner { get; }

        /// <summary>Описание черты</summary>
        internal TraitDefinition Definition { get; }

        /// <summary>Поля черты в порядке объявлений</summary>
        internal IReadOnlyList<TraitField> Fields => _fields;

        /// <summary>Ключ объявлен у черты</summary>
        /// <param name="key">Ключ</param>
        internal bool HasField(string key) => _byKey.ContainsKey(key);

        /// <summary>Поле черты по ключу объявления</summary>
        /// <param name="key">Ключ объявления</param>
        /// <exception cref="KeyNotFoundException">Ключа нет среди объявлений</exception>
        internal TraitField GetTraitField(string key) =>
            _byKey.TryGetValue(key, out var field)
                ? field
                : throw new KeyNotFoundException($"У черты {this} нет поля «{key}».");

        /// <summary>
        /// Значение поля черты: в кадре логики — с накопителем кадра (с изменениями этого кадра); вне кадра — само
        /// значение (после восстановления из снимка — сразу восстановленное). Фиксированная точка ×100
        /// </summary>
        /// <param name="key">Ключ объявления поля</param>
        /// <exception cref="KeyNotFoundException">Ключа нет среди объявлений пресета черты</exception>
        public long GetValue(string key)
        {
            var field = GetTraitField(key).Field;
            return CallMetadataController.TryGetCurrentFrame(out _)
                ? field.Value + field.Accumulator
                : field.Value;
        }

        IReadOnlyList<ImpactField> ILogicCarrier.ManagedFields => _managedFields;

        void ILogicCarrier.CollectLogics(string callKind, List<SlotLogic> buffer)
        {
            if (string.Equals(callKind, CallKinds.Apply, StringComparison.Ordinal))
                buffer.Add(StartValuesLogic.Instance);

            foreach (var logic in Definition.Behaviour.Slots)
            {
                foreach (var kind in logic.AnsweredKinds)
                {
                    if (!string.Equals(kind, callKind, StringComparison.Ordinal))
                        continue;
                    buffer.Add(logic);
                    break;
                }
            }
        }

        void ILogicCarrier.CollectReactions(List<SlotLogic> buffer)
        {
            buffer.AddRange(Definition.Reactions.Slots);
            if (Definition is BuffDefinition buff)
                buffer.AddRange(buff.NewcomerCheck.Slots);
        }

        bool IModifierSource.CollectModifiers(string parameterKey, List<Modifier> buffer) =>
            TraitModifierController.Collect(this, parameterKey, buffer);

        /// <inheritdoc />
        public override string ToString() => $"черта {PresetId}/{Id}";
    }
}
