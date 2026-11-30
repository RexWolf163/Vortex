namespace Vortex.Unity.ResourceSyncSystem.Model.Content
{
    /// <summary>Вид «текстура»: строка записи — base64 байтов картинки PNG или JPG.</summary>
    /// <remarks>
    /// Формат — контракт вида: провайдер этого вида пишет его, вьюшка спрайта его декодирует. Декодирования
    /// и пределов стороны здесь нет.
    /// </remarks>
    public sealed class TextureContent : ResourceContent
    {
        private TextureContent()
        {
        }
    }
}
