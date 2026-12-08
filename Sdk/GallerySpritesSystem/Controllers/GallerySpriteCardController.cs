using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Sdk.GallerySpritesSystem.Models;

namespace Vortex.Sdk.GallerySpritesSystem.Controllers
{
    /// <summary>
    /// Контроллер жизненного цикла полноэкранной картинки арт-карточки: загружает картинку через копию указателя в
    /// модели и отдаёт её либо сообщает сбой исключением через задачу; освобождает загруженную картинку. Своего
    /// состояния не держит.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Грузить и освобождать картинку — только через эти методы. Указатель пресета контроллер не трогает.
    /// </para>
    /// <para>
    /// Модель одна на всех потребителей, и указатель у неё один: одновременно загружать его должен один держатель —
    /// иначе освобождение одним выгрузит картинку у другого (у ленивой подгрузки).
    /// </para>
    /// </remarks>
    public static class GallerySpriteCardController
    {
        /// <summary>
        /// Загрузить полноэкранную картинку карточки. Синхронно не бросает: все ошибки приходят через задачу.
        /// </summary>
        /// <param name="card">Карточка, не <c>null</c>.</param>
        /// <param name="ct">Отмена ожидания; без отмены — <see cref="CancellationToken.None"/>.</param>
        /// <returns>Загруженная картинка, не <c>null</c>.</returns>
        /// <exception cref="InvalidOperationException">Указатель на картинку не задан или вернул пустую картинку.</exception>
        /// <exception cref="OperationCanceledException">Ожидание отменено.</exception>
        /// <remarks>
        /// <para>
        /// Прочие сбои загрузки ассета приходят как есть.
        /// </para>
        /// <para>
        /// Отмена не гарантирует исключение и не прерывает загрузку досрочно: прямая ссылка игнорирует токен; ленивая
        /// подгрузка отдаёт уже загруженное или лежащее в кэше без проверки токена, а новую загрузку отменённый вызов
        /// ждёт до конца и только потом получает <see cref="OperationCanceledException"/>. Поэтому после
        /// <c>await</c> держатель сверяет, актуальна ли карточка, и освобождает устаревший результат.
        /// </para>
        /// <para>
        /// Повторная загрузка без освобождения у ленивой подгрузки пишет предупреждение и отдаёт тот же экземпляр, у
        /// прямой ссылки — молча.
        /// </para>
        /// </remarks>
        public static async UniTask<Sprite> LoadFullscreenAsync(this GallerySpriteCard card, CancellationToken ct)
        {
            var handle = card.Fullscreen;
            if (handle == null)
                throw new InvalidOperationException(
                    $"{nameof(GallerySpriteCardController)}.{nameof(LoadFullscreenAsync)}: у карточки «{card.Name}» " +
                    "не задан указатель на полноэкранную картинку — задайте его в пресете " +
                    "(ленивая подгрузка в проекте без пакета Addressables тоже даёт пустой указатель).");

            var sprite = await handle.LoadAsync(ct);
            if (sprite == null)
                throw new InvalidOperationException(
                    $"{nameof(GallerySpriteCardController)}.{nameof(LoadFullscreenAsync)}: полноэкранная картинка " +
                    $"карточки «{card.Name}» пуста — указатель вернул null; проверьте ссылку в пресете.");

            return sprite;
        }

        /// <summary>
        /// Освободить полноэкранную картинку карточки. Повторяемо; если указатель не задан — ничего не делает; у
        /// прямой ссылки всегда ничего не делает.
        /// </summary>
        /// <param name="card">Карточка, не <c>null</c>.</param>
        /// <remarks>
        /// Во время незавершённой загрузки ленивой подгрузки ничего не делает: удержание такой загрузки снимает только
        /// отмена её токена — кэш откатывает его сам. Освобождать — то, что загрузка вернула.
        /// </remarks>
        public static void ReleaseFullscreen(this GallerySpriteCard card) => card.Fullscreen?.Release();
    }
}
