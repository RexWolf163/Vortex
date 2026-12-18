using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Sdk.BannersSystem.Bus;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Sdk.BannersSystem.Presets;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Оркестратор синхронизации манифеста баннеров за сеанс: решение «синхронизации нет», сверка нового манифеста
    /// со скачанными файлами, цикл докачки недостающих, подтверждение нового манифеста.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Состояние сеанса — поля экземпляра; самозапуск создаёт новый экземпляр на каждый вход в игру, шина
    /// обнуляет ссылку на прежний.</item>
    /// <item>Разбор манифеста — <see cref="BannerManifest"/>, один раз на строку нового манифеста (кэш сверяется со
    /// строкой модуля); правка модуля сохранения —
    /// <see cref="BannersSyncDataController"/> (фиксация — только при изменении); прогресс и завершение — шина.</item>
    /// <item>Во время цикла итоги манифеста пропускаются: новый манифест принимается только вне цикла.</item>
    /// <item>Завершение ожидания (<see cref="BannersBus.CompleteSync"/>) — последним действием шага, при любом
    /// исходе, в том числе при исключении: иначе загрузчик, ждущий синхронизацию, повиснет.</item>
    /// <item>Синхронно, главный поток.</item>
    /// </list>
    /// </remarks>
    internal sealed class BannerSyncController : IBannerSyncController
    {
        private const string LogTag = "[Banners]";

        private readonly HashSet<string> _waiting = new(StringComparer.Ordinal);

        // Разобранный новый манифест; действителен, пока его строка совпадает со строкой модуля (иначе — разбор заново)
        private BannerManifest _pending;

        private string _manifestKey;
        private string _fileKey;
        private bool _listening;
        private bool _cycle;

        /// <inheritdoc />
        public bool Start(BannerSetPreset preset)
        {
            try
            {
                return TryStart(preset);
            }
            catch (Exception exception)
            {
                Debug.LogError($"{LogTag} запуск синхронизации манифеста не удался: {exception}");
                _listening = false;
                BannersBus.CompleteSync();
                return false;
            }
        }

        // Решение «синхронизации нет» или запоминание ключей и начало слушания итогов
        private bool TryStart(BannerSetPreset preset)
        {
#if !USING_VORTEX_RESOURCE_SYNC
            BannersBus.CompleteSync();
            return false;
#else
            if (string.IsNullOrEmpty(preset.ResourceKey))
            {
                BannersBus.CompleteSync();
                return false;
            }

            if (preset.IsFileKeyMissing)
            {
                Debug.LogError($"{LogTag} ключ провайдера файлов не задан при заданном ключе записи " +
                               $"«{preset.ResourceKey}» — синхронизация манифеста выключена.", preset);
                BannersBus.CompleteSync();
                return false;
            }

            _manifestKey = preset.ResourceKey;
            _fileKey = preset.FileResourceKey;
            _listening = true;
            return true;
#endif
        }

        /// <inheritdoc />
        public void HandleResult(BannerSetPreset preset, ResourceResult result)
        {
            if (!_listening)
                return;

            try
            {
                if (string.Equals(result.Key, _manifestKey, StringComparison.Ordinal))
                {
                    if (!_cycle)
                        OnManifest(result);
                }
                else if (_cycle && string.Equals(result.Key, _fileKey, StringComparison.Ordinal) &&
                         result.Data != null && _waiting.Remove(result.Data))
                {
                    OnFile(result);
                }
            }
            catch (Exception exception)
            {
                Debug.LogError($"{LogTag} сбой синхронизации манифеста: {exception}");
                _cycle = false;
                _waiting.Clear();
                _pending = null;
                BannersBus.CompleteSync();
            }
        }

        // Итог манифеста вне цикла: годный — новый манифест; затем сверка (и при неудаче — докачка прежнего нового)
        private void OnManifest(ResourceResult result)
        {
            var data = BannersSyncDataController.Data;
            if (result.Value != null)
            {
                if (BannerManifest.TryParse(result.Value, out var manifest, out var error))
                {
                    if (data.SetPending(manifest.Source, manifest.FileKeys))
                    {
                        _pending = manifest;
                        BannersSyncDataController.CommitSafe();
                    }
                }
                else
                {
                    Debug.LogError($"{LogTag} манифест «{_manifestKey}» отвергнут: {error}.");
                }
            }

            Reconcile(data);
        }

        // Сверка нового манифеста со скачанными файлами: всё есть — подтвердить, иначе — цикл докачки
        private void Reconcile(BannersSyncData data)
        {
            if (string.IsNullOrEmpty(data.Pending))
            {
                BannersBus.CompleteSync();
                return;
            }

            if (!TryGetPending(data, out var manifest, out var error))
            {
                Debug.LogError($"{LogTag} сохранённый новый манифест не разбирается: {error}.");
                BannersBus.CompleteSync();
                return;
            }

            var missing = CollectMissing(data, manifest);
            if (missing.Count == 0)
            {
                Confirm(data, manifest);
                BannersBus.CompleteSync();
                return;
            }

            BannersBus.BeginSyncProgress(missing.Count);
            _cycle = true;
            _waiting.Clear();
            foreach (var key in missing)
                _waiting.Add(key);

            foreach (var key in missing)
            {
                try
                {
                    ResourceSync.Request(_fileKey, key);
                }
                catch (Exception exception)
                {
                    Debug.LogError($"{LogTag} запрос файла «{key}» не отправлен: {exception}");
                    _waiting.Remove(key);
                    BannersBus.StepSyncProgress();
                }
            }

            if (_waiting.Count == 0)
                EndCycle(data);
        }

        // Итог файла из ожидающих: шаг прогресса; удача — ссылка в файлы нового манифеста
        private void OnFile(ResourceResult result)
        {
            BannersBus.StepSyncProgress();
            var data = BannersSyncDataController.Data;
            if (!string.IsNullOrEmpty(result.Value) && data.SetPendingFile(result.Data, result.Value))
                BannersSyncDataController.CommitSafe();

            if (_waiting.Count == 0)
                EndCycle(data);
        }

        // Конец цикла: все файлы нового манифеста есть — подтвердить; иначе новый манифест ждёт следующего итога
        private void EndCycle(BannersSyncData data)
        {
            _cycle = false;
            if (TryGetPending(data, out var manifest, out _) && CollectMissing(data, manifest).Count == 0)
                Confirm(data, manifest);

            BannersBus.CompleteSync();
        }

        // Разобранный новый манифест модуля: из кэша, если строка та же, иначе разбор один раз
        private bool TryGetPending(BannersSyncData data, out BannerManifest manifest, out string error)
        {
            error = null;
            if (_pending == null || !string.Equals(_pending.Source, data.Pending, StringComparison.Ordinal))
                BannerManifest.TryParse(data.Pending, out _pending, out error);
            manifest = _pending;
            return manifest != null;
        }

        // Ключи файлов нового манифеста, ссылок на которые в модуле нет
        private static List<string> CollectMissing(BannersSyncData data, BannerManifest manifest)
        {
            var missing = new List<string>();
            foreach (var key in manifest.FileKeys)
                if (!data.TryGetFileLink(key, out _))
                    missing.Add(key);
            return missing;
        }

        // Подтверждение: разрешённая строка из ссылок на файлы, затем перенос в подтверждённый одной фиксацией
        private void Confirm(BannersSyncData data, BannerManifest manifest)
        {
            if (!manifest.TryResolve(key => data.TryGetFileLink(key, out var link) ? link : null, out var resolved,
                    out var error))
            {
                Debug.LogError($"{LogTag} новый манифест не разрешён: {error}.");
                return;
            }

            if (data.SetConfirmed(resolved, manifest.FileKeys))
            {
                _pending = null;
                BannersSyncDataController.CommitSafe();
            }
        }
    }
}
