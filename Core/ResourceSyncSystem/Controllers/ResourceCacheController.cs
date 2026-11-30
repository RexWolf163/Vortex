#if USING_VORTEX_RESOURCE_SYNC
using System.Collections.Generic;
using Vortex.Core.ResourceSyncSystem.Model;

namespace Vortex.Core.ResourceSyncSystem.Controllers
{
    /// <summary>
    /// Операции над таблицей модуля кэша без решений: прочитать запись по правилу «<c>null</c> — нет записи»,
    /// записать значение по ключу, удалить записи с ключами вне заданного набора.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Модуль передаёт вызывающий, состояния здесь нет. Пишущие операции (<see cref="Write"/>,
    /// <see cref="RemoveUnknown{T}"/>) вызывает только контроллер фиксации. Читают (<see cref="TryRead"/>) шина и
    /// контроллер фиксации (текущая запись для разбора).
    /// </para>
    /// <para>
    /// Когда писать, предел длины, фиксацию в сохранении (только после его готовности), лог и события решает
    /// контроллер фиксации. Ссылку на словарь записей не держать: сохранение заменяет его при загрузке и сбросе.
    /// </para>
    /// </remarks>
    internal static class ResourceCacheController
    {
        /// <summary>
        /// Есть ли запись по ключу. Значение <c>null</c>, прочитанное из сохранения, — нет записи
        /// (<see cref="ResourceCacheData"/>); пустая строка — запись есть.
        /// </summary>
        /// <param name="cache">Модуль кэша.</param>
        /// <param name="key">Ключ провайдера; <c>null</c> — исключение словаря.</param>
        /// <param name="value">Строка записи; при <c>false</c> — <c>null</c>.</param>
        internal static bool TryRead(this ResourceCacheData cache, string key, out string value) =>
            cache.Entries.TryGetValue(key, out value) && value != null;

        /// <summary>
        /// Записать значение по ключу с перезаписью прежнего. Значение не <c>null</c> — это гарантирует вердикт
        /// провайдера; предел длины и фиксацию проверяет и делает вызывающий.
        /// </summary>
        internal static void Write(this ResourceCacheData cache, string key, string value) =>
            cache.Entries[key] = value;

        /// <summary>
        /// Удалить записи, ключей которых нет в <paramref name="known"/>. Записи со значением <c>null</c> под
        /// известным ключом не трогаются.
        /// </summary>
        /// <param name="cache">Модуль кэша.</param>
        /// <param name="known">Индекс вызывающего; смотрятся только ключи. Сравнение ключей обязано быть
        /// ординальным, как у таблицы записей.</param>
        /// <returns>Сколько записей удалено; фиксировать изменение — вызывающему.</returns>
        internal static int RemoveUnknown<T>(this ResourceCacheData cache, IReadOnlyDictionary<string, T> known)
        {
            var entries = cache.Entries;
            List<string> toRemove = null;
            foreach (var key in entries.Keys)
                if (!known.ContainsKey(key))
                    (toRemove ??= new List<string>()).Add(key);

            if (toRemove == null)
                return 0;

            foreach (var key in toRemove)
                entries.Remove(key);
            return toRemove.Count;
        }
    }
}
#endif
