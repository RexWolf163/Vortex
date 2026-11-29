#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Abstractions;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Bus;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Controllers;
#endif
using Vortex.Unity.Extensions.Abstractions;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Handlers
{
    /// <summary>
    /// Панель мока: девять команд подкрутки для кнопок (<c>UnityEvent</c>). Команда меняет подкрутку
    /// подключённого мока; мок не подключён — предупреждение в лог, ничего не меняется.
    /// </summary>
    /// <remarks>
    /// Класс существует в любой сборке, чтобы компонент на сцене не терял скрипт. Тела команд есть только
    /// в редакторе и отладочной сборке: в релизе команды пустые. Данных у панели нет; значения и
    /// идентификаторы проверяют операции подкрутки. Интерфейс панели собирается из готовых кнопок.
    /// </remarks>
    public sealed class MockNetworkPanel : MonoBehaviourSingleton<MockNetworkPanel>
    {
        /// <summary>Включить или выключить офлайн.</summary>
        public void SetOffline(bool isOffline)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryGetSource(out var source))
                source.Tweaks.SetOffline(isOffline);
#endif
        }

        /// <summary>Переключить офлайн на противоположное значение.</summary>
        public void ToggleOffline()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryGetSource(out var source))
                source.Tweaks.ToggleOffline();
#endif
        }

        /// <summary>Задать множитель задержек и длительностей реакций: конечное число не меньше 0.</summary>
        public void SetLatencyMultiplier(float multiplier)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryGetSource(out var source))
                source.Tweaks.SetLatencyMultiplier(multiplier);
#endif
        }

        /// <summary>Включить правило по идентификатору.</summary>
        public void EnableRule(string id)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryGetSource(out var source))
                source.Tweaks.EnableRule(source.Rules, id);
#endif
        }

        /// <summary>Выключить правило по идентификатору.</summary>
        public void DisableRule(string id)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryGetSource(out var source))
                source.Tweaks.DisableRule(source.Rules, id);
#endif
        }

        /// <summary>Задать принудительный HTTP-код ответа, 100–599.</summary>
        public void ForceStatus(int code)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryGetSource(out var source))
                source.Tweaks.ForceStatus(code);
#endif
        }

        /// <summary>Включить принудительную транспортную ошибку.</summary>
        public void ForceTransportError()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryGetSource(out var source))
                source.Tweaks.ForceTransportError();
#endif
        }

        /// <summary>Снять принудительные код и транспортную ошибку.</summary>
        public void ClearForced()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryGetSource(out var source))
                source.Tweaks.ClearForced();
#endif
        }

        /// <summary>Вернуть подкрутку к начальному состоянию.</summary>
        public void ResetAll()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TryGetSource(out var source))
                source.Tweaks.ResetAll();
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private const string LogTag = nameof(MockNetworkPanel);

        // Источник читается из слота при каждой команде: драйвер подключается позже первой сцены
        // и может смениться.
        private bool TryGetSource(out IMockTweaksSource source)
        {
            source = MockNetworkBus.Source;
            if (source != null)
                return true;

            Debug.LogWarning($"[{LogTag}] Драйвер мока не подключён — подкрутка не изменена.", this);
            return false;
        }
#endif
    }
}
