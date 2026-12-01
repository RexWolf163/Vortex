#if USING_VORTEX_RESOURCE_SYNC
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.CoreAssetsSystem;
using Vortex.Unity.ResourceSyncSystem.Providers;
#if UNITY_EDITOR
using System;
using UnityEditor;
using Vortex.Unity.ResourceSyncSystem.Controllers;
using Vortex.Unity.ResourceSyncSystem.Editor;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Unity.ResourceSyncSystem.Presets
{
    /// <summary>
    /// Ассет настроек пакета, один на проект: список провайдеров и предел длины записи в символах
    /// (0 — без предела). В рантайме не меняется. В редакторе показывает ошибки общей проверки пакета плашкой
    /// над списком провайдеров.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="ICoreAsset"/>: создаётся редактором в <c>Assets/Resources/Settings/</c> при авторежиме создания
    /// ассетов, иначе — меню «Tools/Vortex/Debug/Check Core Assets». Два ассета и больше — fast-fail загрузчика.
    /// Ядру пакета не виден: провайдеры ему передаёт самозапуск.
    /// </para>
    /// <para>
    /// Правил проверки здесь нет: плашка вызывает общую проверку пакета (та же — при запуске). Элемент списка может быть <c>null</c>
    /// (пустой или с потерянным типом). Имена полей <c>providers</c>, <c>maxEntryLength</c> — формат ассета.
    /// При выключенном пакете ассет остаётся без скрипта; данные на диске сохраняются.
    /// </para>
    /// </remarks>
    public sealed class ResourceSyncSettings : ScriptableObject, ICoreAsset
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeReference, HideReferenceObjectPicker]
        [InfoBox("$ProviderErrors", InfoMessageType.Error, "HasProviderErrors")]
        [Tooltip("Провайдеры обновления ресурсов: по одному на запись кэша.")]
        private ResourceProvider[] providers = new ResourceProvider[0];

        [SerializeField, Min(0)]
        [Tooltip("Предел длины записи в символах. 0 — без предела.")]
        private int maxEntryLength;

        /// <summary>Провайдеры в порядке ассета; элементы могут быть <c>null</c>.</summary>
        public IReadOnlyList<ResourceProvider> Providers => providers;

        /// <summary>Предел длины записи в символах; 0 — без предела.</summary>
        public int MaxEntryLength => maxEntryLength;

#if UNITY_EDITOR
        /// <summary>Состояние кэша ошибок плашки.</summary>
        private enum ErrorsState
        {
            /// <summary>Проверки ещё не было.</summary>
            NotChecked = 0,

            /// <summary>Проверено, ошибок нет.</summary>
            NoErrors = 1,

            /// <summary>Проверено, есть ошибки.</summary>
            HasErrors = 2
        }

        /// <summary>Не чаще одной проверки за этот интервал: Odin запрашивает плашку на каждом событии инспектора.</summary>
        private const double ErrorsCheckIntervalSeconds = 1.0;

        [NonSerialized] private ErrorsState _errorsState = ErrorsState.NotChecked;

        // Текст ошибок последней проверки; null — ошибок нет
        [NonSerialized] private string _errors;

        // Время последней проверки (EditorApplication.timeSinceStartup)
        [NonSerialized] private double _errorsCheckTime;

        private bool HasProviderErrors()
        {
            RefreshErrors();
            return _errorsState == ErrorsState.HasErrors;
        }

        private string ProviderErrors()
        {
            RefreshErrors();
            return _errors;
        }

        // Ленивая проверка: первая — сразу, дальше — не чаще раза в интервал
        private void RefreshErrors()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_errorsState != ErrorsState.NotChecked && now - _errorsCheckTime < ErrorsCheckIntervalSeconds)
                return;

            _errors = CollectProviderErrors();
            _errorsState = _errors == null ? ErrorsState.NoErrors : ErrorsState.HasErrors;
            _errorsCheckTime = now;
        }

        // Ошибки для плашки; null — ошибок нет. Число ассетов — только у действующего ассета (вариант в Editor-папке
        // строки о числе не получает); ошибки содержимого — у любого.
        private string CollectProviderErrors()
        {
            var errors = new List<string>();
            var countError = ActiveCountError();
            if (countError != null)
                errors.Add(countError);

            errors.AddRange(ResourceSyncSettingsController.CollectErrors(this));
            return errors.Count == 0 ? null : string.Join("\n", errors);
        }

        // Ошибка числа ассетов — только у действующего ассета; null — ошибки нет
        private string ActiveCountError()
        {
            var paths = ResourceSyncSettingsFinder.ActivePaths();
            if (paths.Count <= 1)
                return null;

            var path = AssetDatabase.GetAssetPath(this);
            foreach (var active in paths)
                if (active == path)
                    return ResourceSyncSettingsController.CountError(paths);
            return null;
        }

        /// <summary>
        /// Самопроверка для Data Tests: те же правила, что у плашки, без кеша. Пустой хост не входит — его ловит
        /// Network Hosts.
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            var countError = ActiveCountError();
            if (countError != null)
                issues.Add(new SelfCheckIssue(null, SelfCheckIssueKind.Error, countError));

            foreach (var error in ResourceSyncSettingsController.CollectErrors(this, checkHosts: false))
                issues.Add(new SelfCheckIssue(nameof(providers), SelfCheckIssueKind.Error, error));
            return issues;
        }
#endif
    }
}
#endif
