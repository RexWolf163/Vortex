using System;
using UnityEngine;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.ResourceSyncSystem.Attributes;
using Vortex.Unity.ResourceSyncSystem.Model.Content;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Attributes;
using Vortex.Unity.UI.UIComponents.Parts;
using Object = UnityEngine.Object;

namespace Vortex.Unity.ResourceSyncSystem.Views
{
    /// <summary>
    /// Показ картинки записи кэша по ключу (base64 PNG или JPG) спрайтом в <see cref="UIComponent"/>: при
    /// готовности кэша — запись или спрайт по умолчанию, затем каждая удача своего ключа.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Владение: у вьюшки своя копия текстуры и спрайта; прежние уничтожаются при замене значения, свои — при
    /// уничтожении вьюшки. Спрайт по умолчанию вьюшке не принадлежит. Цена — память × число вьюшек с одним ключом.
    /// </para>
    /// <para>
    /// Запись не декодировалась — спрайт по умолчанию и предупреждение в лог. То же значение повторно не
    /// декодируется. Неудача запуска ничего не меняет. При выключенном пакете — спрайт по умолчанию.
    /// </para>
    /// <para>
    /// Исключение при показе — ошибка в лог и прерывание этого обновления: показ и владение прежние, подписка
    /// на итоги остаётся.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(UIComponent))]
    public sealed class ResourceSpriteView : MonoBehaviour
    {
        [SerializeField, ResourceKey(typeof(TextureContent)), Tooltip("Ключ провайдера вида «текстура».")]
        private string key;

        [SerializeField, AutoLink]
        private UIComponent uiComponent;

        [SerializeField, UIComponentLink(typeof(UIComponentGraphic), "uiComponent")]
        private int position = -1;

        [SerializeField, Tooltip("Спрайт, пока записи нет или она не декодировалась. Вьюшке не принадлежит.")]
        private Sprite defaultSprite;

        private Texture2D _texture;
        private Sprite _sprite;

        // Последнее обработанное значение (и неудачное); null — показан спрайт по умолчанию
        private string _shownValue;

        private void OnEnable() => ResourceSync.OnReady += OnCacheReady;

        private void OnDisable()
        {
            ResourceSync.OnReady -= OnCacheReady;
            ResourceSync.OnResult -= HandleResult;
        }

        private void OnDestroy() => ReleaseOwn();

        // Подписка — до первого показа: сбой показа не должен оставить вьюшку без обновлений
        private void OnCacheReady()
        {
            ResourceSync.OnResult += HandleResult;
            Show(ResourceSync.TryGet(key, out var value) ? value : null);
        }

        private void HandleResult(ResourceResult result)
        {
            if (result.Value != null && string.Equals(result.Key, key, StringComparison.Ordinal))
                Show(result.Value);
        }

        // Одно обновление показа. Исключение — ошибка в лог и прерывание обновления: показ и состояние прежние,
        // подписка цела
        private void Show(string value)
        {
            try
            {
                ShowValue(value);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[ResourceSync] «{key}»: обновление спрайта прервано исключением — {exception}",
                    this);
            }
        }

        // Состояние (_texture, _sprite, _shownValue) меняется только после удачного Apply
        private void ShowValue(string value)
        {
            if (value == null)
            {
                ShowDefault();
                return;
            }

            if (string.Equals(value, _shownValue, StringComparison.Ordinal))
            {
                Apply(_sprite != null ? _sprite : defaultSprite);
                return;
            }

            if (!TryDecode(value, out var texture, out var sprite))
            {
                Debug.LogWarning($"[ResourceSync] «{key}»: запись ({value.Length} символов) не декодировалась — " +
                                 "спрайт по умолчанию.", this);
                Apply(defaultSprite);
                ReleaseOwn();
                _shownValue = value;
                return;
            }

            try
            {
                Apply(sprite);
            }
            catch
            {
                Release(texture, sprite);
                throw;
            }

            Release(_texture, _sprite);
            _texture = texture;
            _sprite = sprite;
            _shownValue = value;
        }

        private void ShowDefault()
        {
            Apply(defaultSprite);
            ReleaseOwn();
            _shownValue = null;
        }

        private void Apply(Sprite sprite)
        {
            if (position < 0)
                uiComponent.SetSprite(sprite);
            else
                uiComponent.SetSprite(sprite, position);
        }

        private static bool TryDecode(string value, out Texture2D texture, out Sprite sprite)
        {
            texture = null;
            sprite = null;
            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(value);
            }
            catch (FormatException)
            {
                return false;
            }

            var candidate = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool loaded;
            try
            {
                loaded = candidate.LoadImage(bytes, true);
            }
            catch (Exception)
            {
                loaded = false;
            }

            if (!loaded)
            {
                Object.Destroy(candidate);
                return false;
            }

            // Исключение после загрузки — не «не декодировалось», а сбой: текстуру освободить и пробросить
            try
            {
                candidate.wrapMode = TextureWrapMode.Clamp;
                sprite = Sprite.Create(candidate, new Rect(0, 0, candidate.width, candidate.height),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            catch
            {
                Object.Destroy(candidate);
                throw;
            }

            texture = candidate;
            return true;
        }

        private void ReleaseOwn()
        {
            Release(_texture, _sprite);
            _texture = null;
            _sprite = null;
        }

        private static void Release(Texture2D texture, Sprite sprite)
        {
            if (sprite != null)
                Object.Destroy(sprite);
            if (texture != null)
                Object.Destroy(texture);
        }
    }
}
