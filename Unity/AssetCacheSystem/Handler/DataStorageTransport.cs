using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Vortex.Unity.AssetCacheSystem.Attributes;
using Vortex.Unity.AssetCacheSystem.Bus;
using Vortex.Unity.UI.Misc;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Unity.AssetCacheSystem.Handler
{
    /// <summary>
    /// Этот наследник от DataStorage предназначен для отключения/подключения GameObject массива
    /// и связывание его данных с общим контекстом сцены через передачу содержимого DayaStorage контейнера
    /// </summary>
    public class DataStorageTransport : DataStorage
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [InfoBox(
            "Этот наследник от DataStorage предназначен для отключения/подключения GameObject массива и связывание его данных с общим контекстом сцены через передачу содержимого DayaStorage контейнера",
            InfoMessageType.Warning)]
        [InfoBox("Слой содержит детей!\nЭто не является нормальной конфигурацией!", InfoMessageType.Error, "HasChilds")]
        [SerializeField]
        private AssetReferenceGameObject prefabReference;

        [SerializeField, InfoBox("Опционально. Если не выставлено, работает со своим Transform")]
        private Transform targetForInstance;

        [SerializeField, AssetCacheGroup, Tooltip("Группа кэша. Пусто — дефолтная группа.")]
        private string cacheGroup;

        private GameObject _instance;

        private CancellationTokenSource _cts;

        private DataStorage _storage;

        private void Awake()
        {
            if (targetForInstance == null)
                targetForInstance = transform;
        }

        protected override void OnEnable() => Load().Forget(Debug.LogException);

        protected override void OnDisable()
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
            _storage = null;
            Destroy(_instance);
            AssetCache.Release(this, cacheGroup);
            base.OnDisable();
        }

        private async UniTask Load()
        {
            try
            {
                _cts = new CancellationTokenSource();
                var go = await AssetCache.Load<GameObject>(this, prefabReference, _cts.Token, cacheGroup);
                _instance = Instantiate(go, targetForInstance);
                if (Data.Count == 0)
                    return;
                _storage = _instance.GetComponent<DataStorage>();
                _storage?.SetData(Data.ToArray());
            }
            catch (OperationCanceledException)
            {
                /*Игнорим прерывание*/
            }
        }

#if UNITY_EDITOR

        private Transform GetTarget()
        {
            var target = targetForInstance;
            if (targetForInstance == null)
                target = transform;
            return target;
        }

        [HorizontalGroup, Button]
        private void Connect()
        {
            var go = prefabReference.editorAsset;
            _instance = Instantiate(go, GetTarget());
            _instance.GetComponent<DataStorage>();
        }

        [HorizontalGroup, Button]
        private void Disconnect()
        {
            var target = GetTarget();

            var childrensCount = target.childCount;
            for (var i = childrensCount - 1; i >= 0; i--)
            {
                var child = target.GetChild(i);
                DestroyImmediate(child.gameObject);
            }
        }

        private bool HasChilds() => GetTarget().childCount > 0;

        /// <summary>Самопроверка для Data Tests: слой загрузки должен быть пустым — контент приходит из префаба.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (HasChilds())
                issues.Add(new SelfCheckIssue(nameof(targetForInstance), SelfCheckIssueKind.Error,
                    $"Слой «{GetTarget().name}» содержит детей ({GetTarget().childCount}) — это не является " +
                    "нормальной конфигурацией: контент загружается из префаба."));
            return issues;
        }

#endif
    }
}