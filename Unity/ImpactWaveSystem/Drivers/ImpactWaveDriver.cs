using System;
using System.Diagnostics;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.ImpactWaveSystem;
using Vortex.Core.ImpactWaveSystem.Config;
using Vortex.Unity.ImpactWaveSystem.Presets;
using Debug = UnityEngine.Debug;

namespace Vortex.Unity.ImpactWaveSystem.Drivers
{
    /// <summary>
    /// Драйвер Unity для оркестратора: снимок лимитов и бюджет из ассета настроек, замер среза по реальному времени,
    /// уступка до следующего кадра приложения.
    /// </summary>
    /// <remarks>
    /// Ассет настроек ищется при каждом чтении лимитов (подключение драйвера) и должен быть ровно один; иначе — ошибка в
    /// лог и исключение, система не готова. Бюджет ≤ 0 — исчерпан всегда: уступка после каждого кадра. Уступка идёт через
    /// цикл кадров Unity: вне Play асинхронный разбор не продвигается.
    /// </remarks>
    public sealed partial class ImpactWaveDriver : IImpactWaveDriver
    {
        /// <summary>Порог среза в тиках <see cref="Stopwatch"/>; считается при чтении лимитов.</summary>
        private long _budgetTicks;

        /// <inheritdoc />
        public event Action OnInit;

        /// <summary>Подписчики старта сессии.</summary>
        private Action _sessionStart;

        /// <inheritdoc />
        /// <remarks>
        /// Подписка делает драйвер тем, чей старт сессии поднимается при входе в Play: ядро подписывается при подключении,
        /// до чтения лимитов, — старт сессии дойдёт до ядра и тогда, когда подключение сорвалось на чтении лимитов.
        /// </remarks>
        public event Action OnSessionStart
        {
            add
            {
                _sessionStart += value;
                _connected = this;
            }
            remove => _sessionStart -= value;
        }

        /// <summary>Инициализация после успешного подключения: синхронно поднимает <see cref="OnInit"/>.</summary>
        public void Init() => OnInit?.Invoke();

        /// <summary>Отключение: ресурсов нет.</summary>
        public void Destroy()
        {
        }

        /// <inheritdoc />
        public ImpactLimits GetLimits()
        {
            var assets = Resources.LoadAll<ImpactWaveSettings>(string.Empty);
            if (assets.Length != 1)
            {
                var message = $"ImpactWaveSettings: expected exactly one asset in Resources, found {assets.Length}.";
                Debug.LogError(message);
                throw new InvalidOperationException(message);
            }

            var settings = assets[0];
            _budgetTicks = (long)settings.BudgetMs * Stopwatch.Frequency / 1000;
            return settings.Limits;
        }

        /// <inheritdoc />
        public long BeginSlice() => Stopwatch.GetTimestamp();

        /// <inheritdoc />
        public bool IsBudgetExhausted(long sliceStart) => Stopwatch.GetTimestamp() - sliceStart >= _budgetTicks;

        /// <inheritdoc />
        public UniTask YieldFrame() => UniTask.NextFrame();
    }
}
