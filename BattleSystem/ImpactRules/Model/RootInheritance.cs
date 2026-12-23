using System;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>Части общей части метаданных, которые новый корень может взять из метаданных другого корня</summary>
    [Flags]
    public enum InheritedParts
    {
        /// <summary>Ничего</summary>
        None = 0,

        /// <summary>Цепочка подписей</summary>
        Chain = 1,

        /// <summary>Приёмник фактов</summary>
        FactSink = 2,

        /// <summary>Фаза</summary>
        Phase = 4,

        /// <summary>Вся общая часть</summary>
        All = Chain | FactSink | Phase
    }

    /// <summary>
    /// Что новый корень берёт из метаданных другого корня (по выбору вызывающего, только вне логик); невзятое — свежее:
    /// цепочка пуста, приёмник фактов и фаза — от владельца расчёта. Значение по умолчанию — ничего не брать.
    /// </summary>
    /// <remarks>
    /// Взятая цепочка подписей присоединяет новый корень к действию корня-источника; если это действие уже завершено —
    /// ошибка в лог, корень не ставится. Приёмник фактов и фаза без цепочки к действию не присоединяют — начинается новое
    /// действие.
    /// </remarks>
    public readonly struct RootInheritance
    {
        private RootInheritance(CallMetadata source, InheritedParts parts)
        {
            Source = source;
            Parts = parts;
        }

        /// <summary>Метаданные-источник; null — ничего не брать</summary>
        internal CallMetadata Source { get; }

        /// <summary>Какие части взять</summary>
        internal InheritedParts Parts { get; }

        /// <summary>Взять выбранные части</summary>
        /// <param name="source">Метаданные корня (например, из ссылки на корень)</param>
        /// <param name="parts">Части</param>
        public static RootInheritance From(CallMetadata source, InheritedParts parts) => new(source, parts);

        /// <summary>Взять только цепочку подписей</summary>
        /// <param name="source">Метаданные корня</param>
        public static RootInheritance Chain(CallMetadata source) => new(source, InheritedParts.Chain);

        /// <summary>Взять всю общую часть</summary>
        /// <param name="source">Метаданные корня</param>
        public static RootInheritance All(CallMetadata source) => new(source, InheritedParts.All);
    }
}
