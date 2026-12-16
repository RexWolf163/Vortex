using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Sdk.Choreography.Links;
using Vortex.Unity.ConditionsLogic.Model;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.Choreography.Conditions
{
    /// <summary>
    /// Условие «с момента подписки получено событие шины хореографа с ключом <see cref="key"/>».
    /// Признак сбрасывается при каждом <see cref="InitListeners"/>.
    /// </summary>
    /// <remarks>
    /// Никого не будит: признак ставится по событию, перепроверку делает владелец условия. Осмысленно только в группах
    /// с подпиской (<c>InitListeners</c>); в разовой группе подписки нет — <see cref="Check"/> всегда <c>false</c>.
    /// Хореограф — прямая ссылка или запасное <see cref="IDataStorage"/> (перепривязка по <c>OnUpdateLink</c>).
    /// </remarks>
    [Serializable]
    public sealed class ChoreographyEventCondition : UnityConditionLogic
    {
        [SerializeField, Tooltip("Хореограф. Не задан — берётся из хранилища.")]
        [InfoBox("Истинно, если с момента подписки (InitListeners) пришло событие с ключом. Никого не будит; в разовой " +
                 "группе без подписки всегда ложно.")]
        private Choreographer choreographer;

        [SerializeField, ClassFilter(typeof(IDataStorage))]
        [Tooltip("Запасное хранилище, отдающее хореографа (IChoreographer).")]
        private MonoBehaviour storage;

        [SerializeField, ValueDropdown("GetKeyItems"), Tooltip("Ключ события из белого списка хореографа.")]
        private string key;

        /// <summary>Событие получено с момента подписки.</summary>
        private bool _received;

        private ChoreographySourceLink _link;

        /// <inheritdoc />
        public override bool Check() => _received;

        /// <inheritdoc />
        public override void InitListeners()
        {
            DisposeListeners();
            _received = false;
            _link ??= new ChoreographySourceLink(OnChoreographyEvent);
            _link.Open(choreographer, storage);
        }

        /// <inheritdoc />
        public override void DisposeListeners() => _link?.Close();

        private void OnChoreographyEvent(string eventKey)
        {
            if (!_link.IsSubscribed || !string.Equals(eventKey, key, StringComparison.Ordinal))
                return;
            _received = true;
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
