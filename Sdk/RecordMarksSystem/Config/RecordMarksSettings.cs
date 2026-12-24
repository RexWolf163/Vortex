using UnityEngine;
using Vortex.Unity.CoreAssetsSystem;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.RecordMarksSystem.Config
{
    /// <summary>
    /// Декларативный список известных меток пакета <c>RecordMarksSystem</c> и их
    /// принадлежности к каналу сохранения. Единственная точка правды для валидации и bootstrap'а bus'а.
    ///
    /// Метки в <see cref="slotMarks"/> сохраняются вместе со слотом (<c>SaveController</c>) и
    /// сбрасываются при новой игре. Метки в <see cref="globalMarks"/> живут в
    /// <c>GlobalSaveController</c> — переживают слоты и рестарты.
    ///
    /// Списки не пересекаются, дубликатов не должно быть, пустых имён быть не должно (см. <c>OnValidate</c>).
    ///
    /// Реализует <see cref="ICoreAsset"/> — единственный экземпляр создаётся автоматически в
    /// <c>Assets/Resources/Settings/</c> контроллером Core Assets (<c>Tools → Vortex → Debug →
    /// Check Core Assets</c>, либо при включённом авто-режиме — на перезагрузке домена), поэтому
    /// bootstrap bus'а всегда находит ассет. Ручное создание через
    /// <c>Create → Vortex → Settings → RecordMarks</c> тоже доступно.
    /// </summary>
    [CreateAssetMenu(fileName = "RecordMarksSettings", menuName = "Vortex/Settings/RecordMarks")]
    public class RecordMarksSettings : ScriptableObject, ICoreAsset
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        /// <summary>
        /// Идентификаторы меток, сохраняемых per-slot. Рекомендуемая форма имени —
        /// дот-неймспейс: <c>"gallery.unlocked"</c>, <c>"codex.viewed"</c>.
        /// </summary>
        [SerializeField, Tooltip("Метки, сохраняемые в слоте через SaveController.")]
        private string[] slotMarks = new string[0];

        /// <summary>
        /// Идентификаторы меток, сохраняемых в глобальном хранилище
        /// (<c>GlobalSaveController</c>) — переживают слоты.
        /// </summary>
        [SerializeField, Tooltip("Метки, сохраняемые глобально через GlobalSaveController.")]
        private string[] globalMarks = new string[0];

        /// <summary>Имена меток per-slot. Read-only проекция.</summary>
        public string[] SlotMarks => slotMarks;

        /// <summary>Имена меток per-account. Read-only проекция.</summary>
        public string[] GlobalMarks => globalMarks;

#if UNITY_EDITOR
        private void OnValidate()
        {
            foreach (var issue in CheckMarks())
                Debug.LogWarning($"[RecordMarksSettings] {issue.Message}", this);
        }

        /// <summary>
        /// Самопроверка для Data Tests — правила OnValidate (предупреждения) и единственность ассета в папках
        /// <c>Resources</c> (ошибка).
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = CheckMarks();
            issues.AddResourcesDuplicates(this);
            return issues;
        }

        // Правила списков меток — общие для OnValidate и самопроверки
        private List<SelfCheckIssue> CheckMarks()
        {
            var issues = new List<SelfCheckIssue>();
            CheckEmptyOrDuplicate(slotMarks, nameof(slotMarks), issues);
            CheckEmptyOrDuplicate(globalMarks, nameof(globalMarks), issues);
            CheckCrossOverlap(issues);
            return issues;
        }

        private static void CheckEmptyOrDuplicate(string[] list, string listName, List<SelfCheckIssue> issues)
        {
            if (list == null) return;
            var seen = new HashSet<string>();
            for (var i = 0; i < list.Length; i++)
            {
                var mark = list[i];
                var field = $"{listName}[{i}]";
                if (string.IsNullOrWhiteSpace(mark))
                {
                    issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Warning, $"Пустое имя метки в '{listName}'."));
                    continue;
                }
                if (!seen.Add(mark))
                    issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Warning,
                        $"Дубликат метки '{mark}' в '{listName}'."));
            }
        }

        private void CheckCrossOverlap(List<SelfCheckIssue> issues)
        {
            if (slotMarks == null || globalMarks == null) return;
            var slot = new HashSet<string>(slotMarks);
            for (var i = 0; i < globalMarks.Length; i++)
            {
                var mark = globalMarks[i];
                if (!string.IsNullOrWhiteSpace(mark) && slot.Contains(mark))
                    issues.Add(new SelfCheckIssue($"{nameof(globalMarks)}[{i}]", SelfCheckIssueKind.Warning,
                        $"Метка '{mark}' присутствует и в slot, и в global. " +
                        "Одна метка может жить только в одном хранилище."));
            }
        }
#endif
    }
}
