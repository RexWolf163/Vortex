using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.CombatMath.Abstractions
{
    /// <summary>
    /// Общая база сменных правил математики боя: описание правила и перечень нарушений его параметров. Само правило —
    /// у наследников: <see cref="DamageFormula"/>, <see cref="DodgeChanceFormula"/>, <see cref="CritChanceFormula"/>,
    /// <see cref="ChanceCheck"/>.
    /// </summary>
    /// <remarks>
    /// Требования к своему правилу (наследуется одна из этих абстракций, не эта база):
    /// <list type="bullet">
    /// <item>свой атрибут <c>[Serializable]</c> (не наследуется) и конструктор без параметров — правило создаёт
    /// инспектор слота;</item>
    /// <item>без изменяемого состояния: один экземпляр обслуживает все бои;</item>
    /// <item>операции <see cref="Bus.CombatMathBus"/> из правила не вызывать — ни из расчёта, ни из перечня нарушений:
    /// операция снова вызовет правило. Повторный вход в то же правило отказывает исключением — в расчёте волны это
    /// «Отказ» боя;</item>
    /// <item>одинаковый вход даёт одинаковый ответ на всех устройствах: расчёт на целых числах, без
    /// <c>float</c> и <c>double</c>;</item>
    /// <item>переполнение — исключение, а не неверное число: произведения — в <c>decimal</c> над целыми числами,
    /// действия с <c>long</c> — в <c>checked</c> (без него C# переполняется молча, и это случается уже на обычном
    /// ударе);</item>
    /// <item>слот хранит правило по сборке, пространству имён и имени типа: перенос и переименование — только с
    /// <c>[MovedFrom]</c>, иначе слот в ассете опустеет;</item>
    /// <item>под IL2CPP — <c>[Preserve]</c>: на правило ссылаются только данные ассета, и без пометки его вырежет
    /// линкер;</item>
    /// <item>в другой сборке члены <c>protected internal</c> переопределяются как <c>protected override</c>.</item>
    /// </list>
    /// </remarks>
    [Serializable, HideReferenceObjectPicker, ClassLabel("$RuleTitle")]
    public abstract partial class CombatRule
    {
        /// <summary>Только для абстракций пакета: слоты принимают их, а не базу</summary>
        private protected CombatRule()
        {
        }

        /// <summary>Описание правила с текущими числами — для инспектора настроек</summary>
        public abstract string Description { get; }

        /// <summary>
        /// Нарушения параметров правила: имя поля и сообщение; пусто — нарушений нет. Один перечень для самопроверки
        /// в редакторе и для проверки настроек перед первым расчётом сессии.
        /// </summary>
        /// <remarks>
        /// Правило, у которого есть поля с ограничениями, обязано переопределить перечень: без этого недопустимое
        /// значение не заметит ни самопроверка, ни игра. Имена элементов кортежа при переопределении сохраняются.
        /// </remarks>
        protected internal virtual IEnumerable<(string Field, string Message)> Violations()
        {
            yield break;
        }
    }
}
