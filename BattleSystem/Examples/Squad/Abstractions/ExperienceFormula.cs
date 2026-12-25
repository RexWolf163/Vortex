using System;

namespace Vortex.BattleSystem.Examples.Squad.Abstractions
{
    /// <summary>
    /// Формула опыта — сколько всего опыта нужно герою, чтобы получить уровень. Элемент слота настроек отряда, одна на
    /// всех героев; чистая функция: ответ зависит только от уровня и параметров настройки.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Ответ строго растёт с уровнем и начинается больше нуля. Иначе начисление опыта отказывает
    /// исключением.</item>
    /// <item>Переполнение — <see cref="OverflowException"/>: счёт ведётся под <c>checked</c>.</item>
    /// <item>Наследник: свой атрибут <c>[Serializable]</c> (не наследуется), конструктор без параметров и
    /// <c>[Preserve]</c>: на него ссылаются только данные ассета.</item>
    /// <item>Слот хранит наследника по сборке, пространству имён и имени типа: переименование или перенос — только с
    /// <c>[MovedFrom]</c>.</item>
    /// <item>Проверка своих параметров — <c>SelfCheckParameters</c>, внутри <c>#if UNITY_EDITOR</c>.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public abstract partial class ExperienceFormula
    {
        /// <summary>Описание правила для инспектора настроек</summary>
        public abstract string Description { get; }

        /// <summary>Сколько всего опыта нужно, чтобы получить уровень</summary>
        /// <param name="level">Уровень, не меньше 2: первый даётся сразу</param>
        /// <returns>Весь опыт с начала ступени, а не цена одного перехода</returns>
        public abstract long GetTotal(int level);
    }
}
