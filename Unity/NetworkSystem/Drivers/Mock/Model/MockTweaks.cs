#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Model
{
    /// <summary>
    /// Подкрутка мока: значения, которыми поведение имитатора изменено поверх ассета. Действует до сброса,
    /// не дольше текущего запуска; в ассет не пишется. Начальное состояние — отклонений от ассета нет:
    /// множитель 1, принудительных режимов нет, наборы правил пусты.
    /// </summary>
    /// <remarks>
    /// Модель только хранит. Записывают в неё операции контроллера подкрутки; они же проверяют значения
    /// и не дают одному правилу попасть в оба набора. Порядок, в котором значения влияют на ответ мока,
    /// и действующее состояние правила с учётом ассета определяет драйвер. Идентификаторы правил
    /// сравниваются с учётом регистра, без обрезки пробелов.
    /// </remarks>
    internal sealed class MockTweaks
    {
        private const float DefaultLatencyMultiplier = 1f;

        private readonly HashSet<string> _forcedOffRules = new(StringComparer.Ordinal);
        private readonly HashSet<string> _forcedOnRules = new(StringComparer.Ordinal);

        /// <summary>Офлайн: мок отвечает так, будто сети нет.</summary>
        public bool IsOffline { get; internal set; }

        /// <summary>Множитель задержек и длительностей реакций. Начальное значение — 1.</summary>
        public float LatencyMultiplier { get; internal set; }

        /// <summary>Принудительный HTTP-код ответа. <c>null</c> — принудительного кода нет.</summary>
        public int? ForcedStatus { get; internal set; }

        /// <summary>Принудительная транспортная ошибка: попытки завершаются ошибкой сети.</summary>
        public bool IsTransportErrorForced { get; internal set; }

        /// <summary>Создать подкрутку в начальном состоянии.</summary>
        internal MockTweaks() => Reset();

        /// <summary>Входит ли правило в набор выключенных подкруткой.</summary>
        /// <param name="id">Идентификатор правила.</param>
        public bool IsRuleForcedOff(string id) => _forcedOffRules.Contains(id);

        /// <summary>
        /// Входит ли правило в набор включённых подкруткой поверх ассета. Это не действующее состояние
        /// правила: правило, включённое в ассете и не тронутое подкруткой, в набор не входит.
        /// </summary>
        /// <param name="id">Идентификатор правила.</param>
        public bool IsRuleForcedOn(string id) => _forcedOnRules.Contains(id);

        /// <summary>Добавить правило в набор выключенных.</summary>
        internal void AddForcedOffRule(string id) => _forcedOffRules.Add(id);

        /// <summary>Убрать правило из набора выключенных.</summary>
        internal void RemoveForcedOffRule(string id) => _forcedOffRules.Remove(id);

        /// <summary>Добавить правило в набор включённых поверх ассета.</summary>
        internal void AddForcedOnRule(string id) => _forcedOnRules.Add(id);

        /// <summary>Убрать правило из набора включённых поверх ассета.</summary>
        internal void RemoveForcedOnRule(string id) => _forcedOnRules.Remove(id);

        /// <summary>
        /// Вернуть все значения к начальным. Единственное место, где они заданы: его же вызывает конструктор.
        /// </summary>
        internal void Reset()
        {
            IsOffline = false;
            LatencyMultiplier = DefaultLatencyMultiplier;
            ForcedStatus = null;
            IsTransportErrorForced = false;
            _forcedOffRules.Clear();
            _forcedOnRules.Clear();
        }
    }
}
#endif
