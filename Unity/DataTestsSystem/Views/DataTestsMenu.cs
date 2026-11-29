using System;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;

namespace Vortex.Unity.DataTestsSystem.Views
{
    /// <summary>
    /// Меню проверок данных <c>Tools/Vortex/Tests</c>. Пакеты проверок объявляют свой пункт
    /// <c>Tools/Vortex/Tests/&lt;Имя&gt;</c> с приоритетом <see cref="ChecksPriority"/> и вызывают
    /// <see cref="RunAndShow{T}"/>.
    /// </summary>
    public static class DataTestsMenu
    {
        /// <summary>Корень меню проверок.</summary>
        public const string Root = "Tools/Vortex/Tests/";

        /// <summary>Приоритет пунктов отдельных проверок (над служебными пунктами).</summary>
        public const int ChecksPriority = 0;

        private const int ServicePriority = 100;

        /// <summary>Запустить проверку типа <typeparamref name="T"/> и показать её отчёт в окне.</summary>
        public static void RunAndShow<T>() where T : IDataCheck
        {
            IDataCheck target = null;
            foreach (var check in DataTestsController.GetChecks())
                if (check is T)
                    target = check;
            if (target == null)
                throw new InvalidOperationException($"[DataTests] Проверка {typeof(T).Name} не найдена.");

            DataTestsController.Run(target);
            DataTestsWindow.Open(target.Id);
        }

        [MenuItem(Root + "Run All", false, ServicePriority)]
        private static void RunAll()
        {
            DataTestsController.RunAll();
            DataTestsWindow.Open(null);
        }

        [MenuItem(Root + "Window", false, ServicePriority + 1)]
        private static void OpenWindow() => DataTestsWindow.Open(null);

        [MenuItem(Root + "Settings", false, ServicePriority + 2)]
        private static void FindSettingsInPackageMenu() => FindSettings();

        /// <summary>
        /// Открыть страницу настроек <see cref="DataTestsSettings"/> в Project Settings.
        /// Тем же методом пользуется кнопка «Настройки» окна.
        /// </summary>
        [MenuItem("Tools/Vortex/Configs/Data Tests Settings")]
        internal static void FindSettings() => SettingsService.OpenProjectSettings(DataTestsSettingsProvider.SettingsPath);
    }
}
