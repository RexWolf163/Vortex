#if USING_VORTEX_RESOURCE_SYNC
using System;
using Vortex.Unity.ResourceSyncSystem.Model.Content;

namespace Vortex.Unity.ResourceSyncSystem.Providers
{
    /// <summary>
    /// Провайдер вида «словарь» из комплекта: тело ответа — словарь «строка → строка», запись — строка
    /// в формате сериализатора Vortex (правила — <see cref="DictionaryProvider{TContent}"/>).
    /// </summary>
    /// <remarks>Картинки в файлы по умолчанию не выносятся: переключатель <c>storeImagesInFiles</c>.</remarks>
    [Serializable]
    public sealed class DictionaryContentProvider : DictionaryProvider<DictionaryContent>
    {
    }
}
#endif
