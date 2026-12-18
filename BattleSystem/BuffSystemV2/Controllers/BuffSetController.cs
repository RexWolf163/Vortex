using System;
using System.Collections.Generic;
using Vortex.BattleSystem.BuffSystemV2.Model;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Операции набора баффов носителя (И-Б1, И-Б2; отклонения О-34, О-55, О-66): добавить в конец порядка наложения
    /// (id уникален), убрать экземпляр, найти по id, снимок набора в том же порядке, приведение показанного набора к
    /// нейтральному по id.
    /// </summary>
    /// <remarks>
    /// Публичны — поиск, снимок и приведение показанного (зовёт владелец модели, Fighter v2); изменение состава в
    /// расчёте — только правила баффов. Стэкинга, вызова логик применения и снятия и обхода с вызовом здесь нет
    /// (итерация 8). Обёртки показа создаёт и удаляет владелец модели. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class BuffSetController
    {
        /// <summary>
        /// Добавить экземпляр в конец порядка наложения
        /// </summary>
        /// <param name="set">Набор</param>
        /// <param name="instance">Связанный экземпляр</param>
        /// <exception cref="ArgumentNullException">Экземпляр — null</exception>
        /// <exception cref="InvalidOperationException">Экземпляр не связан или его id уже в наборе (И-Б1)</exception>
        internal static void Add(this BuffSet set, BuffInstance instance)
        {
            if (instance == null)
                throw new ArgumentNullException(nameof(instance));
            BuffInstanceController.RequireBound(instance);
            if (set.IndexOf(instance.Id) >= 0)
                throw new InvalidOperationException($"Экземпляр баффа «{instance.Id}» уже есть в наборе (И-Б1).");
            set.Items.Add(instance);
        }

        /// <summary>
        /// Убрать экземпляр из набора (по ссылке)
        /// </summary>
        /// <param name="set">Набор</param>
        /// <param name="instance">Экземпляр набора</param>
        /// <exception cref="InvalidOperationException">Экземпляра нет в наборе</exception>
        internal static void Remove(this BuffSet set, BuffInstance instance)
        {
            var items = set.Items;
            for (var i = 0; i < items.Count; i++)
            {
                if (!ReferenceEquals(items[i], instance))
                    continue;
                items.RemoveAt(i);
                return;
            }

            throw new InvalidOperationException($"Экземпляра баффа «{instance?.Id}» нет в наборе.");
        }

        /// <summary>
        /// Номер экземпляра по id в порядке наложения (сравнение порядковое)
        /// </summary>
        /// <param name="set">Набор</param>
        /// <param name="instanceId">Id экземпляра</param>
        /// <returns>Номер от 0; нет — −1</returns>
        public static int IndexOf(this BuffSet set, string instanceId)
        {
            var items = set.Items;
            for (var i = 0; i < items.Count; i++)
                if (string.Equals(items[i].Id, instanceId, StringComparison.Ordinal))
                    return i;
            return -1;
        }

        /// <summary>
        /// Снимок набора для нейтральной копии: снимки экземпляров в том же порядке наложения
        /// </summary>
        /// <param name="set">Набор</param>
        /// <exception cref="InvalidOperationException">Экземпляр не связан (О-49)</exception>
        public static BuffSet Snapshot(this BuffSet set)
        {
            var items = set.Items;
            var copy = new List<BuffInstance>(items.Count);
            for (var i = 0; i < items.Count; i++)
                copy.Add(items[i].Snapshot());
            return new BuffSet { Items = copy };
        }

        /// <summary>
        /// Привести показанный набор к нейтральному по id (О-66): существующие экземпляры остаются (их состояние
        /// заливает пакет обёртки), новые добавляются снимками, отсутствующие в нейтральном убираются; порядок — как у
        /// нейтрального. Добавленные и убранные — в буферы вызывающего (обёртки создаёт и удаляет владелец модели)
        /// </summary>
        /// <param name="shown">Набор показанной модели</param>
        /// <param name="neutral">Набор нейтральной копии</param>
        /// <param name="added">Буфер добавленных экземпляров; очищает вызывающий</param>
        /// <param name="removed">Буфер убранных экземпляров; очищает вызывающий</param>
        /// <exception cref="ArgumentNullException">Нейтральный набор или буфер — null</exception>
        /// <exception cref="InvalidOperationException">Экземпляр нейтрального набора не связан (О-49)</exception>
        public static void AlignToNeutral(this BuffSet shown, BuffSet neutral, List<BuffInstance> added,
            List<BuffInstance> removed)
        {
            if (neutral == null)
                throw new ArgumentNullException(nameof(neutral));
            if (added == null)
                throw new ArgumentNullException(nameof(added));
            if (removed == null)
                throw new ArgumentNullException(nameof(removed));

            var items = shown.Items;
            var source = neutral.Items;
            for (var i = 0; i < source.Count; i++)
            {
                var id = source[i].Id;
                var found = -1;
                for (var j = i; j < items.Count; j++)
                {
                    if (!string.Equals(items[j].Id, id, StringComparison.Ordinal))
                        continue;
                    found = j;
                    break;
                }

                if (found == i)
                    continue;
                if (found > i)
                {
                    var existing = items[found];
                    items.RemoveAt(found);
                    items.Insert(i, existing);
                    continue;
                }

                var snapshot = source[i].Snapshot();
                items.Insert(i, snapshot);
                added.Add(snapshot);
            }

            if (items.Count <= source.Count)
                return;
            for (var i = source.Count; i < items.Count; i++)
                removed.Add(items[i]);
            items.RemoveRange(source.Count, items.Count - source.Count);
        }
    }
}
