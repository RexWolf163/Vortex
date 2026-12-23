using System;
using Sirenix.OdinInspector;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.Battle.Turns
{
    /// <summary>
    /// Формула отсчёта хода — правило темпа: новый отсчёт пешки из игровых значений её параметров. Элемент слота
    /// настроек боя (выбор из N реализаций); чистая функция без состояния, без обращений к бою и к пешке.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Вход — игровые значения параметров по ключам Vocabulary в фиксированной точке ×100, прочитанные в кадре
    /// расчёта; выход — отсчёт в целых единицах, не меньше 1 (на ×100 его переводит капсула очереди ходов). Ответ
    /// меньше 1 — нарушение контракта формулы: очередь ходов уводит бой в «Отказ».</item>
    /// <item>Нет значения по ключу — громкий отказ читателя значений, не подстановка.</item>
    /// <item>Наследник: свой атрибут <c>[Serializable]</c> (не наследуется) и конструктор без параметров — его создаёт
    /// инспектор слота. Форму класса проверяет самопроверка базы; свои поля наследник проверяет, переопределяя
    /// проверку параметров в редакторной части.</item>
    /// <item>Слот хранит наследника по сборке, пространству имён и имени типа: переименование или перенос — только с
    /// <c>[MovedFrom]</c>, иначе слот в ассете станет пустым. Под IL2CPP наследник помечается <c>[Preserve]</c>: на
    /// него ссылаются только сериализованные данные, и без пометки его вырежет линкер.</item>
    /// </list>
    /// </remarks>
    [Serializable, HideReferenceObjectPicker, ClassLabel("$FormulaTitle")]
    public abstract partial class CountdownFormula
    {
        /// <summary>Пустая формула для наследника</summary>
        protected CountdownFormula()
        {
        }

        /// <summary>Описание правила для инспектора настроек</summary>
        public abstract string Description { get; }

        /// <summary>Новый отсчёт хода пешки</summary>
        /// <param name="value">Игровое значение параметра пешки ×100 по ключу Vocabulary</param>
        /// <returns>Отсчёт в целых единицах, не меньше 1</returns>
        public abstract int Calculate(Func<string, long> value);
    }
}
