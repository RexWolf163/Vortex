using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog
{
    /// <summary>
    /// Пункт журнала боя — одно событие боя. Хранит данные события (по ним текст пересобирается при смене языка) и
    /// собранный текст. Изменение — через <see cref="Controllers.BattleLog.BattleLogDataController"/>
    /// </summary>
    public class BattleLogEntry : IReactiveData
    {
        /// <summary>Текст пункта пересобран (смена языка)</summary>
        public event Action OnUpdateData;

        public BattleLogEntryType Type { get; internal set; }

        /// <summary>Кто: применивший, ходящий, вылеченный; нет — <c>null</c></summary>
        public ExamplePawn Actor { get; internal set; }

        /// <summary>По кому: цели применения или одна цель — удара, баффа, гибели; нет — пусто</summary>
        public IReadOnlyList<ExamplePawn> Targets { get; internal set; } = new ExamplePawn[0];

        /// <summary>Guid записи способности; нет — <c>null</c></summary>
        public string AbilityId { get; internal set; }

        /// <summary>Тип способности: им окрашиваются её имя и число удара</summary>
        public AbilityKind AbilityKind { get; internal set; }

        /// <summary>Guid записи баффа; нет — <c>null</c></summary>
        public string BuffId { get; internal set; }

        /// <summary>Число события: изменение здоровья без знака, целые единицы</summary>
        public long Value { get; internal set; }

        /// <summary>Исход удара (<see cref="BattleLogEntryType.Hit"/>)</summary>
        public HitOutcome Outcome { get; internal set; }

        /// <summary>Урон нанесён критом (<see cref="BattleLogEntryType.Hit"/>)</summary>
        public bool IsCritical { get; internal set; }

        /// <summary>Итог боя (<see cref="BattleLogEntryType.BattleResult"/>)</summary>
        public BattleOutcome Result { get; internal set; }

        /// <summary>Собранный текст; пункт не выводится — пусто</summary>
        public string Text { get; internal set; }

        /// <summary>Пункт не выводится: фраза помечена Ignore или не собралась</summary>
        public bool Hidden { get; internal set; }

        /// <summary>Ключ фразы пункта: вид, у удара и итога — с уточнением через точку; урон критом — <c>Hit.Crit</c></summary>
        public string PhraseKey => Type switch
        {
            BattleLogEntryType.Hit when IsCritical && Outcome == HitOutcome.Damage => $"{Type}.Crit",
            BattleLogEntryType.Hit => $"{Type}.{Outcome}",
            BattleLogEntryType.BattleResult => $"{Type}.{Result}",
            _ => Type.ToString()
        };

        internal void CallOnUpdated() => OnUpdateData?.Invoke();
    }
}
