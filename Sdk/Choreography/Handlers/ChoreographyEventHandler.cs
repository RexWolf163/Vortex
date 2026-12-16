using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Links;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Потребитель шины хореографа на отдельном слое: событие с ключом <see cref="key"/> вызывает
    /// <see cref="onEvent"/>. Слушает с <c>OnEnable</c> до <c>OnDisable</c>.
    /// </summary>
    /// <remarks>
    /// Хореограф — прямая ссылка или запасное <see cref="IDataStorage"/> (перепривязка по <c>OnUpdateLink</c>).
    /// Рассылка шины идёт по снимку: событие после выключения отсеивается проверкой <c>isActiveAndEnabled</c>.
    /// Выпадашка ключей работает только при прямой ссылке на хореографа.
    /// </remarks>
    public class ChoreographyEventHandler : MonoBehaviour
    {
        [SerializeField, Tooltip("Хореограф. Не задан — берётся из хранилища.")]
        private Choreographer choreographer;

        [SerializeField, ClassFilter(typeof(IDataStorage))]
        [Tooltip("Запасное хранилище, отдающее хореографа (IChoreographer).")]
        private MonoBehaviour storage;

        [SerializeField, ValueDropdown("GetKeyItems"), Tooltip("Ключ события из белого списка хореографа.")]
        private string key;

        [SerializeField, Tooltip("Вызывается по событию с этим ключом.")]
        private UnityEvent onEvent = new();

        private ChoreographySourceLink _link;

        private void OnEnable()
        {
            if (choreographer == null && storage == null)
            {
                Log.Print(LogLevel.Error, $"[Choreography] «{name}»: не задан ни хореограф, ни хранилище.", this);
                return;
            }

            _link ??= new ChoreographySourceLink(OnChoreographyEvent);
            _link.Open(choreographer, storage);
        }

        private void OnDisable() => _link?.Close();

        private void OnChoreographyEvent(string eventKey)
        {
            if (!isActiveAndEnabled || !string.Equals(eventKey, key, StringComparison.Ordinal))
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
#endif
    }
}
