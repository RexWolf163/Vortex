using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.SettingsSystem.Bus;
using Vortex.NaniExtensions.Core;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.NaniExtensions.SaveSystem
{
    public static class NaniDataSaveController
    {
        [RuntimeInitializeOnLoadMethod]
        private static void Run()
        {
            GameController.OnGameStateChanged += OnGameStateChanged;
            GameController.OnLoadGame += OnLoadGame;
        }

        private static bool _isPlaying;

        /// <summary>
        /// Загрузка ждёт применения переменных: ставится на переходе в Loading, снимается применением на переходе в
        /// Play (новая игра тоже проходит этот путь — безвредно: модель новая, затем сброс в <c>NaniWrapper</c>)
        /// </summary>
        private static bool _loadApplyPending;

        private static void OnGameStateChanged()
        {
            var state = GameController.GetState();
            switch (state)
            {
                case GameStates.Off:
                    Unsubscribe();
                    break;
                case GameStates.Play:
                    // Переход Loading → Play — строго раньше подписчиков OnLoadGame: переменные сейва применены до
                    // восстановления квестов и не перезапишут откат. Подписчики смены состояния не изолированы
                    try
                    {
                        EnsureLoadApplied();
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                    }

                    Subscribe();
                    break;
                case GameStates.Win:
                    break;
                case GameStates.Fail:
                    break;
                case GameStates.Paused:
                    break;
                case GameStates.Loading:
                    _loadApplyPending = true;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private static void Subscribe()
        {
            if (_isPlaying) return;
            _isPlaying = true;
            NaniWrapper.OnNaniStart += SaveState;
            NaniWrapper.OnNaniStop += SaveState;
        }

        private static void Unsubscribe()
        {
            if (!_isPlaying) return;
            _isPlaying = false;
            NaniWrapper.OnNaniStart -= SaveState;
            NaniWrapper.OnNaniStop -= SaveState;
        }

        private static void SaveState() => CaptureVariables();

        /// <summary>
        /// Переменные Naninovel → <see cref="NaniStateData"/>: новый словарь и одно присваивание — переменные, которых
        /// больше нет в Naninovel, не переживают захват, а сбой чтения не оставляет словарь наполовину заполненным.
        /// </summary>
        internal static void CaptureVariables()
        {
            var variables = new Dictionary<string, IReactiveData>();
            foreach (var customVariable in NaniWrapper.VariablesManager.Variables)
                variables[customVariable.Name] = NaniSaveVariableConverter.ToReactive(customVariable.Value);
            GameController.Get<NaniStateData>().Variables = variables;
        }

        /// <summary>
        /// <see cref="NaniStateData"/> → переменные Naninovel: сброс всех переменных к предопределённым, затем значения
        /// словаря. Реактивы иного типа пропускаются.
        /// </summary>
        internal static void ApplyVariables()
        {
            var variablesManager = NaniWrapper.VariablesManager;
            variablesManager.ResetAllVariables();
            foreach (var pair in GameController.Get<NaniStateData>().Variables)
                if (NaniSaveVariableConverter.TryFromReactive(pair.Value, out var value))
                    variablesManager.SetVariableValue(pair.Key, value);
        }

        /// <summary>
        /// Откат переменных к старту цепочки: <see cref="NaniStateData"/> получает переменные старта (новый словарь),
        /// затем они применяются в Naninovel (<see cref="ApplyVariables"/>). Недействительные элементы пропускаются с
        /// ошибкой в лог; при повторе имени побеждает последний.
        /// </summary>
        /// <param name="startVariables">Переменные старта цепочки из снимка</param>
        public static void ApplyChainStartVariables(IReadOnlyList<NaniSaveVariable> startVariables)
        {
            var variables = new Dictionary<string, IReactiveData>();
            if (startVariables != null)
                foreach (var saved in startVariables)
                    if (NaniSaveVariableConverter.TryToNani(saved, out var variable))
                        variables[variable.Name] = NaniSaveVariableConverter.ToReactive(variable.Value);
            GameController.Get<NaniStateData>().Variables = variables;
            ApplyVariables();
        }

        private static void OnLoadGame()
        {
            try
            {
                if (Settings.Data().DebugMode)
                    Debug.Log("[NaniDataSaveController] System loading...");

                // Переменные сейва применены раньше — на переходе в Play (EnsureLoadApplied); здесь пустой вызов
                EnsureLoadApplied();

                if (Settings.Data().DebugMode)
                    Debug.Log("[NaniDataSaveController] System loaded");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>
        /// Применение переменных сейва — один раз за загрузку (переход в Play; из <c>OnLoadGame</c> — пустой вызов):
        /// поздний вызов не перезапишет переменные, выставленные откатом. Предусловие: движок готов.
        /// </summary>
        private static void EnsureLoadApplied()
        {
            if (!_loadApplyPending)
                return;
            _loadApplyPending = false;
            ApplyVariables();
        }
    }
}