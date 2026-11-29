using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Категории проверки локализации. Порядок объявления — порядок фильтров в окне.
    /// </summary>
    internal static class LocalizationCategories
    {
        public const string Ok = "ok";
        public const string StaleDocument = "stale-document";
        public const string IdHash = "id-hash";
        public const string Missing = "missing";
        public const string OrphanDocument = "orphan-document";
        public const string OrphanKey = "orphan-key";
        public const string VortexAsset = "vortex-asset";
        public const string Markup = "markup";
        public const string Encoding = "encoding";
        public const string Cyrillic = "cyrillic";
        public const string Untranslated = "untranslated";
        public const string Structure = "structure";
        public const string DuplicateKey = "duplicate-key";
        public const string Unparsed = "unparsed";

        public static readonly FindingCategory[] All =
        {
            new(Ok, "OK", FindingSeverity.Ok),
            new(StaleDocument, "Документ устарел", FindingSeverity.Error),
            new(IdHash, "id ≠ хэш текста", FindingSeverity.Error),
            new(Missing, "Нет перевода", FindingSeverity.Error),
            new(OrphanDocument, "Документ без оригинала", FindingSeverity.Warning),
            new(OrphanKey, "Ключ без оригинала", FindingSeverity.Warning),
            new(VortexAsset, "Vortex-ассет устарел", FindingSeverity.Error),
            new(Markup, "Разметка", FindingSeverity.Error),
            new(Encoding, "Кодировка", FindingSeverity.Error),
            new(Cyrillic, "Кириллица", FindingSeverity.Error),
            new(Untranslated, "Совпадает с исходником", FindingSeverity.Warning),
            new(Structure, "Структура", FindingSeverity.Error),
            new(DuplicateKey, "Дубль ключа", FindingSeverity.Error),
            new(Unparsed, "Не разобрано", FindingSeverity.Warning),
        };
    }
}
