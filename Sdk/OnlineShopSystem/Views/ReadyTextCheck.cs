#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.SelfCheck;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Sdk.OnlineShopSystem.Views
{
    /// <summary>
    /// Проверка <see cref="UIComponent"/>, который показывает готовый текст: локализация у него должна быть выключена,
    /// иначе текст уйдёт в перевод как ключ.
    /// </summary>
    internal static class ReadyTextCheck
    {
        /// <summary>Замечание о включённой локализации: одно и под полем, и в самопроверке</summary>
        internal const string Message = "У UIComponent включена локализация (useLocalization): готовый текст уйдёт в " +
                                        "перевод как ключ и выведется как «##!…!##». Выключите её.";

        /// <summary>Защищённое поле <see cref="UIComponent"/>: <c>nameof</c> из другой сборки недоступен</summary>
        private const string LocalizationField = "useLocalization";

        /// <summary>Локализация включена. Компонент не задан или поле не найдено — <c>false</c></summary>
        /// <param name="component">Компонент готового текста</param>
        internal static bool IsLocalized(UIComponent component) => Read(component) == true;

        /// <summary>Дописать замечание о локализации в конец списка; незаданный компонент не проверяется</summary>
        /// <param name="component">Компонент готового текста</param>
        /// <param name="field">Поле, в котором он задан</param>
        /// <param name="issues">Список, в который дописывается замечание</param>
        internal static void Collect(UIComponent component, string field, List<SelfCheckIssue> issues)
        {
            if (component == null)
                return;

            var isLocalized = Read(component);
            if (isLocalized == null)
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.NoContext,
                    $"У UIComponent не найдено поле «{LocalizationField}» — локализацию не проверить."));
            else if (isLocalized.Value)
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, Message));
        }

        private static bool? Read(UIComponent component)
        {
            if (component == null)
                return null;

            using var serialized = new SerializedObject(component);
            return serialized.FindProperty(LocalizationField)?.boolValue;
        }
    }
}
#endif
