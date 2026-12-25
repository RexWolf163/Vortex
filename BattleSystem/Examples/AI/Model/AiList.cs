using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.BattleSystem.Examples.AI.Model
{
    /// <summary>
    /// Список ИИ: строки, из которых моб берёт одну. Одна форма у общего списка настроек боя и у списка, который заменяет
    /// его в пресете моба.
    /// </summary>
    [Serializable]
    public sealed partial class AiList
    {
        [SerializeField, ListDrawerSettings(ListElementLabelName = "Title", ShowFoldout = true),
         Tooltip("Строки по порядку; не пуст.")]
        private List<AiRow> rows = new();

        /// <summary>Строки по порядку</summary>
        internal IReadOnlyList<AiRow> Rows => rows;

        /// <summary>Строка по ключу; <c>null</c> — нет</summary>
        /// <param name="key">Ключ строки; регистр важен</param>
        internal AiRow Find(string key)
        {
            foreach (var row in rows)
                if (string.Equals(row.Key, key, StringComparison.Ordinal))
                    return row;
            return null;
        }
    }
}
