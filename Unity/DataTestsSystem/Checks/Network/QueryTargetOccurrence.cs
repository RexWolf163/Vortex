namespace Vortex.Unity.DataTestsSystem.Checks.Network
{
    /// <summary>Поле <c>QueryTarget</c>, найденное в файле, и записанное в нём имя хоста.</summary>
    internal sealed class QueryTargetOccurrence
    {
        /// <summary>Путь файла от корня проекта.</summary>
        public string AssetPath { get; }

        /// <summary>fileID объекта-владельца в файле.</summary>
        public long FileId { get; }

        /// <summary>Подпись владельца.</summary>
        public string OwnerLabel { get; }

        /// <summary>Ключ владельца для поиска (имя типа или префаба).</summary>
        public string OwnerKey { get; }

        /// <summary>Путь поля <c>QueryTarget</c> внутри владельца.</summary>
        public string FieldPath { get; }

        /// <summary>Имя хоста; <c>null</c> — пусто.</summary>
        public string Host { get; }

        /// <summary>Номер строки в файле (с 1).</summary>
        public int Line { get; }

        /// <summary>Пояснение к месту (переопределение, тип не определён); может быть <c>null</c>.</summary>
        public string Note { get; }

        public QueryTargetOccurrence(string assetPath, long fileId, string ownerLabel, string ownerKey,
            string fieldPath, string host, int line, string note)
        {
            AssetPath = assetPath;
            FileId = fileId;
            OwnerLabel = ownerLabel;
            OwnerKey = ownerKey;
            FieldPath = fieldPath;
            Host = string.IsNullOrEmpty(host) ? null : host;
            Line = line;
            Note = note;
        }
    }
}
