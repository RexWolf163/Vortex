using System;
using UnityEngine;
using Vortex.Core.SaveSystem.Bus;
using Vortex.NaniExtensions.Core;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.CutsceneSystem.Bus;

namespace Vortex.NaniExtensions.CutsceneSystem
{
    /// <summary>
    /// Катсцена в сейве и её восстановление вместе с позицией сценария Naninovel.
    /// <list type="bullet">
    /// <item>Ключ открытой катсцены отслеживается по событиям шины: <c>OnShowOpening</c> — открыта (в том числе
    /// загружается), <c>OnShowFinished</c> с тем же ключом — закрыта.</item>
    /// <item>На запросе сохранения (<see cref="SaveController.OnSaveRequest"/>, синхронно) в <see cref="CutsceneSaveData"/>
    /// пишутся ключ и текущий узел графа (<c>CutsceneBus.Control.Node</c>); катсцены нет — пусто.</item>
    /// <item>На <see cref="NaniWrapper.OnSceneRestored"/> — позиция сценария восстановлена и сценарий уже играет —
    /// сохранённая катсцена открывается (<c>CutsceneBus.Open</c>) и ставится на свой узел (<c>SetNode</c>; узел,
    /// попрошенный во время загрузки, шина применяет вместо стартового). Откат «цепочка с начала» и сейв без позиции
    /// события не поднимают — катсцену откроет сам сценарий своей командой.</item>
    /// </list>
    /// </summary>
    internal static class CutsceneSaveController
    {
        /// <summary>Ключ открытой катсцены (загружается либо идёт); пусто — катсцены нет</summary>
        private static string _openKey = string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => _openKey = string.Empty;

        // Шина сбрасывает подписчиков на SubsystemRegistration — подписка позже
        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            CutsceneBus.OnShowOpening -= OnOpening;
            CutsceneBus.OnShowFinished -= OnFinished;
            SaveController.OnSaveRequest -= OnSaveRequest;
            NaniWrapper.OnSceneRestored -= OnSceneRestored;
            CutsceneBus.OnShowOpening += OnOpening;
            CutsceneBus.OnShowFinished += OnFinished;
            SaveController.OnSaveRequest += OnSaveRequest;
            NaniWrapper.OnSceneRestored += OnSceneRestored;
        }

        private static void OnOpening(string key) => _openKey = key ?? string.Empty;

        // Отказ открытия с чужим ключом идущую катсцену не закрывает
        private static void OnFinished(string key)
        {
            if (string.Equals(key, _openKey, StringComparison.Ordinal))
                _openKey = string.Empty;
        }

        private static void OnSaveRequest()
        {
            // Нет модуля в модели — ошибку в лог пишет сама модель
            var data = GameController.Get<CutsceneSaveData>();
            if (data == null)
                return;

            data.Key = _openKey;
            data.Node = _openKey.Length > 0 ? CutsceneBus.Control.Node.Value ?? string.Empty : string.Empty;
        }

        private static void OnSceneRestored()
        {
            var data = GameController.Get<CutsceneSaveData>();
            if (data == null || string.IsNullOrEmpty(data.Key))
                return;

            CutsceneBus.Open(data.Key);
            if (!string.IsNullOrEmpty(data.Node))
                CutsceneBus.SetNode(data.Node);
        }
    }
}
