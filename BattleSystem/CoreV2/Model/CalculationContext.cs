using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.BattleSystem.CoreV2.Settings;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Состояние одного расчёта одного действия: участник расчёта (от владельца), режим действия (снимок на начало;
    /// меняет только граница боя) и пауза на начало, рабочие
    /// копии настроек ядра (порядок проходов, уровни фактов), предел глубины вызовов, состояние генератора случайности,
    /// порог сбора фактов, отчёт, корневые кадры, текущий кадр, стек вызовов, лист пересчёта, буферы и участники на
    /// пересчёт. Только состояние: листовые операции расчёта — итерация 5, цикл кадра, вызов капсул и пересчёт —
    /// итерация 8. Не сохраняется.
    /// </summary>
    /// <remarks>
    /// Стеки не восстанавливаются через <c>try/finally</c> (отклонение О-35): после исключения посреди расчёта контекст
    /// остаётся испорченным (<see cref="IsCorrupted"/>) — его и нейтральные копии выбрасывают; отчёт неполного действия
    /// читать можно, он помечен неполным. Рабочие копии настроек общие для контекстов и неизменяемы — одни настройки на
    /// действие (отклонение О-46).
    /// </remarks>
    public sealed class CalculationContext
    {
        private ulong _randomState;

        /// <summary>
        /// Контекст расчёта действия
        /// </summary>
        /// <param name="participant">Участник расчёта — правила носителей логик от владельца</param>
        /// <param name="mode">Режим системы на начало действия</param>
        /// <param name="paused">Пауза на начало действия</param>
        /// <param name="seed">Зерно генератора случайности; ноль допустим</param>
        /// <param name="collectThreshold">Порог сбора фактов: факты подробнее порога не собираются</param>
        /// <param name="actionTag">Метка действия владельца для отчёта</param>
        /// <param name="order">Рабочая копия порядка проходов модификаторов</param>
        /// <param name="levels">Рабочая копия уровней фактов и порогов вывода</param>
        /// <param name="maxCallDepth">Предел глубины стека вызовов (предохранитель, О-61)</param>
        /// <exception cref="ArgumentNullException">Порядок проходов или уровни — null</exception>
        internal CalculationContext(ICalculationParticipant participant, SystemMode mode, bool paused, ulong seed,
            FactLevel collectThreshold, object actionTag, ModifierOrder order, ReportLevels levels, int maxCallDepth)
        {
            Participant = participant;
            Mode = mode;
            Paused = paused;
            _randomState = seed;
            CollectThreshold = collectThreshold;
            Order = order ?? throw new ArgumentNullException(nameof(order));
            Levels = levels ?? throw new ArgumentNullException(nameof(levels));
            MaxCallDepth = maxCallDepth;
            Report = new CalculationReport(actionTag);
        }

        /// <summary>Участник расчёта — правила носителей логик</summary>
        public ICalculationParticipant Participant { get; }

        /// <summary>
        /// Режим действия: снимок режима системы при создании; меняет только граница боя (внутренней операцией
        /// <c>CalculationContextController.SetBattleBoundaryMode</c>) вместе с режимом системы
        /// </summary>
        public SystemMode Mode { get; internal set; }

        /// <summary>Пауза на начало действия</summary>
        public bool Paused { get; }

        /// <summary>Порог сбора фактов: факты подробнее порога не собираются</summary>
        public FactLevel CollectThreshold { get; }

        /// <summary>Рабочая копия порядка проходов модификаторов</summary>
        internal ModifierOrder Order { get; }

        /// <summary>Рабочая копия уровней фактов и порогов вывода</summary>
        internal ReportLevels Levels { get; }

        /// <summary>
        /// Предел глубины вызовов: длина стека вызовов плюс глубина кадров; положить запись или открыть кадр сверх него —
        /// исключение (О-61, О-92)
        /// </summary>
        internal int MaxCallDepth { get; }

        /// <summary>
        /// Отчёт действия. Расчёт отчёт не читает (И-Р9); владельцу он выдаётся операцией правил отчёта.
        /// </summary>
        internal CalculationReport Report { get; }

        /// <summary>Текущий кадр; вне кадра — null</summary>
        public ReactionFrame CurrentFrame => Current;

        /// <summary>Глубина вложенности кадров; вне кадра — 0</summary>
        public int Depth { get; internal set; }

        /// <summary>
        /// Контекст испорчен прошлым исключением: глубина не нулевая, стек вызовов не пуст или лист пересчёта открыт.
        /// Вне действия все три признака сброшены; его читают проверка «контекст чист», выдача отчёта и вывод в лог
        /// </summary>
        public bool IsCorrupted => Depth != 0 || CallStack.Count != 0 || Sheet.IsOpen;

        /// <summary>
        /// Автор текущего вызова — вершины стека вызовов; у вызова владельца — <see cref="LogicAuthor.None"/>
        /// </summary>
        /// <exception cref="InvalidOperationException">Стек вызовов пуст — текущего вызова нет</exception>
        public LogicAuthor CurrentAuthor => CallStack.Count == 0
            ? throw new InvalidOperationException("Текущего вызова нет: стек вызовов контекста пуст.")
            : CallStack[CallStack.Count - 1].Author;

        /// <summary>Состояние генератора случайности</summary>
        internal ulong RandomState => _randomState;

        /// <summary>Ссылка на состояние генератора — для шага <see cref="SplitMix64"/></summary>
        internal ref ulong RandomStateRef => ref _randomState;

        /// <summary>Корневые кадры действия в порядке открытия</summary>
        internal List<ReactionFrame> Roots { get; } = new();

        /// <summary>Текущий кадр; вне кадра — null</summary>
        internal ReactionFrame Current { get; set; }

        /// <summary>Стек вызовов (вложенные вызовы и кадры); вершина — текущий вызов</summary>
        internal List<CallEntry> CallStack { get; } = new();

        /// <summary>Лист пересчёта — модификаторы проходов до сведения</summary>
        internal RecalcSheet Sheet { get; } = new();

        /// <summary>Заимствуемые списки по уровню «длина стека вызовов + глубина кадров» (О-92)</summary>
        internal ContextBuffers Buffers { get; } = new();

        /// <summary>Участники, отмеченные на пересчёт, в порядке отметки</summary>
        internal List<object> DirtyParticipants { get; } = new();

        /// <summary>
        /// Участник уже отмечен на пересчёт — по ссылке, не по равенству
        /// </summary>
        /// <param name="participant">Модель участника</param>
        internal bool IsMarked(object participant)
        {
            for (var i = 0; i < DirtyParticipants.Count; i++)
                if (ReferenceEquals(DirtyParticipants[i], participant))
                    return true;
            return false;
        }
    }
}
