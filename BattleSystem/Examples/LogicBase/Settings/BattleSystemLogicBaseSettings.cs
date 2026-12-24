using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.CoreAssetsSystem;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.LogicBase.Settings
{
    /// <summary>
    /// Настройки Logic base — одни на проект: поведение валидатора итога кадра при нарушении контракта лимита ресурса
    /// (ресурс выше ограничителя, а в кадре его никто не менял — урезать нечем).
    /// </summary>
    /// <remarks>
    /// Ассет создаётся автоматически в <c>Resources/Settings</c> по имени типа (маркер <see cref="ICoreAsset"/>) — имя
    /// типа заморожено. В игре не меняется; флаг читает только валидатор пакета. Варианты флага для разных видов сборок
    /// подменяет AssetSwap целым файлом ассета.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemLogicBaseSettings), menuName = "Vortex/Settings/Battle Logic Base")]
    public sealed partial class BattleSystemLogicBaseSettings : ScriptableObject, ICoreAsset
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
#if UNITY_EDITOR
        /// <summary>Самопроверка для Data Tests: ассет в папках <c>Resources</c> должен быть один.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => SelfCheckResourcesDuplicates.Check(this);
#endif

        /// <summary>Путь ассета внутри Resources</summary>
        public const string ResourcePath = "Settings/" + nameof(BattleSystemLogicBaseSettings);

        /// <summary>Строгий режим по умолчанию: нарушение — яркий сбой в редакторе и на тестах</summary>
        internal const bool DefaultStrict = true;

        [SerializeField, InfoBox("@strict ? " +
                                 "\"Строго: нарушение контракта лимита — исключение, сбой расчёта.\" : " +
                                 "\"Мягко: нарушение контракта лимита — ошибка в лог в каждом кадре, " +
                                 "расчёт идёт дальше.\"")]
        private bool strict = DefaultStrict;

        /// <summary>
        /// Строгий режим: нарушение контракта лимита — исключение (сбой расчёта); иначе — ошибка в лог, расчёт идёт
        /// дальше
        /// </summary>
        internal bool Strict => strict;
    }
}
