using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AI.Abstractions;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AI.Conditions
{
    /// <summary>Класс ходящей пешки — один из перечисленных.</summary>
    /// <remarks>Имя поля заморожено данными ассетов.</remarks>
    [Serializable, Preserve]
    public sealed partial class PawnClassCondition : BattleCondition
    {
        [SerializeField, ValueDropdown("@ClassOptions()"),
         Tooltip("Ключи классов из настроек персонажей; список не пуст. Хватает совпадения с одним.")]
        private List<string> classes = new();

        /// <summary>Подпись с перечнем классов</summary>
        protected override string GetLabel() => $"Класс пешки: {string.Join(", ", classes)}";

        /// <summary>Класс пешки есть в списке; регистр важен</summary>
        protected override bool Check(ExamplePawn pawn) => classes.Contains(pawn.ClassKey);
    }
}
