using System;
using UnityEngine;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.UIs.SaveLoad.Handlers;
using Vortex.Unity.SaveSystem.Presets;
using Vortex.Unity.TextureProcessingSystem;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.UIs.SaveLoad
{
    /// <summary>
    /// Превью сейва — метаблок <see cref="MetaKey"/> сводки. На каждом запросе сохранения снимает экран
    /// (<see cref="CameraCaptureHandler"/>) и записывает снимок в метаданные запроса; места сохранения превью не
    /// снимают. Снимок — кадр момента запроса, даже если сохранение исполнится позже из очереди.
    ///
    /// Снимок требует конца кадра: точка сохранения обязана дождаться его перед <c>SaveController.Save</c> —
    /// событие запроса (<c>OnSaveRequest</c>) вызывается синхронно внутри <c>Save</c>.
    ///
    /// Старая форма — превью в имени сейва через <see cref="Divider"/> — устарела, но читается для сейвов,
    /// записанных до перехода на метаданные.
    /// </summary>
    public static class SavePreviewController
    {
        /// <summary>
        /// Ключ метаблока превью
        /// </summary>
        public const string MetaKey = SaveSettings.PreviewMetaKey;

        private const string Divider = "||";

        /// <summary>
        /// Наибольшая ширина снимка в пикселях; высота — по пропорциям экрана
        /// </summary>
        private const int MaxWidth = 960;

        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            SaveController.OnSaveRequest -= AddPreview;
            SaveController.OnSaveRequest += AddPreview;
        }

        /// <summary>
        /// Снимок экрана в метаданные запроса сохранения. Нет активных слоёв захвата — сейв без превью.
        /// Метаблок выключен в <see cref="SaveSettings"/> — снимок не делается: драйвер всё равно его отбросит.
        /// </summary>
        private static void AddPreview()
        {
            if (!SaveSettings.IsMetaEnabled(MetaKey))
                return;

            var texture = CameraCaptureHandler.Capture();
            if (texture == null)
                return;

            try
            {
                var base64 = EncodePreview(texture);
                if (base64 != null)
                    SaveController.AddMeta(MetaKey, base64);
            }
            finally
            {
                Object.Destroy(texture);
            }
        }

        /// <summary>
        /// Кодирование превью в строку метаблока. Снимок шире <see cref="MaxWidth"/> сжимается до этой ширины,
        /// остальные кодируются как есть. Переданная текстура не меняется и остаётся вызывающему.
        /// </summary>
        private static string EncodePreview(Texture2D preview)
        {
            if (preview.width <= MaxWidth)
                return preview.TextureToBase64(TextureEncodingRules.JPEGHigh);

            var downscaled = preview.DownscaleToWidth(MaxWidth);
            try
            {
                return downscaled.TextureToBase64(TextureEncodingRules.JPEGHigh);
            }
            finally
            {
                Object.Destroy(downscaled);
            }
        }

        /// <summary>
        /// Получение превью для сейва: из метаданных, для старых сейвов — из имени. Текстура недоступна для чтения
        /// на процессоре; уничтожает её вызывающий.
        /// </summary>
        /// <param name="summary"></param>
        /// <returns><c>null</c> — превью нет или оно негодное (причина — в логе)</returns>
        public static Texture2D GetPreview(SaveSummary summary)
        {
            var base64 = summary.GetMeta(MetaKey) ?? GetLegacyPreview(summary);
            if (base64 == null)
                return null;
            if (base64.TryGetTexture(out var texture, out var error))
                return texture;

            Debug.LogError($"[SavePreviewController] Превью сейва «{summary.GetSavePureName()}» от {summary.Date:u} " +
                           $"не прочитано: {error}");
            return null;
        }

        /// <summary>
        /// Получение чистого имени сейва. У новых сейвов имя уже чистое; у старых превью отрезается.
        /// </summary>
        /// <param name="summary"></param>
        /// <returns></returns>
        public static string GetSavePureName(this SaveSummary summary)
        {
            var ar = summary.Name.Split(Divider);
            return ar[0];
        }

        /// <summary>
        /// Формирование имени сейва с заложенными данными превью. Оставлено для совместимости, будет удалено через
        /// несколько мажорных версий.
        /// </summary>
        /// <param name="preview"></param>
        /// <param name="name"></param>
        [Obsolete("Превью пишется в метаданные сводки (метаблок \"" + MetaKey + "\") автоматически на начале " +
                  "сохранения. Превью в имени читается только для старых сейвов. Метод оставлен для совместимости " +
                  "и будет удалён через несколько мажорных версий.")]
        public static string GetSaveNameWithPreview(Texture2D preview, string name) =>
            $"{name.Replace(Divider, "")}{Divider}{EncodePreview(preview)}";

        /// <summary>
        /// Превью старой формы — base64 в имени после <see cref="Divider"/>; null, если его нет.
        /// </summary>
        private static string GetLegacyPreview(SaveSummary summary)
        {
            var ar = summary.Name.Split(Divider);
            return ar.Length == 2 ? ar[1] : null;
        }
    }
}
