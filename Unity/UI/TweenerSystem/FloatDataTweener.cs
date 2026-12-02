using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Unity.UI.TweenerSystem
{
    /// <summary>
    /// Ставит собственный список логик в точку по значению <see cref="FloatData"/> (0…1) из связанного
    /// <see cref="IDataStorage"/>, без времени. Потребитель — переподключается по <c>OnUpdateLink</c>,
    /// реагирует на обновление значения.
    /// </summary>
    /// <remarks>
    /// Логики живут только здесь: <c>Forward</c>/<c>Back</c> к ним не применяются. Пока данных нет,
    /// логики остаются в последней точке. Логики не должны выключать (флагами выключения пресета) объект
    /// самого твинера или его предков: выключенный твинер отписывается и обратно его не включит.
    /// </remarks>
    public class FloatDataTweener : MonoBehaviour
    {
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour storage;

        [InfoBox("ВАЖНО! Логики не должны выключать объект самого твинера или его предков — " +
                 "выключенный твинер не включит его обратно.", InfoMessageType.Warning)]
        [SerializeReference]
        private TweenLogic[] tweeners = new TweenLogic[0];

        private IDataStorage _source;
        private FloatData _data;

        private void Awake()
        {
            foreach (var tweener in tweeners)
                tweener.Init();
        }

        private void OnEnable()
        {
            _source ??= storage as IDataStorage;
            if (_source == null)
            {
                Debug.LogError($"[FloatDataTweener] No IDataStorage selected for {name}", this);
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

        private void OnDestroy()
        {
            foreach (var tweener in tweeners)
                tweener.DeInit();
        }

        private void Relink()
        {
            var data = _source.GetData<FloatData>();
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

        private void Apply()
        {
            // Значение берётся до цикла: логика может выключить объект твинера, и его OnDisable обнулит _data.
            var value = _data.Value;
            foreach (var tweener in tweeners)
                tweener.SetProgress(value);
        }
    }
}
