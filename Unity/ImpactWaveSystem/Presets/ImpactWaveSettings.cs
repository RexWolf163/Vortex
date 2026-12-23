using UnityEngine;
using Vortex.Core.ImpactWaveSystem.Config;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.Unity.ImpactWaveSystem.Presets
{
    /// <summary>
    /// Ассет настроек драйвера оркестратора: три лимита цепочки и бюджет уступки.
    /// </summary>
    /// <remarks>
    /// <list type="number">
    /// <item>Правится только в редакторе; в рантайме не меняется — ядро получает снимок лимитов при подключении драйвера.</item>
    /// <item>Ассет один на проект, находится по типу.</item>
    /// <item>Имена сериализуемых полей — формат ассета.</item>
    /// </list>
    /// </remarks>
    internal sealed partial class ImpactWaveSettings : ScriptableObject, ICoreAsset
    {
        [SerializeField, Tooltip("Лимит глубины: сколько дочерних кадров вложено от корневого.")]
        private ImpactLimitEntry depth = new ImpactLimitEntry(8);

        [SerializeField, Tooltip("Лимит ширины: сколько запросов на новые кадры исполняет один кадр.")]
        private ImpactLimitEntry width = new ImpactLimitEntry(16);

        [SerializeField, Tooltip("Лимит общего числа кадров одного корня.")]
        private ImpactLimitEntry framesPerRoot = new ImpactLimitEntry(128);

        [SerializeField, Tooltip("Бюджет уступки, мс: сколько реального времени разбор очереди занимает кадр приложения до уступки.")]
        private int budgetMs = 6;

        /// <summary>Снимок трёх лимитов цепочки.</summary>
        internal ImpactLimits Limits => new ImpactLimits(depth.ToLimit(), width.ToLimit(), framesPerRoot.ToLimit());

        /// <summary>Бюджет уступки, мс.</summary>
        internal int BudgetMs => budgetMs;
    }
}
