using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Unity.DatabaseSystem.Presets;

namespace Vortex.BattleSystem.Traits.Presets
{
    /// <summary>
    /// Пресет черты в Database: слот-список поведения, слот-список реакций и объявления полей. Рабочую копию
    /// (<typeparamref name="T"/>) база строит переносом одноимённых публичных свойств.
    /// </summary>
    /// <typeparam name="T">Описание черты — рабочая копия</typeparam>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Контракт переноса: имена и типы публичных свойств пресета и записи совпадают и меняются только вместе; других
    /// публичных свойств у пресета нет, и они не совпадают (без учёта регистра) с унаследованными
    /// <c>GuidPreset</c>, <c>Name</c>, <c>Description</c>, <c>Icon</c>, <c>RecordType</c>. Свойства отдают сами поля —
    /// перенос копирует их глубоко.</item>
    /// <item>Имена сериализуемых полей — формат данных пресетов: не переименовывать.</item>
    /// <item>Запись — только одиночная (Singleton). Пресет держит логики как данные и не вызывает их.</item>
    /// </list>
    /// </remarks>
    public abstract partial class TraitPreset<T> : RecordPreset<T> where T : TraitDefinition, new()
    {
        [SerializeField, Tooltip("Поведение черты: логики основы по видам обращения и логики-модификаторы.")]
        private SlotList behaviour = new();

        [SerializeField, Tooltip("Реакции черты — только реакции черты (виды кадра — в каждой реакции).")]
        private SlotList reactions = new();

        [SerializeField, Tooltip("Объявления управляемых полей черты: ключ и стартовое значение.")]
        private FieldDeclaration[] fieldDeclarations = new FieldDeclaration[0];

        /// <summary>Слот-список поведения</summary>
        public SlotList Behaviour => behaviour;

        /// <summary>Слот-список реакций</summary>
        public SlotList Reactions => reactions;

        /// <summary>Объявления управляемых полей</summary>
        public IReadOnlyList<FieldDeclaration> FieldDeclarations => fieldDeclarations;
    }
}
