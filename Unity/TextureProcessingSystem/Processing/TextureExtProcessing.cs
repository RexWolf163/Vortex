using System;
using UnityEngine;

namespace Vortex.Unity.TextureProcessingSystem
{
    /// <summary>
    /// Обработка текстур: уменьшение, подрезка до кратности 4, размытие.
    /// </summary>
    /// <remarks>
    /// Вход — любая текстура, в том числе <see cref="RenderTexture"/> и недоступная для чтения на процессоре; она не
    /// меняется. Результат — всегда новая несжатая читаемая <see cref="Texture2D"/> без mip-уровней, даже если размер
    /// уже подходит; уничтожает её вызывающий. Неверный параметр и цель больше исходного размера —
    /// <see cref="ArgumentException"/>. Синхронно, главный поток.
    /// </remarks>
    public static class TextureExtProcessing
    {
        /// <summary>Уменьшить обе стороны в заданное число раз.</summary>
        /// <param name="source">Исходная текстура.</param>
        /// <param name="factor">Во сколько раз; не меньше 1.</param>
        public static Texture2D Downscale(this Texture source, float factor) =>
            TextureProcessor.Resize(source, ResizePlan.ByFactor(SizeOf(source), factor));

        /// <summary>Сжать до ширины с сохранением пропорций.</summary>
        /// <param name="source">Исходная текстура.</param>
        /// <param name="width">Ширина в пикселях; не больше исходной.</param>
        public static Texture2D DownscaleToWidth(this Texture source, int width) =>
            TextureProcessor.Resize(source, ResizePlan.ToWidth(SizeOf(source), width));

        /// <summary>Сжать до высоты с сохранением пропорций.</summary>
        /// <param name="source">Исходная текстура.</param>
        /// <param name="height">Высота в пикселях; не больше исходной.</param>
        public static Texture2D DownscaleToHeight(this Texture source, int height) =>
            TextureProcessor.Resize(source, ResizePlan.ToHeight(SizeOf(source), height));

        /// <summary>
        /// Сжать до конверта: одна сторона приводится к границе, избыток второй срезается поровну с двух сторон.
        /// Результат — ровно заданного размера, пропорции не искажаются.
        /// </summary>
        /// <param name="source">Исходная текстура.</param>
        /// <param name="width">Ширина в пикселях; не больше исходной.</param>
        /// <param name="height">Высота в пикселях; не больше исходной.</param>
        public static Texture2D DownscaleToEnvelope(this Texture source, int width, int height) =>
            TextureProcessor.Resize(source, ResizePlan.ToEnvelope(SizeOf(source), width, height));

        /// <summary>
        /// Срезать края до сторон, кратных 4. Масштаб прежний, оставшиеся пиксели не меняются.
        /// </summary>
        /// <param name="source">Исходная текстура; стороны не меньше 4 пикселей.</param>
        public static Texture2D CropToMultipleOf4(this Texture source) =>
            TextureProcessor.Resize(source, ResizePlan.ToMultipleOf4(SizeOf(source)));

        /// <summary>Размыть; размер прежний.</summary>
        /// <param name="source">Исходная текстура.</param>
        /// <param name="radius">Сила — радиус размытия в пикселях исходной текстуры; 0 — копия без размытия.</param>
        /// <param name="quality">Гладкость и цена; на силу не влияет.</param>
        public static Texture2D Blur(this Texture source, float radius, BlurQuality quality = BlurQuality.Medium)
        {
            var size = SizeOf(source);
            if (!(radius >= 0f) || float.IsInfinity(radius))
                throw new ArgumentException($"Радиус размытия должен быть не меньше 0, получен {radius}");

            return radius == 0f
                ? TextureProcessor.Resize(source, ResizePlan.Same(size))
                : TextureProcessor.Blur(source, radius, quality);
        }

        private static Vector2Int SizeOf(Texture source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            return new Vector2Int(source.width, source.height);
        }
    }
}
