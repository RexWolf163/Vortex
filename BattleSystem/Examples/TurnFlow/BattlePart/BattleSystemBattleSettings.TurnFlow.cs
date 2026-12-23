using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Turns;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Часть настроек боя от очереди ходов: правило темпа — формула отсчёта хода, ровно одна, обязательна. Без формулы
    /// настройки боя недопустимы — бой не стартует.
    /// </summary>
    /// <remarks>
    /// Часть компилируется в сборку боя из пакета очереди ходов и изымается вместе с ним. Имя поля формулы заморожено:
    /// на нём держатся данные ассета; переименование — только с <c>[FormerlySerializedAs]</c>. Держатель формулу только
    /// отдаёт и не вызывает.
    /// </remarks>
    public sealed partial class BattleSystemBattleSettings
    {
        [SerializeReference, InlineProperty, Tooltip("Формула отсчёта хода; ровно одна, обязательна.")]
        private CountdownFormula countdownFormula;

        /// <summary>Формула отсчёта хода; null — не задана или её тип потерян</summary>
        internal CountdownFormula CountdownFormula => countdownFormula;

        /// <summary>
        /// Формула отсчёта задана: слот не пуст — не пропущен и тип элемента найден (класс не перенесён без
        /// <c>[MovedFrom]</c>, сборка не выключена). Общее правило загрузки и самопроверки
        /// </summary>
        internal bool HasCountdownFormula => countdownFormula != null;

        partial void ValidateParts(List<string> problems)
        {
            if (!HasCountdownFormula)
                problems.Add("формула отсчёта хода не задана или её тип не найден");
        }
    }
}
