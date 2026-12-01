using Sirenix.OdinInspector;
using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Unity.UI.StateSwitcher
{
    /// <summary>
    /// Ведомый свитчер: повторяет номер состояния мастер-свитчера. При включении принимает текущее состояние
    /// мастера и подписывается на его смену; при выключении отписывается. Состояния сопоставляются по индексу —
    /// их число и имена должны совпадать с мастером (кнопка «Синхронизировать с мастером», редактор)
    /// </summary>
    [HideMonoScript]
    public class UISlaveStateSwitcher : UIStateSwitcher
    {
        [SerializeField, Required, PropertyOrder(-10), InfoBox("Мастер-свитчер: его состояние повторяется по индексу")]
        private UIStateSwitcher master;

        public UIStateSwitcher Master => master;

        private void OnEnable()
        {
            master.OnStateSwitch += Follow;
            Set(master.State);
        }

        private void OnDisable() => master.OnStateSwitch -= Follow;

        private void Follow(StateData _) => Set(master.State);

#if UNITY_EDITOR
        /// <summary>
        /// Число и имена состояний — как у мастера, по индексу. Недостающие добавляются пустыми, элементы уже
        /// настроенных не трогаются. Лишние не удаляются — ошибка в лог
        /// </summary>
        [Button("Синхронизировать с мастером"), PropertyOrder(-9), ShowIf("@master != null")]
        private void SyncWithMaster()
        {
            var source = master.States;
            var so = new UnityEditor.SerializedObject(this);
            var states = so.FindProperty("states");

            for (var i = states.arraySize; i < source.Length; i++)
            {
                states.InsertArrayElementAtIndex(i); // копия последнего — элементы чистим
                states.GetArrayElementAtIndex(i).FindPropertyRelative("stateItems").arraySize = 0;
            }

            for (var i = 0; i < source.Length; i++)
                states.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue = source[i].Name;

            so.ApplyModifiedProperties();

            if (states.arraySize > source.Length)
                Debug.LogError($"[UISlaveStateSwitcher] {name}: лишние состояния ({states.arraySize} при " +
                               $"{source.Length} у мастера) — удалите вручную", this);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            if (master == null)
                return;

            var issue = MasterIssue();
            if (issue != null)
                Debug.LogError($"[UISlaveStateSwitcher] {name}: {issue}", this);
        }

        /// <summary>Самопроверка для Data Tests: проверки свитчера и связь с мастером.</summary>
        public override IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>(base.SelfCheck());
            if (master == null)
            {
                issues.Add(new SelfCheckIssue(nameof(master), SelfCheckIssueKind.Error,
                    "Мастер-свитчер не задан — при включении будет исключение."));
                return issues;
            }

            var issue = MasterIssue();
            if (issue != null)
                issues.Add(new SelfCheckIssue(nameof(master), SelfCheckIssueKind.Error, issue));
            return issues;
        }

        // Ошибка связи с заданным мастером; null — ошибки нет
        private string MasterIssue()
        {
            if (master == this)
                return "мастер — сам свитчер";

            var own = States;
            var source = master.States;
            var mismatch = own.Length != source.Length;
            for (var i = 0; !mismatch && i < own.Length; i++)
                mismatch = own[i].Name != source[i].Name;
            return mismatch
                ? $"состояния не совпадают с мастером «{master.name}» — нажмите «Синхронизировать с мастером»"
                : null;
        }
#endif
    }
}
