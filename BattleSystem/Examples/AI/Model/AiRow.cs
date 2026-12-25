using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.AI.Abstractions;
using Vortex.BattleSystem.Examples.AI.Logics;
using Vortex.Unity.ConditionsLogic.Model;

namespace Vortex.BattleSystem.Examples.AI.Model
{
    /// <summary>
    /// Строка списка ИИ: кому и когда она подходит, как часто выпадает и сам ИИ с настройкой. Одна строка — одна роль.
    /// </summary>
    /// <remarks>
    /// Ключ хранит пешка и сохранение боя: после переименования ключа бои, сохранённые посреди, не продолжить. Имена
    /// полей заморожены: на них держатся данные ассетов.
    /// </remarks>
    [Serializable]
    public sealed partial class AiRow
    {
        /// <summary>Наименьший вес строки</summary>
        internal const int MinWeight = 1;

        /// <summary>Наибольшая сумма весов списка — столько граней у одной кости боя</summary>
        internal const int MaxTotalWeight = byte.MaxValue;

        [SerializeField, Tooltip("Ключ строки: не пуст и не повторяется в списке. Его запоминает моб, поэтому после " +
                                 "переименования сохранённый бой с этим мобом не продолжить.")]
        private string key;

        [SerializeField, Range(MinWeight, MaxTotalWeight),
         Tooltip("Как часто выпадает строка среди подходящих. Сумма весов списка — не больше 255.")]
        private int weight = 100;

        [SerializeField, Tooltip("Кому и когда подходит строка. Проверяется один раз — на первом ходу моба; пустой " +
                                 "список подходит всегда.")]
        private OneShotConditions conditions = new();

        [SerializeReference, InlineProperty, Tooltip("ИИ этой строки; обязателен.")]
        private PawnAi ai = new UsualAi();

        /// <summary>Ключ строки</summary>
        internal string Key => key;

        /// <summary>Вес среди подходящих строк</summary>
        internal int Weight => weight;

        /// <summary>ИИ строки; <c>null</c> — не выбран или его тип не найден</summary>
        internal PawnAi Ai => ai;

        /// <summary>Строка подходит сейчас. Условия боя спрашивают о ходящей пешке — вызывать только в её ходу</summary>
        internal bool IsSuitable() => conditions.Check();
    }
}
