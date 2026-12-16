using Vortex.Sdk.Quests.Conditions;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Sdk.Quests.QuestRewardLogics;
using Vortex.Sdk.Quests.QuestsLogics;
using Vortex.Unity.DatabaseSystem.Presets;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Core.ConditionsLogic.Model;
using Vortex.Unity.ConditionsLogic.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.Quests
{
    [CreateAssetMenu(fileName = "Quest", menuName = "Database/Quest Preset")]
    public class QuestPreset : RecordPreset<QuestModel>
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeReference, ListDrawerSettings(CustomAddFunction = "AddConditionsGroup")]
        [InfoBox("Условия старта: AND между группами (нужны ВСЕ — только тогда квест открывается) и внутри " +
                 "группы. Отслеживание атомарное — подписка только на первый невыполненный блокер. Не путать " +
                 "с OR-логикой условий прерывания. Пусто = стартует сразу.")]
        private QuestConditions[] startConditions = new QuestConditions[0];

        /// <summary>
        /// Условия для запуска квеста
        /// </summary>
        public QuestConditions[] StartConditions => startConditions;

        [InfoBox("Квест не может закончиться как Failed. В этом случае его состояние вернется в Locked")]
        [SerializeField]
        private bool unFailable;

        /// <summary>
        /// Квест не может закончиться как Failed. В этом случае его состояние вернется в Locked
        /// </summary>
        public bool UnFailable => unFailable;

        [SerializeReference, ListDrawerSettings(CustomAddFunction = "AddInterruptConditionsGroup")]
        [InfoBox("Условия прерывания: OR между группами (сработала ЛЮБАЯ — квест уходит в Blocked), " +
                 "AND внутри группы. НЕ атомарно — альтернативность, слежка за всеми группами сразу. Не путать " +
                 "с AND-логикой условий старта. Пусто = квест непрерываем.")]
        private QuestConditions[] interruptConditions = new QuestConditions[0];

        /// <summary>
        /// Условия прерывания квеста (OR между группами). Переносятся в модель тем же CopyFrom, что startConditions.
        /// </summary>
        public QuestConditions[] InterruptConditions => interruptConditions;

        [InfoBox("Разрешён обратный выход из Blocked при снятии условий прерывания. Выкл. = блок навсегда " +
                 "(до Reset/новой игры).")]
        [SerializeField]
        private bool blockRemovable;

        /// <summary>
        /// Обратимость блокировки. Переносится в модель как [NotPOCO] (из пресета, в сейв не пишется).
        /// </summary>
        public bool BlockRemovable => blockRemovable;

        [Header("Quest Logic")]
        [InfoBox("Квест запускает автоматически если все условия запуска выполнены")]
        [SerializeField]
        private bool autorun;

        /// <summary>
        /// Квест запускает автоматически если все условия запуска выполнены
        /// </summary>
        public bool Autorun => autorun;

        [InfoBox("Приоритет квеста: больше — раньше в проходах контроллера; отрицательные допустимы. " +
                 "По умолчанию 0.")]
        [SerializeField]
        private int priority;

        /// <summary>
        /// Приоритет квеста: больше — раньше в проходах контроллера; отрицательные допустимы. 0 (по умолчанию) —
        /// порядок как до доработки. Переносится в модель (<see cref="QuestModel.Priority"/>) как [NotPOCO]:
        /// из пресета, в рантайме не меняется, в сейв не пишется.
        /// </summary>
        public int Priority => priority;

        [SerializeReference] private QuestLogic[] logic = new QuestLogic[0];

        /// <summary>
        /// Логика квеста.
        /// Состоит из очереди атомарных состояний.
        /// Квест завершается при завершении всех логик или при прерывание как Fail
        /// </summary>
        public QuestLogic[] Logics => logic;

        /// <summary>
        /// Награды за выполнение квеста
        /// </summary>
        [SerializeReference] private QuestRewardLogic[] rewards = new QuestRewardLogic[0];

        public QuestRewardLogic[] Rewards => rewards;

#if UNITY_EDITOR

        private void AddConditionsGroup()
        {
            var ar = new QuestConditions[startConditions.Length + 1];
            startConditions.CopyTo(ar, 0);
            ar[startConditions.Length] = new QuestConditions();
            startConditions = ar;
        }

        private void AddInterruptConditionsGroup()
        {
            var ar = new QuestConditions[interruptConditions.Length + 1];
            interruptConditions.CopyTo(ar, 0);
            ar[interruptConditions.Length] = new QuestConditions();
            interruptConditions = ar;
        }

        private void OnValidate()
        {
            type = RecordTypes.MultiInstance;
        }

        /// <summary>
        /// Самопроверка для Data Tests: собирает замечания вложенных условий, логик и наград, которые реализуют
        /// <see cref="ISelfCheck"/>. Своё правило у пресета одно — пустой слот условия (в группе или внутри
        /// гейта): слот без выбранного типа или условие, класс которого переименован без <c>[MovedFrom]</c>.
        /// В рантайме такой слот обрывает проверку условий исключением.
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            AddConditions(issues, nameof(startConditions), startConditions);
            AddConditions(issues, nameof(interruptConditions), interruptConditions);
            for (var i = 0; i < logic.Length; i++)
                issues.AddNested($"{nameof(logic)}[{i}]", logic[i]);
            for (var i = 0; i < rewards.Length; i++)
                issues.AddNested($"{nameof(rewards)}[{i}]", rewards[i]);
            return issues;
        }

        private static void AddConditions(List<SelfCheckIssue> issues, string field, QuestConditions[] groups)
        {
            for (var i = 0; i < groups.Length; i++)
            {
                if (groups[i] == null)
                    continue;
                AddConditionList(issues, $"{field}[{i}].conditions", groups[i].Conditions);
            }
        }

        /// <summary>Пустые слоты и замечания условий списка; в гейты — рекурсивно</summary>
        private static void AddConditionList(List<SelfCheckIssue> issues, string field,
            IReadOnlyList<ConditionLogic> conditions)
        {
            for (var j = 0; j < conditions.Count; j++)
            {
                var path = $"{field}[{j}]";
                var condition = conditions[j];
                if (condition == null)
                {
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        "пустой слот условия: тип не выбран или класс условия переименован без [MovedFrom]."));
                    continue;
                }

                issues.AddNested(path, condition);
                if (condition is LogicGateCondition gate)
                    AddConditionList(issues, $"{path}.conditions", gate.Conditions);
            }
        }
#endif
    }
}