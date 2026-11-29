namespace Vortex.Unity.DataTestsSystem.Checks.Addressables
{
    /// <summary>
    /// Одна найденная в YAML ссылка <c>AssetReference</c> (значение <c>m_AssetGUID</c>) с местом, где она лежит.
    /// </summary>
    internal sealed class AssetReferenceOccurrence
    {
        /// <summary>Файл, в котором найдена ссылка.</summary>
        public string AssetPath { get; }

        /// <summary>fileID YAML-документа (компонента, ассета или экземпляра префаба).</summary>
        public long LocalFileId { get; }

        /// <summary>Подпись владельца: тип и имя объекта.</summary>
        public string OwnerLabel { get; }

        /// <summary>Ключ владельца для поиска: имя типа компонента/класса или имя исходного префаба.</summary>
        public string OwnerKey { get; }

        /// <summary>Путь к полю <c>AssetReference</c> внутри владельца.</summary>
        public string PropertyPath { get; }

        /// <summary>Значение <c>m_AssetGUID</c> как есть (может быть пустым).</summary>
        public string Guid { get; }

        /// <summary>Фрагмент распознан не полностью; причина — в <see cref="Note"/>.</summary>
        public bool Malformed { get; }

        /// <summary>Пояснение (что не распознано, цель переопределения и т.п.); может быть пустым.</summary>
        public string Note { get; }

        public AssetReferenceOccurrence(string assetPath, long localFileId, string ownerLabel, string ownerKey,
            string propertyPath, string guid, bool malformed, string note)
        {
            AssetPath = assetPath;
            LocalFileId = localFileId;
            OwnerLabel = ownerLabel ?? string.Empty;
            OwnerKey = ownerKey ?? OwnerLabel;
            PropertyPath = propertyPath ?? string.Empty;
            Guid = guid ?? string.Empty;
            Malformed = malformed;
            Note = note ?? string.Empty;
        }
    }
}
