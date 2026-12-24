#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Providers;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.OnlineShopSystem.Presets
{
    /// <summary>
    /// Редакторная часть: провайдер для редактора, самопроверка настроек и её показ под полями.
    /// </summary>
    internal sealed partial class OnlineShopSettings : ISelfCheck
    {
        [InfoBox("Только для редактора. Заполнен — работает вместо провайдера издания, даже если тот не задан; пусто — " +
                 "работает провайдер издания. В сборке этой настройки нет.\n" +
                 "Подмена издания заменяет ассет целиком, вместе с этим полем: заполнять в каждом варианте.")]
        [SerializeReference]
        private OnlineShopProvider testProvider;

        /// <summary>В редакторе работает площадка издания: она задана, а тестовый провайдер — нет</summary>
        internal bool IsEditionInEditor => provider != null && testProvider == null;

        private IReadOnlyList<SelfCheckIssue> _shownIssues;

        /// <summary>
        /// Самопроверка настроек; ассет не меняется. Незаданный провайдер издания — не ошибка. Замечания провайдеров, если
        /// те умеют себя проверять, входят в общий список.
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);

            // Поле с утраченным классом читается пустым: пустое поле и запись об утрате вместе — провайдер, скорее всего, пропал
            var hasEmptySlot = provider == null || testProvider == null;
            MissingReferenceCheck.Collect(this,
                hasEmptySlot ? SelfCheckIssueKind.Error : SelfCheckIssueKind.Warning, issues);

            if (provider is TestOnlineShopProvider)
                issues.Add(new SelfCheckIssue(nameof(provider), SelfCheckIssueKind.Error,
                    "тестовая площадка вместо площадки издания: в сборке этого класса нет, и покупок за деньги не будет."));

            if (IsEditionInEditor)
                issues.Add(new SelfCheckIssue(nameof(testProvider), SelfCheckIssueKind.Warning,
                    "тестовый провайдер не задан: покупки из редактора пойдут через площадку издания."));

            issues.AddNested(nameof(provider), provider);
            issues.AddNested(nameof(testProvider), testProvider);
            return issues;
        }

        /// <summary>Замечания под полями; самопроверка — один раз до изменения данных</summary>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawSelfCheck()
        {
            _shownIssues ??= SelfCheck();
            SelfCheckBox.Draw(_shownIssues);
        }

        /// <summary>Настройки изменились — показанные замечания устарели</summary>
        private void OnValidate() => _shownIssues = null;
    }
}
#endif
