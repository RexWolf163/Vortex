using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.SettingsSystem.Bus;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.Sdk.UIs.SaveLoad
{
    /// <summary>
    /// Автосейвы: пишет запрошенный сейв (<see cref="GameController.OnRequestedSave"/>) отдельным сейвом типа
    /// <see cref="SavingSystemConstants.AutoName"/> и держит число автосейвов в пределах настройки
    /// (<c>SaveSettings</c>, группа «Автосейвы»). Ручные сейвы не затрагивает.
    /// </summary>
    public static class AutoSaveWriter
    {
        /// <summary>Идущая чистка: новая прерывает прежнюю, иначе обе удаляли бы одни и те же сейвы</summary>
        private static CancellationTokenSource _trimSource;

        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            GameController.OnRequestedSave -= Write;
            GameController.OnRequestedSave += Write;
            SaveController.OnSaved -= Trim;
            SaveController.OnSaved += Trim;
        }

        private static void Write() => WriteAsync().Forget(Debug.LogException);

        private static async UniTask WriteAsync()
        {
            var name = $"{SavingSystemConstants.AutoName}_{SaveController.GetNumberLastSave() + 1}";
            var guid = await SaveKindController.Save(SavingSystemConstants.AutoName, name);
            if (guid == null)
                Debug.LogError($"[AutoSaveWriter] Автосейв «{name}» не записан.");
        }

        /// <summary>
        /// После удачной записи автосейва — удалить самые старые сверх лимита. Только что записанный не удаляется,
        /// даже если часы перевели назад и по дате он старше прочих. Сводки читаются порциями по кадрам.
        /// </summary>
        private static void Trim(string savedGuid)
        {
            var settings = Settings.Data();
            if (!settings.LimitAutoSaves)
                return;

            var isAutoSave = SaveController.TryGetSummary(savedGuid, out var saved) && IsAutoSave(saved);
            SaveController.ReleaseSummaries();
            if (!isAutoSave)
                return;

            _trimSource?.Cancel();
            _trimSource?.Dispose();
            _trimSource = new CancellationTokenSource();
            TrimAsync(savedGuid, settings.AutoSavesCount, _trimSource.Token).Forget(Debug.LogException);
        }

        private static async UniTask TrimAsync(string savedGuid, int limit, CancellationToken token)
        {
            Dictionary<string, SaveSummary> index;
            try
            {
                index = await SaveSummaryReader.ReadAll(token);
            }
            catch (OperationCanceledException)
            {
                // Начата следующая чистка: сводки отпустит она
                return;
            }

            SaveController.ReleaseSummaries();

            var others = new List<KeyValuePair<string, SaveSummary>>();
            foreach (var pair in index)
                if (pair.Key != savedGuid && IsAutoSave(pair.Value))
                    others.Add(pair);

            others.Sort((a, b) => a.Value.Date.CompareTo(b.Value.Date));
            var excess = others.Count + 1 - limit;
            for (var i = 0; i < excess; i++)
                SaveController.Remove(others[i].Key).Forget(Debug.LogException);
        }

        private static bool IsAutoSave(SaveSummary summary) =>
            SavingSystemConstants.AutoName.Equals(SaveKindController.GetKind(summary));
    }
}
