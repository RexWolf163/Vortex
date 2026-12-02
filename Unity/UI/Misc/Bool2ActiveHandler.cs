using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Unity.UI.Misc
{
    /// <summary>
    /// Включает и выключает слой по значению <see cref="BoolData"/> из связанного <see cref="IDataStorage"/>:
    /// <c>true</c> — слой включён, <c>false</c> — выключен. Потребитель — переподключается по <c>OnUpdateLink</c>,
    /// реагирует на обновление значения.
    /// </summary>
    /// <remarks>
    /// Слой — отдельный объект: сам хэндлер и его предки не допускаются (выключив себя, хэндлер не включится
    /// обратно). Пока данных нет, слой остаётся как есть.
    /// </remarks>
    public class Bool2ActiveHandler : MonoBehaviour
    {
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour storage;

        [SerializeField, Tooltip("Слой, который включается и выключается. Не сам объект хэндлера и не его предок.")]
        private GameObject layer;

        private IDataStorage _source;
        private BoolData _data;

        private void OnEnable()
        {
            if (layer == null)
            {
                Debug.LogError($"[Bool2ActiveHandler] No layer selected for {name}", this);
                return;
            }

            if (transform.IsChildOf(layer.transform))
            {
                Debug.LogError($"[Bool2ActiveHandler] Layer of {name} is the handler itself or its parent", this);
                return;
            }

            _source ??= storage as IDataStorage;
            if (_source == null)
            {
                Debug.LogError($"[Bool2ActiveHandler] No IDataStorage selected for {name}", this);
                return;
            }

            _source.OnUpdateLink += Relink;
            Relink();
        }

        private void OnDisable()
        {
            if (_source != null)
                _source.OnUpdateLink -= Relink;
            Unsubscribe();
        }

        private void Relink()
        {
            var data = _source.GetData<BoolData>();
            if (data == _data) return;

            Unsubscribe();
            _data = data;
            if (_data == null) return;

            _data.OnUpdateData += Apply;
            Apply();
        }

        private void Unsubscribe()
        {
            if (_data == null) return;
            _data.OnUpdateData -= Apply;
            _data = null;
        }

        private void Apply() => layer.SetActive(_data.Value);
    }
}
