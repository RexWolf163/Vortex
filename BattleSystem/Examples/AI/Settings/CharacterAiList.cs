using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AI.Model;
using Vortex.BattleSystem.Examples.Character.Abstractions;

namespace Vortex.BattleSystem.Examples.AI.Settings
{
    /// <summary>
    /// Свой список ИИ персонажа — расширение его пресета. Заменяет общий список настроек боя целиком: ни одна строка не
    /// подошла — к общему списку моб не возвращается.
    /// </summary>
    /// <remarks>
    /// Имена типа и поля заморожены данными пресетов: перенос и переименование — только с <c>[MovedFrom]</c> и
    /// <c>[FormerlySerializedAs]</c>.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class CharacterAiList : CharacterPresetExtension
    {
        [SerializeField, InlineProperty, HideLabel, Tooltip("Список ИИ этого персонажа вместо общего.")]
        private AiList list = new();

        /// <summary>Что задаёт расширение</summary>
        public override string Description =>
            $"Свой список ИИ вместо общего, строк — {list.Rows.Count}. Если не подойдёт ни одна, бой уйдёт в «Отказ»: " +
            "оставьте строку без условий.";

        /// <summary>Список ИИ персонажа</summary>
        internal AiList List => list;
    }
}
