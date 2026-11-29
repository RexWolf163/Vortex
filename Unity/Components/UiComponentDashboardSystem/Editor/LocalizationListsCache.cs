#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.Core.LocalizationSystem.Bus;

namespace Vortex.Unity.Components.UiComponentDashboardSystem.Editor
{
    /// <summary>
    /// Списки ключей локализации и языков для селекторов видов вместе с номерами значений. Собираются один раз
    /// до сброса; сброс — вход, через который дашборд обновляет данные перед проходом отрисовки.
    /// </summary>
    internal static class LocalizationListsCache
    {
        private static string[] _keys;
        private static Dictionary<string, int> _keyIndexes;
        private static string[] _languages;
        private static Dictionary<string, int> _languageIndexes;

        /// <summary>
        /// Ключи локализации. Массив отдаётся без копии для <c>DrawingUtility.DrawSelector</c> — только чтение.
        /// </summary>
        public static string[] Keys => _keys ??= Localization.GetLocalizationKeys().ToArray();

        /// <summary>
        /// Языки локализации. Массив отдаётся без копии для <c>DrawingUtility.DrawSelector</c> — только чтение.
        /// </summary>
        public static string[] Languages => _languages ??= Localization.GetLanguages().ToArray();

        /// <summary>Номер ключа в <see cref="Keys"/> (первое вхождение, ordinal) или -1, если ключа нет.</summary>
        public static int IndexOfKey(string key) => IndexOf(_keyIndexes ??= BuildIndexes(Keys), key);

        /// <summary>Номер языка в <see cref="Languages"/> (первое вхождение, ordinal) или -1, если языка нет.</summary>
        public static int IndexOfLanguage(string language) =>
            IndexOf(_languageIndexes ??= BuildIndexes(Languages), language);

        /// <summary>Сбросить списки: следующее обращение соберёт их заново.</summary>
        public static void Reset()
        {
            _keys = null;
            _keyIndexes = null;
            _languages = null;
            _languageIndexes = null;
        }

        private static int IndexOf(Dictionary<string, int> indexes, string value) =>
            indexes.TryGetValue(value, out var index) ? index : -1;

        private static Dictionary<string, int> BuildIndexes(string[] values)
        {
            var indexes = new Dictionary<string, int>(values.Length, StringComparer.Ordinal);
            for (var i = 0; i < values.Length; i++)
                indexes.TryAdd(values[i], i);
            return indexes;
        }
    }
}
#endif
