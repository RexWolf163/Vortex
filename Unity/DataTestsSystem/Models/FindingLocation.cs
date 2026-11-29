using System;

namespace Vortex.Unity.DataTestsSystem.Models
{
    /// <summary>
    /// Место, где лежит проверенное значение: файл ассета, объект внутри файла и путь к полю.
    /// </summary>
    public sealed class FindingLocation
    {
        /// <summary>Путь файла от корня проекта (<c>Assets/...</c>).</summary>
        public string AssetPath { get; }

        /// <summary>Локальный fileID объекта внутри файла; 0 — объект не определён.</summary>
        public long LocalFileId { get; }

        /// <summary>Подпись владельца: тип компонента/класса и имя объекта.</summary>
        public string OwnerLabel { get; }

        /// <summary>
        /// Ключ владельца для поиска (обычно имя типа компонента): то, что копируется кликом по владельцу.
        /// </summary>
        public string OwnerKey { get; }

        /// <summary>Путь к полю внутри владельца.</summary>
        public string PropertyPath { get; }

        /// <summary>Номер строки в текстовом файле (с 1); 0 — строка не определена.</summary>
        public int Line { get; }

        /// <param name="ownerKey">Ключ для поиска; null — совпадает с <paramref name="ownerLabel"/>.</param>
        /// <param name="line">Номер строки в текстовом файле (с 1); 0 — не определена.</param>
        public FindingLocation(string assetPath, long localFileId, string ownerLabel, string propertyPath,
            string ownerKey = null, int line = 0)
        {
            if (string.IsNullOrEmpty(assetPath))
                throw new ArgumentException("Путь ассета не задан.", nameof(assetPath));

            AssetPath = assetPath;
            LocalFileId = localFileId;
            OwnerLabel = ownerLabel ?? string.Empty;
            OwnerKey = ownerKey ?? OwnerLabel;
            PropertyPath = propertyPath ?? string.Empty;
            Line = line < 0 ? 0 : line;
        }
    }
}
