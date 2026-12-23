using System;
using Cysharp.Threading.Tasks;
using Vortex.Core.ImpactWaveSystem.Config;
using Vortex.Core.System.Abstractions;

namespace Vortex.Core.ImpactWaveSystem
{
    /// <summary>
    /// Платформенная часть оркестратора: снимок лимитов, замер среза бюджета по реальному времени,
    /// уступка до следующего кадра приложения.
    /// </summary>
    /// <remarks>
    /// Сброс статического состояния ядра — по <see cref="OnSessionStart"/> на старте сессии, до кода потребителя
    /// сцены; подключение драйвера только читает лимиты. <see cref="ISystemDriver.Init"/> обязан синхронно
    /// поднять <see cref="ISystemDriver.OnInit"/>: до этого система не готова к запуску. Бюджет ≤ 0 — исчерпан всегда:
    /// уступка после каждого кадра.
    /// </remarks>
    public interface IImpactWaveDriver : ISystemDriver
    {
        /// <summary>
        /// Старт сессии приложения (в том числе вход в Play без перезагрузки домена) — поднимает драйвер, на чей старт
        /// сессии подписалось ядро (в том числе при подключении, сорванном чтением лимитов), до кода потребителя сцены;
        /// ядро безусловно сбрасывает статическое состояние и снимает готовность. Запускать расчёт из той же фазы старта
        /// (<c>SubsystemRegistration</c>) нельзя: порядок методов фазы не определён.
        /// </summary>
        event Action OnSessionStart;

        /// <summary>Снимок лимитов цепочки; читается ядром при подключении драйвера.</summary>
        ImpactLimits GetLimits();

        /// <summary>Возвращает непрозрачную отметку начала среза; хранит её ядро.</summary>
        long BeginSlice();

        /// <summary>Исчерпан ли бюджет среза, начатого отметкой <paramref name="sliceStart"/>.</summary>
        /// <param name="sliceStart">Отметка, полученная из <see cref="BeginSlice"/>.</param>
        bool IsBudgetExhausted(long sliceStart);

        /// <summary>Уступает выполнение до следующего кадра приложения.</summary>
        UniTask YieldFrame();
    }
}
