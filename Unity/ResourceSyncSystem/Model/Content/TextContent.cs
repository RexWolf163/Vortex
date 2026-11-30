namespace Vortex.Unity.ResourceSyncSystem.Model.Content
{
    /// <summary>Вид «текст»: строка записи показывается как есть.</summary>
    /// <remarks>Кодировку тела ответа и разбор выбирает провайдер, а не вид.</remarks>
    public sealed class TextContent : ResourceContent
    {
        private TextContent()
        {
        }
    }
}
