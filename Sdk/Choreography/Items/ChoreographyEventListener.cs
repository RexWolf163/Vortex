using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Sdk.Choreography.Links;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.Choreography.Items
{
    /// <summary>
    /// Потребитель шины хореографа в состоянии свитчера: событие с ключом <see cref="key"/> вызывает
    /// <see cref="onEvent"/>. Слушает от <c>Set</c> до <c>DefaultState</c> (после него событий нет — Inv-7).
    /// </summary>
    /// <remarks>
    /// Хореограф — прямая ссылка или запасное <see cref="IDataStorage"/> (перепривязка по <c>OnUpdateLink</c>).
    /// Рассылка шины идёт по снимку: событие после <c>DefaultState</c> отсеивается признаком активности.
    /// Выпадашка ключей работает только при прямой ссылке на хореографа. Вне Play Mode <c>Set</c> ничего не делает.
    /// </remarks>
    [Serializable]
    public sealed class ChoreographyEventListener : StateItem
    {
        [SerializeField, Tooltip("Хореограф. Не задан — берётся из хранилища.")]
        private Choreographer choreographer;

        [SerializeField, ClassFilter(typeof(IDataStorage))]
        [Tooltip("Запасное хранилище, отдающее хореографа (IChoreographer).")]
        private MonoBehaviour storage;

        [SerializeField, ValueDropdown("GetKeyItems"), Tooltip("Ключ события из белого списка хореографа.")]
        private string key;

        [SerializeField, Tooltip("Вызывается по событию с этим ключом, пока состояние включено.")]
        private UnityEvent onEvent = new();

        /// <summary>Состояние включено: между <c>Set</c> и <c>DefaultState</c>.</summary>
        private bool _active;

        private ChoreographySourceLink _link;

        /// <inheritdoc />
        public override void Set()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                return;
#endif
            if (choreographer == null && storage == null)
            {
                Log.Print(LogLevel.Error, "[Choreography] listener: не задан ни хореограф, ни хранилище.", null);
                return;
            }

            _active = true;
            _link ??= new ChoreographySourceLink(OnChoreographyEvent);
            _link.Open(choreographer, storage);
        }

        /// <inheritdoc />
        public override void DefaultState() => Release();

        /// <inheritdoc />
        public override void Dispose()
        {
            Release();
            base.Dispose();
        }

        private void Release()
        {
            _active = false;
            _link?.Close();
        }

        private void OnChoreographyEvent(string eventKey)
        {
            if (!_active || !_link.IsSubscribed || !string.Equals(eventKey, key, StringComparison.Ordinal))
                return;
            onEvent.Invoke();
        }

#if UNITY_EDITOR
        /// <summary>Прямая ссылка на хореографа — для самопроверки хореографа.</summary>
        internal Choreographer EditorChoreographer => choreographer;

        /// <summary>Ключ события — для самопроверки хореографа.</summary>
        internal string EditorKey => key;

        private IEnumerable<string> GetKeyItems() =>
            choreographer != null ? choreographer.GetEventKeys() : new string[0];

        /// <inheritdoc />
        public override string DropDownItemName => "Choreography Event Listener";

        /// <inheritdoc />
        public override string DropDownGroupName => "Choreography";

        /// <inheritdoc />
        public override StateItem Clone() => new ChoreographyEventListener
        {
            choreographer = choreographer,
            storage = storage,
            key = key,
            onEvent = onEvent
        };

        /// <inheritdoc />
        public override bool IsValid() =>
            (choreographer != null || storage != null) && !string.IsNullOrEmpty(key);
#endif
    }
}
