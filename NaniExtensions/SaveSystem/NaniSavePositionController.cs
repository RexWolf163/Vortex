using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.SaveSystem.Model;
using Vortex.NaniExtensions.Core;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Контроль сохранения позиции (2.2–2.3): на запросе сохранения — снимок позиции идущей цепочки; если позиции нет
    /// (точка сохранения неактивна, позицию не снять, сбой) — точка отката (корень, источник, переменные старта, без
    /// позиции): сейв идёт по-старому, но загрузка начнёт сцену с переменными её старта. На завершении — удаление
    /// сейва с позицией, если признак «сохранение с позицией допустимо» к этому моменту погас.
    /// </summary>
    /// <remarks>
    /// Ключ снимка (метаданные сейва <see cref="MetaKey"/>) живёт в памяти до завершения. При слиянии сохранений одного
    /// слота в сводку попадает ключ последнего запроса — ключи ранних снимаются, когда очередь сохранений пуста. Ключи
    /// на границе сессии не снимаются: выход в меню во время записи — это и есть «признак погас».
    /// </remarks>
    internal static class NaniSavePositionController
    {
        /// <summary>Ключ метаданных сейва со снимком позиции</summary>
        internal const string MetaKey = "NaniSavePosition";

        private static readonly HashSet<string> PendingKeys = new(StringComparer.Ordinal);

        /// <summary>Сейвы до начала записи: записанный — тот, которого среди них нет</summary>
        private static readonly HashSet<string> SavesBefore = new(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            SaveController.OnSaveRequest -= OnSaveRequest;
            SaveController.OnSaveStart -= OnSaveStart;
            SaveController.OnSaveComplete -= OnSaveComplete;
            SaveController.OnSaveRequest += OnSaveRequest;
            SaveController.OnSaveStart += OnSaveStart;
            SaveController.OnSaveComplete += OnSaveComplete;
        }

        private static void OnSaveStart()
        {
            SavesBefore.Clear();
            SavesBefore.UnionWith(SaveController.GetIndex(true).Keys);
        }

        private static void OnSaveRequest()
        {
            var snapshot = GameController.Get<NaniSaveSnapshotData>();
            // Первым — стереть: сбой снятия не должен оставить в новом сейве снимок прошлого запроса
            snapshot.Erase();
            if (!NaniWrapper.TryGetResumableChain(out var root, out var guid, out var ordinal, out var startVariables))
                return;

            // Без позиции — точка отката: корень, источник и переменные старта цепочки (загрузка — сцена с начала с ними,
            // а не с текущими переменными середины сцены)
            void WriteRollbackPoint() =>
                snapshot.Write(sourceQuestGuid: guid, sourceWaitStopOrdinal: ordinal, scriptPath: string.Empty,
                    anchorKey: string.Empty, anchorIsSaveMeta: false, lineIndex: -1,
                    visibleChoiceIds: new string[0], pickedChoices: new NaniSavePickedChoice[0],
                    gosubReturns: new NaniSaveGosubReturn[0], sceneStateJson: string.Empty,
                    startVariables: startVariables, chainRootScript: root);

            if (!NaniWrapper.SavePositionAllowed)
            {
                Debug.LogWarning($"[NaniSavePosition] Сохранение без позиции: точка сохранения неактивна (цепочка «{root}»).");
                WriteRollbackPoint();
                return;
            }

            if (!string.IsNullOrEmpty(guid) && ordinal < 0)
            {
                Debug.LogError($"[NaniSavePosition] Сохранение без позиции: у квеста {guid} нет WaitStopNaniScript, ловящей «{root}».");
                WriteRollbackPoint();
                return;
            }

            try
            {
                if (!NaniSavePositionCapture.TryCapture(out var captured, out var error))
                {
                    Debug.LogError($"[NaniSavePosition] Сохранение без позиции (цепочка «{root}»): {error}.");
                    WriteRollbackPoint();
                    return;
                }

                snapshot.Write(sourceQuestGuid: guid, sourceWaitStopOrdinal: ordinal,
                    scriptPath: captured.ScriptPath, anchorKey: captured.AnchorKey,
                    anchorIsSaveMeta: captured.AnchorIsSaveMeta, lineIndex: captured.LineIndex,
                    visibleChoiceIds: captured.VisibleChoiceIds, pickedChoices: captured.PickedChoices,
                    gosubReturns: captured.GosubReturns, sceneStateJson: captured.SceneStateJson,
                    startVariables: startVariables, chainRootScript: root);
                NaniDataSaveController.CaptureVariables();
                var key = Guid.NewGuid().ToString("N");
                SaveController.AddMeta(MetaKey, key);
                PendingKeys.Add(key);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                try
                {
                    WriteRollbackPoint();
                }
                catch (Exception rollbackException)
                {
                    snapshot.Erase();
                    Debug.LogException(rollbackException);
                }
            }
        }

        private static void OnSaveComplete()
        {
            if (PendingKeys.Count == 0)
                return;

            // Завершение приходит и без GUID, и до OnSaved: удаление обязано встать в очередь раньше него, иначе
            // подписчики OnSaved сочтут сейв состоявшимся
            var guid = FindSaved();
            SaveController.ReleaseSummaries();
            if (guid != null && !NaniWrapper.SavePositionAllowed)
            {
                Debug.LogWarning($"[NaniSavePosition] Сейв {guid} удалён: точка сохранения погасла до конца записи — позиция не подтверждена.");
                SaveController.Remove(guid).Forget();
            }

            if (SaveController.State == SaveControllerStates.Idle)
                PendingKeys.Clear();
        }

        /// <summary>
        /// Записанный сейв с ожидающим ключом; ключ снимается. Новый сейв находится по индексу, без чтения остальных
        /// сводок; прежние просматриваются, только если нового нет, — перезапись слота. <c>null</c> — не найден.
        /// </summary>
        private static string FindSaved()
        {
            var saves = SaveController.GetIndex(true).Keys;
            foreach (var guid in saves)
                if (!SavesBefore.Contains(guid))
                    return TakePendingKey(guid) ? guid : null;

            foreach (var guid in saves)
                if (TakePendingKey(guid))
                    return guid;
            return null;
        }

        private static bool TakePendingKey(string guid)
        {
            if (!SaveController.TryGetSummary(guid, out var summary))
                return false;
            var key = summary.GetMeta(MetaKey);
            return key != null && PendingKeys.Remove(key);
        }
    }
}
