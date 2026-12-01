#if USING_VORTEX_RESOURCE_SYNC
using System;
using System.Collections.Generic;
using Vortex.Unity.ResourceSyncSystem.Presets;

namespace Vortex.Unity.ResourceSyncSystem.Controllers
{
    /// <summary>
    /// Правила корректности ассета настроек и текст о числе ассетов — один источник текстов ошибок для плашки
    /// в редакторе и для проверки при запуске.
    /// </summary>
    /// <remarks>
    /// Состояния нет; на ошибку реагирует вызывающий: плашка показывает список, запуск пакета — fast-fail.
    /// «Цель не задана» сводится к пустому хосту: цель хранится по значению и после загрузки не бывает пустой.
    /// Путь (пустой — корень хоста) и предел длины не проверяются.
    /// </remarks>
    internal static class ResourceSyncSettingsController
    {
        /// <summary>
        /// Все ошибки ассета: пустой элемент списка, пустой или повторяющийся ключ, пустой хост. Пустой список —
        /// ошибок нет. Номера провайдеров — с 1.
        /// </summary>
        /// <param name="checkHosts">
        /// Проверять пустой хост. <c>false</c> — самопроверка Data Tests: пустой хост там ловит Network Hosts.
        /// </param>
        internal static List<string> CollectErrors(ResourceSyncSettings settings, bool checkHosts = true)
        {
            var errors = new List<string>();
            var numbersByKey = new Dictionary<string, int>(StringComparer.Ordinal);
            var providers = settings.Providers;
            for (var i = 0; i < providers.Count; i++)
            {
                var number = i + 1;
                var provider = providers[i];
                if (provider == null)
                {
                    errors.Add($"провайдер №{number}: элемент пуст (тип не выбран или потерян).");
                    continue;
                }

                var key = provider.Key;
                var hasKey = !string.IsNullOrEmpty(key);
                var label = hasKey ? $"провайдер №{number} «{key}»" : $"провайдер №{number} ({provider.GetType().Name})";
                if (!hasKey)
                    errors.Add($"{label}: ключ не задан.");
                else if (numbersByKey.TryGetValue(key, out var first))
                    errors.Add($"провайдеры №{first} и №{number}: ключ «{key}» повторяется.");
                else
                    numbersByKey.Add(key, number);

                if (checkHosts && string.IsNullOrEmpty(provider.Target.Host))
                    errors.Add($"{label}: хост не задан.");
            }

            return errors;
        }

        /// <summary>
        /// Ошибка числа ассетов настроек: <c>null</c> — ассет ровно один.
        /// </summary>
        /// <param name="sources">Найденные ассеты (пути или имена) — как их видит вызывающий.</param>
        internal static string CountError(IReadOnlyList<string> sources)
        {
            if (sources.Count == 1)
                return null;
            return sources.Count == 0
                ? "ассет ResourceSyncSettings в Resources не найден."
                : $"ассетов ResourceSyncSettings: {sources.Count}, нужен ровно один: {string.Join(", ", sources)}.";
        }
    }
}
#endif
