using UnityEngine;

namespace Vortex.Unity.UI.CarouselSystem
{
    internal static partial class CarouselController
    {
        /// <summary>
        /// Заводит смещение по полосе в полупериод вокруг нуля: результат в [−period/2, period/2).
        /// При периоде ≤ 0 (не зацикленная или пустая полоса) смещение возвращается как есть.
        /// </summary>
        internal static float Wrap(float delta, float period) =>
            period > 0f ? Mathf.Repeat(delta + period * 0.5f, period) - period * 0.5f : delta;

        /// <summary>
        /// Раскладывает экземпляры подряд от начала полосы (центр первого — на половине его размера, между
        /// соседями — отступ) и записывает длину полосы: в зацикленном режиме — период с отступом на шве
        /// «последний → первый», иначе — без хвостового отступа; пустая полоса — 0.
        /// </summary>
        internal static void ApplyLayout(this CarouselModel model, float spacing, bool cyclic)
        {
            var items = model.Items;
            var cursor = 0f;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                item.SetPosition(cursor + item.Size * 0.5f);
                cursor += item.Size + spacing;
            }

            model.SetStripLength(items.Count == 0 ? 0f : cyclic ? cursor : cursor - spacing);
        }

        /// <summary>
        /// Пересчитывает сигналы экземпляров по текущей точке прокрутки: удалённость
        /// <c>Clamp01(|смещение| / range)</c> и смещение в осях карусели (правее центра — +x, выше — +y;
        /// вертикальная полоса идёт сверху вниз), каждая компонента −1…1. В зацикленном режиме смещение
        /// заводится в период. Память не выделяет — вызывается каждый кадр движения.
        /// </summary>
        /// <param name="range">Дистанция, на которой удалённость равна 1. Требуется <c>range &gt; 0</c>.</param>
        internal static void ApplySignals(this CarouselModel model, CarouselAxis axis, float range, bool cyclic)
        {
            var items = model.Items;
            var period = cyclic ? model.StripLength : 0f;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var normalized = Wrap(item.Position - model.Scroll, period) / range;
                item.SetDistance(Mathf.Clamp01(Mathf.Abs(normalized)));

                var clamped = Mathf.Clamp(normalized, -1f, 1f);
                item.SetOffset(axis == CarouselAxis.Horizontal
                    ? new Vector2(clamped, 0f)
                    : new Vector2(0f, -clamped));
            }
        }

        private static void SetPosition(this CarouselItem item, float position) => item.Position = position;

        private static void SetStripLength(this CarouselModel model, float length) => model.StripLength = length;

        private static void SetDistance(this CarouselItem item, float distance) => item.Distance.Set(distance, Key);

        private static void SetOffset(this CarouselItem item, Vector2 offset) => item.Offset.Set(offset, Key);
    }
}
