using System;

namespace Vortex.Unity.DataTestsSystem.Models
{
    /// <summary>
    /// Одно проверенное значение и вердикт по нему.
    /// </summary>
    public sealed class CheckFinding
    {
        /// <summary>Где лежит значение.</summary>
        public FindingLocation Location { get; }

        /// <summary>Что проверялось, в виде строки (GUID ассета, ключ локализации и т.п.); может быть пустым.</summary>
        public string Target { get; }

        /// <summary>Путь ассета, на который указывает значение; пусто, если не резолвится или это не ассет.</summary>
        public string TargetAssetPath { get; }

        /// <summary>Id категории из <see cref="CheckReport.Categories"/>.</summary>
        public string CategoryId { get; }

        /// <summary>Пояснение к вердикту; может быть пустым.</summary>
        public string Details { get; }

        /// <summary>
        /// Устойчивый ключ находки для подтверждённых отклонений: категория + файл + объект + владелец + поле.
        /// Цель и пояснение в ключ не входят — правка текста или ссылки не отвязывает отклонение.
        /// Вычисляется при обращении: отчёты бывают на сотни тысяч находок, хранить ключ в каждой дорого.
        /// </summary>
        public string Key =>
            $"{CategoryId}|{Location.AssetPath}|{Location.LocalFileId}|{Location.OwnerKey}|{Location.PropertyPath}";

        public CheckFinding(FindingLocation location, string target, string targetAssetPath, string categoryId,
            string details = null)
        {
            if (string.IsNullOrEmpty(categoryId))
                throw new ArgumentException("Категория находки не задана.", nameof(categoryId));

            Location = location ?? throw new ArgumentNullException(nameof(location));
            Target = target ?? string.Empty;
            TargetAssetPath = targetAssetPath ?? string.Empty;
            CategoryId = categoryId;
            Details = details ?? string.Empty;
        }
    }
}
