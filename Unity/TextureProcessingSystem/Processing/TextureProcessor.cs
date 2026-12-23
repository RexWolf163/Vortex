using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Vortex.Unity.TextureProcessingSystem
{
    /// <summary>
    /// Проходы обработки на видеокарте и чтение результата.
    /// </summary>
    /// <remarks>
    /// Сжатие и размытие считаются в цвете, умноженном на прозрачность, с половинной точностью: на прозрачных краях нет
    /// тёмной каймы. Уменьшение усредняет все попавшие в пиксель исходные пиксели, поэтому рябь не появляется.
    /// </remarks>
    internal static class TextureProcessor
    {
        private const string ShaderPath = "VortexTextureProcessing";

        private const int PassPremultiply = 0;
        private const int PassArea = 1;
        private const int PassGauss = 2;
        private const int PassUnpremultiply = 3;

        private static readonly int AxisId = Shader.PropertyToID("_Axis");
        private static readonly int TargetSizeId = Shader.PropertyToID("_TargetSize");
        private static readonly int SigmaId = Shader.PropertyToID("_Sigma");

        private static Material _material;

        /// <summary>Сжать и срезать края по расчёту.</summary>
        public static Texture2D Resize(Texture source, ResizePlan plan)
        {
            var isUnscaled = plan.Scaled.x == source.width && plan.Scaled.y == source.height;
            return Run(source, plan.Scaled, plan.Crop, output =>
            {
                if (isUnscaled)
                {
                    Graphics.Blit(source, output);
                    return;
                }

                var premultiplied = Premultiply(source);
                var scaled = Downscale(premultiplied, plan.Scaled);
                Graphics.Blit(scaled, output, GetMaterial(), PassUnpremultiply);
                RenderTexture.ReleaseTemporary(scaled);
            });
        }

        /// <summary>
        /// Размыть по Гауссу. Сильное размытие считается на уменьшенной картинке; размытие, которое добавляют само
        /// уменьшение и обратное растягивание, вычитается — итоговая сила от качества не зависит.
        /// </summary>
        public static Texture2D Blur(Texture source, float radius, BlurQuality quality)
        {
            var size = new Vector2Int(source.width, source.height);
            var sigma = radius * 0.5f;
            var reduction = Mathf.Max(1f, sigma / WorkingSigma(quality));
            var working = new Vector2Int(Mathf.Max(1, Mathf.RoundToInt(size.x / reduction)),
                Mathf.Max(1, Mathf.RoundToInt(size.y / reduction)));

            return Run(source, size, new RectInt(Vector2Int.zero, size), output =>
            {
                var reduced = Downscale(Premultiply(source), working);
                var horizontal = Gauss(reduced, Vector2.right, SigmaAt(sigma, (float)size.x / working.x));
                var vertical = Gauss(horizontal, Vector2.up, SigmaAt(sigma, (float)size.y / working.y));
                Graphics.Blit(vertical, output, GetMaterial(), PassUnpremultiply);
                RenderTexture.ReleaseTemporary(vertical);
            });
        }

        /// <summary>Отрисовать результат, прочитать область и вернуть состояние рендера.</summary>
        private static Texture2D Run(Texture source, Vector2Int size, RectInt crop, Action<RenderTexture> draw)
        {
            var isSrgb = GraphicsFormatUtility.IsSRGBFormat(source.graphicsFormat);
            var previousActive = RenderTexture.active;
            var previousWrite = GL.sRGBWrite;
            var output = RenderTexture.GetTemporary(size.x, size.y, 0, RenderTextureFormat.ARGB32,
                isSrgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            try
            {
                GL.sRGBWrite = isSrgb && QualitySettings.activeColorSpace == ColorSpace.Linear;
                draw(output);

                // Проходы переключают active на свои цели — читать из итоговой явно
                RenderTexture.active = output;
                var result = new Texture2D(crop.width, crop.height, TextureFormat.RGBA32, false, !isSrgb)
                {
                    wrapMode = source.wrapMode,
                    filterMode = source.filterMode
                };
                result.ReadPixels(new Rect(crop.x, crop.y, crop.width, crop.height), 0, 0);
                result.Apply(false);
                return result;
            }
            finally
            {
                GL.sRGBWrite = previousWrite;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(output);
            }
        }

        private static RenderTexture Premultiply(Texture source)
        {
            var target = GetWorking(source.width, source.height);
            Graphics.Blit(source, target, GetMaterial(), PassPremultiply);
            return target;
        }

        /// <summary>Уменьшить усреднением по площади, по осям отдельно. Исходная рабочая текстура освобождается.</summary>
        private static RenderTexture Downscale(RenderTexture source, Vector2Int size)
        {
            var horizontal = Area(source, Vector2.right, size.x, new Vector2Int(size.x, source.height));
            return Area(horizontal, Vector2.up, size.y, size);
        }

        private static RenderTexture Area(RenderTexture source, Vector2 axis, int targetSize, Vector2Int size)
        {
            if (source.width == size.x && source.height == size.y)
                return source;

            var material = GetMaterial();
            material.SetVector(AxisId, axis);
            material.SetFloat(TargetSizeId, targetSize);
            return Pass(source, size, material, PassArea);
        }

        private static RenderTexture Gauss(RenderTexture source, Vector2 axis, float sigma)
        {
            var material = GetMaterial();
            material.SetVector(AxisId, axis);
            material.SetFloat(SigmaId, sigma);
            return Pass(source, new Vector2Int(source.width, source.height), material, PassGauss);
        }

        private static RenderTexture Pass(RenderTexture source, Vector2Int size, Material material, int pass)
        {
            var target = GetWorking(size.x, size.y);
            Graphics.Blit(source, target, material, pass);
            RenderTexture.ReleaseTemporary(source);
            return target;
        }

        private static RenderTexture GetWorking(int width, int height)
        {
            var texture = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGBHalf,
                RenderTextureReadWrite.Linear);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            return texture;
        }

        // Размытие на уменьшенной картинке: чем больше остаётся на долю Гаусса, тем глаже и дороже
        private static float WorkingSigma(BlurQuality quality) => quality switch
        {
            BlurQuality.Low => 2f,
            BlurQuality.Medium => 4f,
            BlurQuality.High => 8f,
            _ => throw new ArgumentException($"Неизвестное качество размытия: {quality}")
        };

        // Усреднение по площади даёт дисперсию r²/12, билинейное растягивание — r²/6; вместе r²/4
        private static float SigmaAt(float sigma, float reduction)
        {
            var own = reduction > 1f ? reduction * reduction * 0.25f : 0f;
            return Mathf.Max(0.001f, Mathf.Sqrt(Mathf.Max(0f, sigma * sigma - own)) / reduction);
        }

        private static Material GetMaterial()
        {
            if (_material != null)
                return _material;

            var shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null)
                throw new InvalidOperationException($"Шейдер обработки текстур не найден: Resources/{ShaderPath}");

            return _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
    }
}
