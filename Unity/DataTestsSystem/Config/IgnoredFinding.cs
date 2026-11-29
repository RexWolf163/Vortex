using System;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Unity.DataTestsSystem.Config
{
    /// <summary>
    /// Подтверждённое отклонение: находка проверки, которую разработчик признал допустимой. Хранится в
    /// <see cref="DataTestsSettings"/>. Сопоставляется с находками по <see cref="CheckId"/> и <see cref="Key"/>;
    /// остальные поля — снимок для показа во вкладке отклонений, когда отчёта нет.
    /// </summary>
    /// <remarks>
    /// Неизменяемая: смена признака «устарело» — новый экземпляр (<see cref="WithStale"/>).
    /// </remarks>
    [Serializable]
    public sealed class IgnoredFinding
    {
        [SerializeField] private string checkId;
        [SerializeField] private string key;
        [SerializeField] private string categoryTitle;
        [SerializeField] private string assetPath;
        [SerializeField] private string ownerLabel;
        [SerializeField] private string ownerKey;
        [SerializeField] private string propertyPath;
        [SerializeField] private string target;
        [SerializeField] private string addedAt;
        [SerializeField] private bool stale;
        [SerializeField] private string staleSince;

        /// <summary>Id проверки.</summary>
        public string CheckId => checkId;

        /// <summary><see cref="CheckFinding.Key"/> находки.</summary>
        public string Key => key;

        /// <summary>Название категории на момент подтверждения.</summary>
        public string CategoryTitle => categoryTitle;

        /// <summary>Файл находки.</summary>
        public string AssetPath => assetPath;

        /// <summary>Подпись владельца.</summary>
        public string OwnerLabel => ownerLabel;

        /// <summary>Ключ владельца для поиска (<see cref="FindingLocation.OwnerKey"/>).</summary>
        public string OwnerKey => ownerKey;

        /// <summary>Поле.</summary>
        public string PropertyPath => propertyPath;

        /// <summary>Цель на момент подтверждения.</summary>
        public string Target => target;

        /// <summary>Когда подтверждено (локальное время, <c>yyyy-MM-dd HH:mm</c>).</summary>
        public string AddedAt => addedAt;

        /// <summary>При последней проверке такой находки не было — отклонение, возможно, устарело.</summary>
        public bool Stale => stale;

        /// <summary>Время проверки, на которой находка впервые не нашлась; пусто, если не устарело.</summary>
        public string StaleSince => staleSince;

        public IgnoredFinding(string checkId, CheckFinding finding, string categoryTitle, DateTime addedAt)
        {
            if (string.IsNullOrEmpty(checkId))
                throw new ArgumentException("Id проверки не задан.", nameof(checkId));
            if (finding == null)
                throw new ArgumentNullException(nameof(finding));

            this.checkId = checkId;
            key = finding.Key;
            this.categoryTitle = categoryTitle ?? finding.CategoryId;
            assetPath = finding.Location.AssetPath;
            ownerLabel = finding.Location.OwnerLabel;
            ownerKey = finding.Location.OwnerKey;
            propertyPath = finding.Location.PropertyPath;
            target = string.IsNullOrEmpty(finding.TargetAssetPath) ? finding.Target : finding.TargetAssetPath;
            this.addedAt = addedAt.ToString("yyyy-MM-dd HH:mm");
            stale = false;
            staleSince = string.Empty;
        }

        private IgnoredFinding(IgnoredFinding source, bool stale, string staleSince)
        {
            checkId = source.checkId;
            key = source.key;
            categoryTitle = source.categoryTitle;
            assetPath = source.assetPath;
            ownerLabel = source.ownerLabel;
            ownerKey = source.ownerKey;
            propertyPath = source.propertyPath;
            target = source.target;
            addedAt = source.addedAt;
            this.stale = stale;
            this.staleSince = staleSince ?? string.Empty;
        }

        /// <summary>Копия с признаком «устарело»; при снятии признака время сбрасывается.</summary>
        public IgnoredFinding WithStale(bool isStale, DateTime checkedAt) =>
            new(this, isStale, isStale ? checkedAt.ToString("yyyy-MM-dd HH:mm") : string.Empty);
    }
}
