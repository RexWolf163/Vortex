using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Записи пакета в журнале кадра: положить под меткой и прочитать обратно. Чужое содержимое под меткой пакета —
    /// исключение. Что записи значат для игры, решают читатели.
    /// </summary>
    internal static class AbilityJournal
    {
        /// <summary>Добавить запись с одной меткой в журнал своего кадра</summary>
        /// <param name="metadata">Метаданные текущего кадра</param>
        /// <param name="tag">Метка</param>
        /// <param name="content">Содержимое</param>
        /// <exception cref="InvalidOperationException">Основа отклонила запись; причина — в её ошибке в логе</exception>
        internal static void Write(CallMetadata metadata, string tag, object content)
        {
            if (!metadata.AddRecord(new[] { tag }, content))
                throw new InvalidOperationException($"Кадр «{metadata.CallKind}»: основа отклонила запись «{tag}».");
        }

        /// <summary>Содержимое всех записей с меткой, по порядку</summary>
        /// <typeparam name="T">Тип содержимого метки</typeparam>
        /// <param name="metadata">Метаданные кадра</param>
        /// <param name="tag">Метка</param>
        /// <exception cref="InvalidOperationException">Под меткой лежит содержимое другого типа</exception>
        internal static List<T> Read<T>(CallMetadata metadata, string tag) where T : class
        {
            var contents = new List<T>();
            foreach (var record in FindRecords(metadata, tag))
                contents.Add(GetContent<T>(metadata, tag, record));
            return contents;
        }

        /// <summary>Содержимое всех записей с меткой, по порядку, если писала их только сама способность</summary>
        /// <typeparam name="T">Тип содержимого метки</typeparam>
        /// <param name="metadata">Метаданные кадра</param>
        /// <param name="tag">Метка</param>
        /// <param name="ability">Способность</param>
        /// <exception cref="InvalidOperationException">
        /// Запись сделал другой автор, или под меткой лежит содержимое другого типа
        /// </exception>
        internal static List<T> ReadOwn<T>(CallMetadata metadata, string tag, TraitInstance ability) where T : class
        {
            var contents = new List<T>();
            foreach (var record in FindRecords(metadata, tag))
            {
                if (!ReferenceEquals(record.Author.Carrier, ability))
                    throw new InvalidOperationException(
                        $"{ability}: запись «{tag}» сделал чужой автор — {record.Author.Carrier}.");
                contents.Add(GetContent<T>(metadata, tag, record));
            }

            return contents;
        }

        /// <summary>Данные, с которыми поставили корень или дочерний кадр</summary>
        /// <typeparam name="T">Тип данных</typeparam>
        /// <param name="metadata">Метаданные кадра</param>
        /// <exception cref="InvalidOperationException">Данных нет или они другого типа</exception>
        internal static T GetPlacementData<T>(CallMetadata metadata) where T : class
        {
            var record = FindPlacementRecord(metadata) ?? throw new InvalidOperationException(
                $"Кадр «{metadata.CallKind}» поставлен без данных, а нужны {typeof(T).Name}.");
            return GetContent<T>(metadata, JournalTags.PlacementData, record);
        }

        /// <summary>Запись с данными, с которыми поставили корень или дочерний кадр; тип данных — любой</summary>
        /// <param name="metadata">Метаданные кадра</param>
        /// <returns>Запись; null — кадр поставлен без данных</returns>
        internal static JournalRecord FindPlacementRecord(CallMetadata metadata)
        {
            var records = FindRecords(metadata, JournalTags.PlacementData);
            return records.Count > 0 ? records[0] : null;
        }

        private static List<JournalRecord> FindRecords(CallMetadata metadata, string tag)
        {
            var records = new List<JournalRecord>();
            foreach (var record in metadata.Journal)
                if (HasTag(record, tag))
                    records.Add(record);
            return records;
        }

        /// <summary>На записи стоит метка</summary>
        /// <param name="record">Запись</param>
        /// <param name="tag">Метка</param>
        internal static bool HasTag(JournalRecord record, string tag)
        {
            foreach (var recordTag in record.Tags)
                if (string.Equals(recordTag, tag, StringComparison.Ordinal))
                    return true;
            return false;
        }

        /// <summary>Содержимое записи нужного типа</summary>
        /// <typeparam name="T">Тип содержимого</typeparam>
        /// <param name="metadata">Метаданные кадра — для текста отказа</param>
        /// <param name="tag">Метка — для текста отказа</param>
        /// <param name="record">Запись</param>
        /// <exception cref="InvalidOperationException">Содержимое другого типа</exception>
        internal static T GetContent<T>(CallMetadata metadata, string tag, JournalRecord record) where T : class =>
            record.Content as T ?? throw new InvalidOperationException(
                $"Кадр «{metadata.CallKind}»: под меткой «{tag}» лежит {record.Content?.GetType().Name ?? "пусто"}, " +
                $"а не {typeof(T).Name}; автор — {record.Author.Carrier}.");
    }
}
