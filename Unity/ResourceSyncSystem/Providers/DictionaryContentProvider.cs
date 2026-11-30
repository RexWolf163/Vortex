#if USING_VORTEX_RESOURCE_SYNC
using System;
using System.Collections.Generic;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Unity.ResourceSyncSystem.Model.Content;

namespace Vortex.Unity.ResourceSyncSystem.Providers
{
    /// <summary>
    /// Провайдер вида «словарь» из комплекта: удачное тело ответа читается в словарь «строка → строка»
    /// тело-провайдером сети и записывается строкой в формате сериализатора Vortex; 304 — прежняя запись;
    /// иначе — неудача.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Разбор тела — <c>Query.Read</c>: тело-провайдер выбирается настройками сети по маске адреса (для словаря
    /// нужен провайдер, который читает словари, например <c>NewtonsoftBodyProvider</c>). Пакет от формата тела
    /// не зависит.
    /// </para>
    /// <para>
    /// Неразбираемое тело, пустой словарь (в том числе после отбрасывания значений <c>null</c>) и строка, которую
    /// сериализатор не читает обратно, — неудача с причиной, а не исключение: кэш не меняется. Удача и 304 —
    /// по итогу сети, не по коду. Своих полей нет, аргумент запуска не используется.
    /// </para>
    /// </remarks>
    [Serializable]
    public sealed class DictionaryContentProvider : ResourceProvider<DictionaryContent>
    {
        /// <inheritdoc />
        protected override void CreateQuery(Query query, string data)
        {
        }

        /// <inheritdoc />
        public override ResourceParseResult Parse(Query completed, string data, string cached)
        {
            switch (completed.Outcome.Value)
            {
                case QueryOutcome.Success:
                    return Read(completed);
                case QueryOutcome.NotModified:
                    return cached != null
                        ? ResourceParseResult.Success(cached)
                        : ResourceParseResult.Failed("Ответ 304 без прежней записи.");
                default:
                    return ResourceParseResult.Failed($"Итог сети: {completed.Outcome.Value}.");
            }
        }

        private static ResourceParseResult Read(Query completed)
        {
            var read = completed.Read<Dictionary<string, string>>();
            switch (read.Status)
            {
                case ReadStatus.NoData:
                    return ResourceParseResult.Failed("Пустое тело ответа — не словарь.");
                case ReadStatus.Failed:
                    return ResourceParseResult.Failed($"Тело ответа не разобрано в словарь: {read.Message}");
            }

            // Значение null — «нет записи для ключа»: в кэш не идёт
            var entries = new Dictionary<string, string>(StringComparer.Ordinal);
            if (read.Value != null)
                foreach (var pair in read.Value)
                    if (pair.Value != null)
                        entries[pair.Key] = pair.Value;

            if (entries.Count == 0)
                return ResourceParseResult.Failed(
                    "Словарь пуст: в ответе нет пар со значением (или тело-провайдер сети не читает словари).");

            var serialized = entries.SerializeProperties();
            if (!IsReadBack(serialized, entries))
                return ResourceParseResult.Failed("Словарь не читается обратно сериализатором Vortex.");

            return ResourceParseResult.Success(serialized);
        }

        // Контракт вида: вьюшка разбирает строку сериализатором Vortex — проверяем это до записи в кэш
        private static bool IsReadBack(string serialized, IReadOnlyDictionary<string, string> entries)
        {
            var restored = serialized.DeserializeProperties<Dictionary<string, string>>();
            if (restored == null || restored.Count != entries.Count)
                return false;

            foreach (var pair in entries)
                if (!restored.TryGetValue(pair.Key, out var value) ||
                    !string.Equals(value, pair.Value, StringComparison.Ordinal))
                    return false;

            return true;
        }
    }
}
#endif
