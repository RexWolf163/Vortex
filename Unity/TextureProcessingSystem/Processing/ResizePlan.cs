using System;
using UnityEngine;

namespace Vortex.Unity.TextureProcessingSystem
{
    /// <summary>
    /// Итоговый размер картинки: до какого размера сжать и какую область оставить. Единственное место расчёта — им
    /// пользуются и операции, и окно редактора.
    /// </summary>
    /// <remarks>
    /// Размеры округляются до ближайшего целого (половина — вверх), минимум 1 пиксель. Увеличение и неверные
    /// параметры — <see cref="ArgumentException"/>.
    /// </remarks>
    internal readonly struct ResizePlan
    {
        private const int Multiple = 4;

        /// <summary>Размер всей картинки после сжатия, до срезания краёв.</summary>
        public readonly Vector2Int Scaled;

        /// <summary>Оставляемая область сжатой картинки; начало — слева снизу.</summary>
        public readonly RectInt Crop;

        /// <summary>Итоговый размер к исходному по масштабу, без учёта срезания: 1 — масштаб прежний.</summary>
        public readonly float Scale;

        private ResizePlan(Vector2Int scaled, Vector2Int result, double scale)
        {
            Scaled = scaled;
            // Избыток поровну с двух сторон; лишний пиксель — справа и сверху
            Crop = new RectInt((scaled.x - result.x) / 2, (scaled.y - result.y) / 2, result.x, result.y);
            Scale = (float)scale;
        }

        /// <summary>Итоговый размер.</summary>
        public Vector2Int Result => Crop.size;

        /// <summary>Без изменений: размер оставить прежним.</summary>
        public static ResizePlan Same(Vector2Int source) => new(source, source, 1);

        /// <summary>Уменьшить обе стороны в <paramref name="factor"/> раз.</summary>
        public static ResizePlan ByFactor(Vector2Int source, float factor)
        {
            if (!(factor >= 1f) || float.IsInfinity(factor))
                throw new ArgumentException($"Коэффициент уменьшения должен быть не меньше 1, получен {factor}");

            var scale = 1d / factor;
            return ByScale(source, new Vector2Int(Round(source.x * scale), Round(source.y * scale)), scale);
        }

        /// <summary>Сжать до ширины с сохранением пропорций.</summary>
        public static ResizePlan ToWidth(Vector2Int source, int width)
        {
            CheckTarget(source.x, width, "Ширина");
            var scale = (double)width / source.x;
            return ByScale(source, new Vector2Int(width, Round(source.y * scale)), scale);
        }

        /// <summary>Сжать до высоты с сохранением пропорций.</summary>
        public static ResizePlan ToHeight(Vector2Int source, int height)
        {
            CheckTarget(source.y, height, "Высота");
            var scale = (double)height / source.y;
            return ByScale(source, new Vector2Int(Round(source.x * scale), height), scale);
        }

        /// <summary>Сжать до касания границ одной стороной, избыток второй срезать.</summary>
        public static ResizePlan ToEnvelope(Vector2Int source, int width, int height)
        {
            CheckTarget(source.x, width, "Ширина");
            CheckTarget(source.y, height, "Высота");
            var scale = Math.Max((double)width / source.x, (double)height / source.y);
            var scaled = new Vector2Int(Math.Max(width, Round(source.x * scale)),
                Math.Max(height, Round(source.y * scale)));
            return new ResizePlan(scaled, new Vector2Int(width, height), scale);
        }

        /// <summary>Срезать края до сторон, кратных 4.</summary>
        public static ResizePlan ToMultipleOf4(Vector2Int source)
        {
            if (source.x < Multiple || source.y < Multiple)
                throw new ArgumentException($"Картинка {source.x}x{source.y} меньше {Multiple} пикселей по стороне");

            return new ResizePlan(source, new Vector2Int(source.x - source.x % Multiple, source.y - source.y % Multiple), 1);
        }

        private static ResizePlan ByScale(Vector2Int source, Vector2Int result, double scale) =>
            new(result, result, result == source ? 1 : scale);

        private static void CheckTarget(int source, int target, string side)
        {
            if (target < 1)
                throw new ArgumentException($"{side} должна быть не меньше 1, получено {target}");
            if (target > source)
                throw new ArgumentException($"{side} {target} больше исходной {source}: увеличение не поддерживается");
        }

        private static int Round(double value) => Math.Max(1, (int)Math.Floor(value + 0.5));
    }
}
