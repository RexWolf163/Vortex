using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.Quests;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.Sdk.QuestProgress
{
    /// <summary>
    /// Настройки прогресса прохождения: квесты, которые учитываются в расчёте, и их вес.
    /// Ассет лежит в <c>Resources/</c> под именем <see cref="QuestProgressController.ResourcePath"/>; создаётся
    /// <see cref="QuestProgressController"/> при первом запросе в редакторе, если включена кнопка метаблока прогресса
    /// в <c>SaveSettings</c>.
    /// </summary>
    public class QuestProgressSettings : ScriptableObject
    {
        /// <summary>
        /// Учитываемый квест и его вес в расчёте прогресса.
        /// </summary>
        [Serializable]
        public class Entry
        {
            [SerializeField, DbRecord(typeof(QuestModel)), HideLabel, HorizontalGroup]
            private string quest;

            [SerializeField, Min(0f),
             Tooltip("Вес квеста в прогрессе: процент = сумма весов завершённых × 100 / сумма всех весов."), HideLabel,
             HorizontalGroup]
            private int weight = 10;

            /// <summary>GUID квеста.</summary>
            public string Quest => quest;

            /// <summary>Вес квеста в расчёте (не меньше 0).</summary>
            public int Weight => weight;
        }

        [SerializeField] private Entry[] quests = new Entry[0];

        /// <summary>Учитываемые квесты с весами.</summary>
        public Entry[] Quests => quests;
    }
}
