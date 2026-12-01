#if USING_VORTEX_RESOURCE_SYNC
using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Unity.ResourceSyncSystem.Controllers;
using Vortex.Unity.ResourceSyncSystem.Model.Content;

namespace Vortex.Unity.ResourceSyncSystem.Providers
{
    /// <summary>
    /// База провайдеров словаря: удачное тело ответа читается в словарь «строка → строка» тело-провайдером сети
    /// и записывается строкой в формате сериализатора Vortex; 304 — прежняя запись; иначе — неудача. Наследник
    /// задаёт вид содержимого.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Разбор тела — <c>Query.Read</c>: тело-провайдер выбирается настройками сети по маске адреса (для словаря
    /// нужен провайдер, который читает словари, например <c>NewtonsoftBodyProvider</c>). Пакет от формата тела
    /// не зависит.
    /// </para>
    /// <para>
    /// Картинки — в файлы (<c>storeImagesInFiles</c>): значение, которое является base64 картинки PNG/JPG, кладётся
    /// в хранилище файлов (<c>StringExtFile.PutFile</c>), в записи остаётся ссылка <c>rsfile:&lt;sha256&gt;</c>.
    /// Сохранение худеет; потребители, читающие значения через <c>StringExtFile</c>, ссылку понимают сами.
    /// </para>
    /// <para>
    /// Неразбираемое тело, пустой словарь (в том числе после отбрасывания значений <c>null</c>) и строка, которую
    /// сериализатор не читает обратно, — неудача с причиной, а не исключение: кэш не меняется. Удача и 304 —
    /// по итогу сети, не по коду. Аргумент запуска не используется.
    /// </para>
    /// </remarks>
    [Serializable]
    public abstract class DictionaryProvider<TContent> : ResourceProvider<TContent> where TContent : ResourceContent
    {
        [SerializeField, Tooltip("Значения-картинки (base64 PNG/JPG) хранить отдельными файлами, в записи — ссылка.")]
        private bool storeImagesInFiles;

        /// <summary>Для наследников: картинки в записи по умолчанию — строкой.</summary>
        protected DictionaryProvider()
        {
        }

        /// <summary>Для наследников: значение переключателя «картинки — в файлы» для нового провайдера.</summary>
        protected DictionaryProvider(bool storeImagesInFiles) => this.storeImagesInFiles = storeImagesInFiles;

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

        private ResourceParseResult Read(Query completed)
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
                        entries[pair.Key] = storeImagesInFiles ? ToFileLink(pair.Value) : pair.Value;

            if (entries.Count == 0)
                return ResourceParseResult.Failed(
                    "Словарь пуст: в ответе нет пар со значением (или тело-провайдер сети не читает словари).");

            var serialized = entries.SerializeProperties();
            if (!IsReadBack(serialized, entries))
                return ResourceParseResult.Failed("Словарь не читается обратно сериализатором Vortex.");

            return ResourceParseResult.Success(serialized);
        }

        // Картинка base64 → файл и ссылка; прочие значения (текст, адреса, уже ссылки) — как есть
        private static string ToFileLink(string value)
        {
            if (value.IsFileLink() || !value.TryGetFile(out var bytes, out _))
                return value;
            return ImageHeaderController.TryReadSize(bytes, out _, out _, out _) ? bytes.PutFile() : value;
        }

        // Контракт вида: потребитель разбирает строку сериализатором Vortex — проверяем это до записи в кэш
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
