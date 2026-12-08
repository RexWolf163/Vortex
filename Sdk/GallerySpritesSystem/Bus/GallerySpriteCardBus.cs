using UnityEngine;
using Vortex.Sdk.GallerySpritesSystem.Models;

namespace Vortex.Sdk.GallerySpritesSystem.Bus
{
    /// <summary>
    /// Шина показа арт-карточек: на время сеанса игры хранит ссылку на единственного зарегистрированного просмотрщика
    /// (второго отклоняет; снять регистрацию можно только тем же экземпляром) и синхронно передаёт ему просьбы модели
    /// показать и скрыть карточку. Без просмотрщика просьба теряется с предупреждением.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Одновременно зарегистрирован один просмотрщик. Регистрироваться — когда он готов принимать просьбы; снимать —
    /// тем же экземпляром и только если <see cref="Register"/> вернул <c>true</c>. Отклонённый просмотрщик не
    /// становится активным, когда снимают первого, — ему нужно зарегистрироваться заново.
    /// </para>
    /// <para>
    /// Снимать регистрацию обязательно до уничтожения просмотрщика: шина уничтоженный объект не распознаёт — просьбы к
    /// нему упадут, а новый просмотрщик будет отклоняться.
    /// </para>
    /// <para>
    /// Передача синхронная; повторный вход допустим, его последствия — забота просмотрщика. Исключения просмотрщика
    /// проходят наружу как есть. Состояние сбрасывается при входе в Play. Событий нет.
    /// </para>
    /// </remarks>
    public static class GallerySpriteCardBus
    {
        private const string LogTag = "[GallerySpriteCardBus]";

        private static IGallerySpriteCardViewer _viewer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => _viewer = null;

        /// <summary>
        /// Зарегистрировать просмотрщика. Если уже зарегистрирован какой-либо, в том числе этот же, — ошибка в лог,
        /// <c>false</c>, активным остаётся первый.
        /// </summary>
        /// <param name="viewer">Просмотрщик, не <c>null</c>.</param>
        /// <returns><c>true</c>, если просмотрщик стал активным; при <c>false</c> регистрацию не снимать.</returns>
        public static bool Register(IGallerySpriteCardViewer viewer)
        {
            if (_viewer != null)
            {
                Debug.LogError($"{LogTag} Регистрация отклонена: просмотрщик уже зарегистрирован. " +
                               $"Отклонён: {Describe(viewer)}; активен: {Describe(_viewer)}.", viewer as Object);
                return false;
            }

            _viewer = viewer;
            return true;
        }

        /// <summary>
        /// Снять регистрацию. Снимает только зарегистрированный экземпляр; чужой экземпляр или пустой слот — ошибка в
        /// лог, состояние не меняется.
        /// </summary>
        public static void Unregister(IGallerySpriteCardViewer viewer)
        {
            if (!ReferenceEquals(_viewer, viewer))
            {
                Debug.LogError($"{LogTag} Снятие регистрации отклонено: {Describe(viewer)} не зарегистрирован " +
                               $"(активен: {Describe(_viewer)}).", viewer as Object);
                return;
            }

            _viewer = null;
        }

        /// <summary>Передать просмотрщику просьбу модели показать карточку. Нет просмотрщика — предупреждение, просьба теряется.</summary>
        internal static void RequestShow(GallerySpriteCard card)
        {
            var viewer = _viewer;
            if (viewer == null)
            {
                Debug.LogWarning($"{LogTag} Показ карточки «{card.Name}» потерян: " +
                                 "просмотрщик не зарегистрирован.");
                return;
            }

            viewer.Show(card);
        }

        /// <summary>Передать просмотрщику просьбу модели скрыть карточку. Нет просмотрщика — предупреждение, просьба теряется.</summary>
        internal static void RequestHide(GallerySpriteCard card)
        {
            var viewer = _viewer;
            if (viewer == null)
            {
                Debug.LogWarning($"{LogTag} Скрытие карточки «{card.Name}» потеряно: " +
                                 "просмотрщик не зарегистрирован.");
                return;
            }

            viewer.Hide(card);
        }

        private static string Describe(IGallerySpriteCardViewer viewer) =>
            viewer == null ? "нет" : $"{viewer} [{viewer.GetType().Name}]";
    }
}
