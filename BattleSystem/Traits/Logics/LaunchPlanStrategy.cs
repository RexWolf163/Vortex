using System;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Logics
{
    /// <summary>
    /// Стратегия плана запуска способности: по чтению запуска — следующий шаг или «конец». Постановка корней, цена и
    /// проверка резерва вида и целей — не здесь: корни ставит исполнитель, проверяет основа.
    /// </summary>
    /// <remarks>
    /// Держатель — пресет способности; исполнитель — исполнитель пакета: при приёме запуска и в продолжении делегата
    /// каждого шага. Стратегия только читает (см. <see cref="LaunchContext"/>).
    /// <para>Предел цепочки основы шаги запуска не считает (каждый шаг берёт цепочку первого корня). Предел шагов
    /// задаёт <see cref="Settings.BattleSystemTraitsSettings.MaxLaunchSteps"/> (по умолчанию
    /// <see cref="Settings.BattleSystemTraitsSettings.DefaultMaxLaunchSteps"/>): сверх него — ошибка в лог, запуск
    /// «оборван».
    /// При пределе 0 план обязан ответить «конец» сам: иначе запуск и его действие навсегда «идут», очередь ImpactWave не
    /// затихает, ошибки в логе нет; номер шага — <see cref="LaunchContext.StepIndex"/>.</para>
    /// </remarks>
    [Serializable]
    public abstract class LaunchPlanStrategy : AbilityStrategy
    {
        /// <summary>Следующий шаг запуска</summary>
        /// <param name="launch">Чтение запуска; хранить между вызовами нельзя</param>
        /// <returns>Шаг или «конец»; незаданный ответ — ошибка контракта</returns>
        protected internal abstract LaunchStep Next(LaunchContext launch);
    }
}
