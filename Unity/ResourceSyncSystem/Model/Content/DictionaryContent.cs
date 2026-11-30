namespace Vortex.Unity.ResourceSyncSystem.Model.Content
{
    /// <summary>
    /// Вид «словарь»: строка записи — непустой словарь «строка → строка» в формате сериализатора Vortex
    /// (<c>SerializeProperties</c>), без пустых значений.
    /// </summary>
    /// <remarks>
    /// Формат — контракт вида: провайдер этого вида пишет его, вьюшка разбирает через
    /// <c>DeserializeProperties&lt;Dictionary&lt;string, string&gt;&gt;</c>. Смысл ключей (например, «язык → перевод»)
    /// задаёт вьюшка, не вид.
    /// </remarks>
    public sealed class DictionaryContent : ResourceContent
    {
        private DictionaryContent()
        {
        }
    }
}
