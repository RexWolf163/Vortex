#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.ImpactRules.Logics
{
    /// <summary>
    /// Редакторная часть логики слота: самопроверка класса и параметров, индикация приоритета реакции по шкале ассета
    /// настроек основы. Данные не меняет.
    /// </summary>
    public abstract partial class SlotLogic : ISelfCheck
    {
        /// <summary>Имя сериализуемого поля «виды обращения» — путь замечания для самопроверок других пакетов</summary>
        public const string AnsweredKindsField = nameof(answeredKinds);

        /// <summary>Имя сериализуемого поля «приоритет» — путь замечания для самопроверок других пакетов</summary>
        public const string PriorityField = nameof(priority);

        private static BattleSystemImpactRulesSettings _editorSettings;

        /// <summary>Заголовок раскладушки логики в инспекторе — имя её типа</summary>
        protected string SlotTitle => GetType().Name;

        /// <summary>Описание логики над её параметрами</summary>
        [OnInspectorGUI, PropertyOrder(-100), InfoBox("$Description")]
        private void DrawDescription()
        {
        }

        /// <summary>
        /// Самопроверка: свой <c>[Serializable]</c> и конструктор без параметров; виды обращения без пустых и повторов;
        /// объявленные виды — переопределён шаг капсулы; понимаемые типы — пешки основы; затем — параметры наследника.
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            var type = GetType();
            if (!type.IsDefined(typeof(SerializableAttribute), false))
                issues.Add(Error(string.Empty, $"Класс {type.Name} без собственного [Serializable]."));
            if (type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                    Type.EmptyTypes, null) == null)
                issues.Add(Error(string.Empty, $"У класса {type.Name} нет конструктора без параметров."));

            CheckKinds(issues);
            CheckPawnType(issues, "SourceType", SourceType);
            CheckPawnType(issues, "TargetType", TargetType);
            SelfCheckParameters(issues);
            return issues;
        }

        /// <summary>Самопроверка параметров наследника; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected virtual void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
        }

        private void CheckKinds(List<SelfCheckIssue> issues)
        {
            var kinds = answeredKinds;
            if (kinds == null)
            {
                issues.Add(Error(nameof(answeredKinds), "Виды обращения не заданы (null)."));
                return;
            }

            var settings = EditorSettings;
            if (settings == null)
                issues.Add(Error(nameof(answeredKinds), "Нет ассета настроек основы — каталог видов не проверить."));
            var catalog = new HashSet<string>(CallKindOptions(), StringComparer.Ordinal);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kind in kinds)
            {
                if (string.IsNullOrEmpty(kind))
                    issues.Add(Error(nameof(answeredKinds), "Пустой вид обращения."));
                else if (!seen.Add(kind))
                    issues.Add(Error(nameof(answeredKinds), $"Вид обращения «{kind}» повторяется."));
                else if (settings != null && !catalog.Contains(kind))
                    issues.Add(Error(nameof(answeredKinds), $"Вида обращения «{kind}» нет в каталоге видов."));
            }

            if (seen.Count > 0 && !Overrides(nameof(ExecuteCapsule)))
                issues.Add(Error(nameof(answeredKinds),
                    "Логика объявила виды обращения, но шаг капсулы не переопределён."));
        }

        private IEnumerable<string> CallKindOptions()
        {
            var settings = EditorSettings;
            if (settings == null)
                yield break;
            foreach (var entry in settings.CallKindCatalog)
                if (entry != null && !string.IsNullOrEmpty(entry.Key))
                    yield return entry.Key;
        }

        /// <summary>
        /// Теги словаря журнала кадра — источник выпадающего списка для тегов в пресетах логик-наследников
        /// (<c>ValueDropdown("@JournalTagOptions()")</c>)
        /// </summary>
        protected IEnumerable<string> JournalTagOptions()
        {
            var settings = EditorSettings;
            if (settings == null)
                yield break;
            foreach (var entry in settings.JournalTagCatalog)
                if (entry != null && !string.IsNullOrEmpty(entry.Key))
                    yield return entry.Key;
        }

        /// <summary>
        /// Самопроверка тегов пресета логики-наследника: тег не пуст, есть в словаре журнала кадра и не из тех, что
        /// добавляет только основа
        /// </summary>
        /// <param name="issues">Замечания — дописываются</param>
        /// <param name="field">Имя поля пресета</param>
        /// <param name="tags">Теги пресета</param>
        protected void CheckJournalTags(List<SelfCheckIssue> issues, string field, IEnumerable<string> tags)
        {
            var dictionary = new HashSet<string>(JournalTagOptions(), StringComparer.Ordinal);
            foreach (var tag in tags)
            {
                if (string.IsNullOrEmpty(tag))
                    issues.Add(Error(field, "Пустой тег журнала."));
                else if (JournalTags.IsBaseOnly(tag))
                    issues.Add(Error(field, $"Тег «{tag}» добавляет только основа."));
                else if (EditorSettings != null && !dictionary.Contains(tag))
                    issues.Add(Error(field, $"Тега «{tag}» нет в словаре тегов журнала."));
            }
        }

        private static void CheckPawnType(List<SelfCheckIssue> issues, string field, Type type)
        {
            if (type != null && !typeof(BasePawn).IsAssignableFrom(type))
                issues.Add(Error(field, $"Понимаемый тип {type.Name} — не пешка основы."));
        }

        private bool Overrides(string method)
        {
            var parameter = method == nameof(ExecuteCapsule) ? typeof(CapsuleContext) : typeof(ReactionContext);
            var found = GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { parameter.MakeByRefType() }, null);
            return found != null && found.GetBaseDefinition().DeclaringType == typeof(SlotLogic) &&
                   found.DeclaringType != typeof(SlotLogic);
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);

        private static BattleSystemImpactRulesSettings EditorSettings
        {
            get
            {
                if (_editorSettings == null)
                    _editorSettings =
                        Resources.Load<BattleSystemImpactRulesSettings>(BattleSystemImpactRulesSettings.ResourcePath);
                return _editorSettings;
            }
        }

        private IEnumerable<ValueDropdownItem<int>> PriorityOptions()
        {
            var settings = EditorSettings;
            if (settings == null)
                yield break;
            foreach (var band in settings.PriorityScale)
                if (band != null)
                    yield return new ValueDropdownItem<int>($"{band.Key} ({band.Value})", band.Value);
        }

        private string PriorityBandLabel()
        {
            var settings = EditorSettings;
            if (settings == null)
                return "нет ассета настроек основы";

            PriorityBand found = null;
            foreach (var band in settings.PriorityScale)
                if (band != null && band.Value <= priority && (found == null || band.Value > found.Value))
                    found = band;
            return found == null ? "ниже шкалы" : $"{found.Key} +{priority - found.Value}";
        }

        /// <summary>У логики есть шаг реакции — приоритет для неё что-то значит</summary>
        private bool IsReactionLogic() => Overrides(nameof(ExecuteReaction));

        private bool HasPriorityWarning() => priority < ReservedPriority.Validator && IsReactionLogic();

        private string PriorityWarning() =>
            "Приоритет ниже валидатора: логика идёт после него, её правки валидатор не увидит.";
    }
}
#endif
