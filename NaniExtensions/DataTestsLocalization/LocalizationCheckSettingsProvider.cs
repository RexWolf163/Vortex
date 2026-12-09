using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine.UIElements;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Страница <c>Project Settings → Vortex/Data Tests/Localization</c>: исключения проверки «полное совпадение
    /// перевода с исходником» — языки и ключи (<see cref="LocalizationCheckSettings"/>). Поля рисует Odin.
    /// </summary>
    internal sealed class LocalizationCheckSettingsProvider : SettingsProvider
    {
        private const string SettingsPath = "Project/Vortex/Data Tests/Localization";

        private PropertyTree _tree;

        private LocalizationCheckSettingsProvider() : base(SettingsPath, SettingsScope.Project)
        {
        }

        [SettingsProvider]
        private static SettingsProvider Create() =>
            new LocalizationCheckSettingsProvider
            {
                keywords = new[] { "vortex", "data", "tests", "localization", "identical", "untranslated" }
            };

        /// <summary>Открытие страницы: варианты выпадашек собираются заново — подхватывают новые языки и ключи.</summary>
        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            LocalizationCheckSettings.ResetOptions();
            _tree = PropertyTree.Create(LocalizationCheckSettings.instance);
        }

        public override void OnDeactivate()
        {
            _tree?.Dispose();
            _tree = null;
        }

        public override void OnGUI(string searchContext)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Хранятся в ProjectSettings/DataTestsLocalization.asset", EditorStyles.miniLabel);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Полное совпадение перевода с исходником обычно значит «не переведено». Здесь задаётся, где оно " +
                "допустимо: язык — для всех ключей этого языка, ключ — во всех языках. Для исключённых совпадение " +
                "не даёт ни «Совпадает с исходником», ни «Кириллицу».", MessageType.Info);
            EditorGUILayout.Space();

            _tree ??= PropertyTree.Create(LocalizationCheckSettings.instance);
            EditorGUI.BeginChangeCheck();
            _tree.Draw(false);
            if (EditorGUI.EndChangeCheck() | _tree.ApplyChanges())
                LocalizationCheckSettings.instance.SaveToDisk();
        }
    }
}
