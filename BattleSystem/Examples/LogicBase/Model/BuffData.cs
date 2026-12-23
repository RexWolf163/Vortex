using System;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.LogicBase.Model
{
    /// <summary>
    /// Данные баффа: сила и пешка-источник. Наложивший передаёт их данными исполнителя корня наложения; логики баффа
    /// читают их из журнала этого корня.
    /// </summary>
    /// <remarks>
    /// Живут один корень и не сохраняются: нужное дольше бафф при наложении переносит в поля своей черты. Наложение без
    /// данных записи в журнале не оставляет — бафф, которому данные нужны, отвечает на это исключением.
    /// </remarks>
    public sealed class BuffData
    {
        /// <summary>Данные баффа</summary>
        /// <param name="strength">Сила: целые проценты или единицы, не ×100; знак и смысл задаёт бафф</param>
        /// <param name="source">Пешка-источник</param>
        /// <exception cref="ArgumentNullException">Источник не задан (<c>null</c>)</exception>
        public BuffData(int strength, BasePawn source)
        {
            Strength = strength;
            Source = source ?? throw new ArgumentNullException(nameof(source), "Данные баффа: пешка-источник — null.");
        }

        /// <summary>Сила: целые проценты или единицы, не ×100; смысл — у баффа</summary>
        public int Strength { get; }

        /// <summary>
        /// Пешка-источник целиком; может быть обезличенной (<c>IImpersonalSource</c>) — бафф проверяет это до чтения её
        /// данных
        /// </summary>
        public BasePawn Source { get; }
    }
}
