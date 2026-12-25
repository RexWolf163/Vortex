using System;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using Vortex.BattleSystem.Examples.AI.Model;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.AI.Abstractions
{
    /// <summary>
    /// ИИ — правило выбора: по обстановке отвечает, что пешке сделать сейчас. Элемент строки списка ИИ.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Только решает. Способностей не запускает, ход не завершает, кости не бросает и признак превью не трогает:
    /// всё это делает ход ИИ.</item>
    /// <item>Объект один на всех пешек, у которых эта строка: состояния между вызовами и посреди решения не хранит.</item>
    /// <item>Сравнивает варианты пробами из обстановки, по одной: следующую просит после ответа прошлой. Других ожиданий
    /// в решении нет. Исключение отмены из пробы наружу пропускает: ход сорван, решение не нужно.</item>
    /// <item>Наследник: своё <c>[Serializable]</c>, <c>[Preserve]</c> и конструктор без параметров; перенос и
    /// переименование — только с <c>[MovedFrom]</c>.</item>
    /// </list>
    /// </remarks>
    [Serializable, HideReferenceObjectPicker, ClassLabel("$AiTitle")]
    public abstract partial class PawnAi
    {
        /// <summary>Пустой ИИ для наследника</summary>
        protected PawnAi()
        {
        }

        /// <summary>Описание поведения с текущей настройкой — для инспектора</summary>
        public abstract string Description { get; }

        /// <summary>Решить, что пешке сделать сейчас</summary>
        /// <param name="situation">Обстановка; предрасчёты в ней актуальны</param>
        /// <returns>Решение, не null. Способность в нём — из пробы, ответившей «можно» при тех же целях</returns>
        public abstract UniTask<AiDecision> Decide(AiSituation situation);
    }
}
