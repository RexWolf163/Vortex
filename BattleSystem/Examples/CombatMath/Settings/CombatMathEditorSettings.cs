#if UNITY_EDITOR
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.ImpactRules.Settings;

namespace Vortex.BattleSystem.Examples.CombatMath.Settings
{
    /// <summary>
    /// Результат поиска элемента «Математика боя» в ассете настроек боя — для редактора: состояние, ассет, элемент и
    /// причина, если элемента нет. Общий источник для списка типов урона, их самопроверки и проверки Data Tests.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Читает ассет напрямую, а не через шину боя: шина на недопустимом ассете пишет ошибки в лог при каждом
    /// обращении, а инспектор обращается при каждой отрисовке.</item>
    /// <item>Элемент берётся из ассета при каждом поиске: его могли заменить. Сам ассет помнит
    /// <see cref="SettingsAssetFinder"/>.</item>
    /// <item>Содержимое элемента не проверяет.</item>
    /// </list>
    /// </remarks>
    internal readonly struct CombatMathEditorSettings
    {
        /// <summary>Чем закончился поиск</summary>
        internal enum SearchState
        {
            /// <summary>Нет ассета настроек боя или их несколько</summary>
            NoAsset,

            /// <summary>Ассет есть, элемента в нём нет или его тип не найден</summary>
            NoElement,

            /// <summary>Элемент найден</summary>
            Ready
        }

        private readonly string _assetProblem;

        private CombatMathEditorSettings(SearchState state, BattleSystemBattleSettings asset,
            CombatMathSettings element, string assetProblem)
        {
            State = state;
            Asset = asset;
            Element = element;
            _assetProblem = assetProblem;
        }

        /// <summary>Чем закончился поиск</summary>
        internal SearchState State { get; }

        /// <summary>Ассет настроек боя; <c>null</c> — ассета нет</summary>
        internal BattleSystemBattleSettings Asset { get; }

        /// <summary>Элемент «Математика боя»; <c>null</c>, если состояние — не <see cref="SearchState.Ready"/></summary>
        internal CombatMathSettings Element { get; }

        /// <summary>Почему элемента нет и что сделать; <c>null</c> — элемент найден</summary>
        internal string Problem => State switch
        {
            SearchState.Ready => null,
            SearchState.NoElement =>
                "В настройках боя нет элемента «Математика боя» или его тип не найден: добавьте " +
                $"{nameof(CombatMathSettings)} в слот расширений ассета {nameof(BattleSystemBattleSettings)}.",
            _ => _assetProblem
        };

        /// <summary>Найти элемент; вызывать один раз на действие</summary>
        internal static CombatMathEditorSettings Find()
        {
            var asset = SettingsAssetFinder.Find<BattleSystemBattleSettings>(out var problem);
            if (asset == null)
                return new CombatMathEditorSettings(SearchState.NoAsset, null, null, problem);

            var element = asset.GetExtension<CombatMathSettings>();
            return new CombatMathEditorSettings(element == null ? SearchState.NoElement : SearchState.Ready, asset,
                element, null);
        }
    }
}
#endif
