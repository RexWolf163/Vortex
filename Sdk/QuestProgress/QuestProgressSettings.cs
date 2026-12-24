using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.Quests;
using Vortex.Unity.DatabaseSystem.Attributes;
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.QuestProgress
{
    /// <summary>
    /// Настройки прогресса прохождения: квесты, которые учитываются в расчёте, и их вес.
    /// Ассет лежит в <c>Resources/</c> под именем <see cref="QuestProgressController.ResourcePath"/>; создаётся
    /// <see cref="QuestProgressController"/> при первом запросе в редакторе, если включена кнопка метаблока прогресса
    /// в <c>SaveSettings</c>.
    /// </summary>
    public class QuestProgressSettings : ScriptableObject
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
#if UNITY_EDITOR
        /// <summary>Самопроверка для Data Tests: ассет в папках <c>Resources</c> должен быть один.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => SelfCheckResourcesDuplicates.Check(this);
#endif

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

#if UNITY_EDITOR
            /// <summary>Новая запись с весом по умолчанию.</summary>
            internal static Entry Create(string questGuid) => new() { quest = questGuid };
#endif
        }

        [SerializeField] private Entry[] quests = new Entry[0];

        /// <summary>Учитываемые квесты с весами.</summary>
        public Entry[] Quests => quests;

#if UNITY_EDITOR
        /// <summary>
        /// Добавляет в конец списка квесты, выделенные в окне Project: по порядку имён, с весом по умолчанию.
        /// Уже добавленные квесты и прочие выделенные ассеты пропускаются.
        /// </summary>
        [Button("Добавить выделенные"),
         Tooltip("Добавить квесты, выделенные в окне Project. Чтобы инспектор не переключился на них, закрепите его замком.")]
        private void AddSelected()
        {
            var added = Selection.objects.OfType<QuestPreset>()
                .Where(preset => quests.All(entry => entry.Quest != preset.GuidPreset))
                .OrderBy(preset => preset.name, Comparer<string>.Create(EditorUtility.NaturalCompare))
                .Select(preset => Entry.Create(preset.GuidPreset))
                .ToArray();

            if (added.Length == 0)
            {
                Debug.LogWarning("[QuestProgressSettings] Среди выделенных ассетов нет новых квестов.", this);
                return;
            }

            Undo.RecordObject(this, "Add selected quests");
            quests = quests.Concat(added).ToArray();
            EditorUtility.SetDirty(this);
        }
#endif
    }
}
