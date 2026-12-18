using System;
using System.Collections.Generic;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Sdk.BannersSystem.Model;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Проверенный манифест одной строки, разобранный до групп «баннер → версия, адрес картинки, адрес наведения»;
    /// производные: набор ключей файлов и разрешённая копия (адреса картинок заменены ссылками на скачанные файлы).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Неизменяем: разбор и ключи файлов каждой группы — один раз при создании (<see cref="TryParse"/>); набор
    /// <see cref="FileKeys"/> и разрешение берут их оттуда; держатель (оркестратор
    /// синхронизации) сверяет <see cref="Source"/> со строкой модуля, чтобы не разбирать её повторно.</item>
    /// <item>Хранения, запросов файлов и решения о подтверждении здесь нет. Лог не пишет: причину отказа
    /// возвращает.</item>
    /// </list>
    /// </remarks>
    internal sealed class BannerManifest
    {
        // Группа баннера и её ключи файлов, вычисленные один раз при создании
        private sealed class Entry
        {
            internal readonly BannerRecordParser.Group Group;
            internal readonly string SpriteKey;
            internal readonly string HoverKey;

            internal Entry(BannerRecordParser.Group group)
            {
                Group = group;
                SpriteKey = BannerFileKey.Format(group.Version, group.Sprite);
                HoverKey = group.Hover == null ? null : BannerFileKey.Format(group.Version, group.Hover);
            }
        }

        private readonly BannerRecordParser.Record _record;
        private readonly List<Entry> _entries;

        /// <summary>Строка манифеста, из которой он разобран.</summary>
        internal string Source { get; }

        /// <summary>
        /// Ключи файлов (F): <c>.sprite</c> и <c>.hover</c> (если поле есть) каждого баннера —
        /// <see cref="BannerFileKey.Format"/>(версия, адрес); порядковое сравнение.
        /// </summary>
        internal ISet<string> FileKeys { get; }

        private BannerManifest(string source, BannerRecordParser.Record record)
        {
            Source = source;
            _record = record;
            _entries = new List<Entry>(record.Groups.Count);

            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in record.Groups)
            {
                var entry = new Entry(group);
                _entries.Add(entry);
                keys.Add(entry.SpriteKey);
                if (entry.HoverKey != null)
                    keys.Add(entry.HoverKey);
            }

            FileKeys = keys;
        }

        /// <summary>Проверить строку как манифест (форма манифеста схемы записи) и разобрать её.</summary>
        /// <param name="entry">Строка манифеста.</param>
        /// <param name="manifest">Разобранный манифест; при отказе — <c>null</c>.</param>
        /// <param name="error">Причина отказа; при успехе — <c>null</c>.</param>
        internal static bool TryParse(string entry, out BannerManifest manifest, out string error)
        {
            manifest = null;
            if (!BannerRecordParser.TryParse(entry, true, out var record, out error))
                return false;

            manifest = new BannerManifest(entry, record);
            return true;
        }

        /// <summary>
        /// Разрешённая строка: копия словаря манифеста, где значения <c>.sprite</c>/<c>.hover</c> заменены ссылками на
        /// скачанные файлы; остальные поля — как в манифесте.
        /// </summary>
        /// <param name="linkOf">Ссылка по ключу файла; <c>null</c> — файла нет.</param>
        /// <param name="resolved">Разрешённая строка; при отказе — <c>null</c>.</param>
        /// <param name="error">Причина отказа (файл не скачан); при успехе — <c>null</c>.</param>
        internal bool TryResolve(Func<string, string> linkOf, out string resolved, out string error)
        {
            resolved = null;
            var copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in _record.Fields)
                copy[pair.Key] = pair.Value;

            foreach (var entry in _entries)
            {
                if (!TryPlaceLink(copy, entry.Group.Key, BannerEntryFormat.SpriteField, entry.SpriteKey, linkOf,
                        out error))
                    return false;
                if (entry.HoverKey != null && !TryPlaceLink(copy, entry.Group.Key, BannerEntryFormat.HoverField,
                        entry.HoverKey, linkOf, out error))
                    return false;
            }

            resolved = copy.SerializeProperties();
            error = null;
            return true;
        }

        private static bool TryPlaceLink(Dictionary<string, string> copy, string key, string field, string fileKey,
            Func<string, string> linkOf, out string error)
        {
            var link = linkOf(fileKey);
            if (string.IsNullOrEmpty(link))
            {
                error = $"файл .{field} баннера «{key}» не скачан";
                return false;
            }

            copy[key + BannerEntryFormat.FieldSeparator + field] = link;
            error = null;
            return true;
        }
    }
}
