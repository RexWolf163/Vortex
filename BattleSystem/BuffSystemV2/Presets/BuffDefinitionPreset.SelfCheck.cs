#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Vortex.BattleSystem.BuffSystemV2.Controllers;
using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.BuffSystemV2.Model.Enums;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.BuffSystemV2.Presets
{
    /// <summary>
    /// Редакторная часть пресета баффа: самопроверка для тестов данных и её показ в инспекторе (из одного источника),
    /// блок повторов id слотов с кнопкой «Новый id», принуждение одиночности записи и выдача пустых id слотов в
    /// <c>OnValidate</c>, тексты подсказок стэкинга и поведения вне боя.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Правила построения описания — общий перечислитель нарушений правил баффов
    /// (<c>BuffDefinitionBuildRules.CollectViolations</c>, отклонение О-74): рантайм-построение бросает по первому,
    /// здесь — все, с путём поля. Только пресету принадлежат «список логик пуст» и уникальность непустых ключей импорта
    /// (основной список вместе со слотом «вне боя»). Параметры логик проверяют их собственные самопроверки (хук
    /// <c>SlotLogic</c>, вложенные замечания): у одного экземпляра в двух слотах они придут дважды, под двумя путями.
    /// </para>
    /// <para>
    /// Самопроверка и подсказки только читают; показ самопроверки в инспекторе держит кэш до изменения данных
    /// (<c>OnValidate</c>, кнопка «Новый id»). <c>OnValidate</c> пишет данные (тип записи, пустые id) и
    /// помечает ассет изменённым только при изменении; срабатывает и при загрузке ассета (отклонение О-76). Кнопка
    /// «Новый id» при множественном выделении работает только с первым выделенным пресетом. Публичных свойств в этой
    /// части не добавлять — см. основной файл пресета.
    /// </para>
    /// </remarks>
    public sealed partial class BuffDefinitionPreset : ISelfCheck
    {
        /// <summary>
        /// Самопроверка пресета: пустой список логик; все нарушения правил построения описания (путь — слот, его id
        /// или ключ); вложенные замечания логик основного списка и слота «вне боя»; повтор непустого ключа импорта
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => IssuesFrom(CollectViolations());

        /// <summary>Нарушения правил построения описания — один проход общего перечислителя</summary>
        private List<BuffDefinitionViolation> CollectViolations()
        {
            var violations = new List<BuffDefinitionViolation>();
            BuffDefinitionBuildRules.CollectViolations(logics, outOfBattle, violations);
            return violations;
        }

        /// <summary>
        /// Замечания самопроверки из готового списка нарушений: пустой список логик, нарушения с путём поля и советом,
        /// вложенные замечания логик, повтор ключа импорта
        /// </summary>
        /// <param name="violations">Нарушения этого пресета, собранные <see cref="CollectViolations"/></param>
        private List<SelfCheckIssue> IssuesFrom(List<BuffDefinitionViolation> violations)
        {
            var issues = new List<SelfCheckIssue>();
            if (logics != null && logics.Length == 0)
                issues.Add(new SelfCheckIssue(nameof(logics), SelfCheckIssueKind.Error, "Список логик пуст."));

            var mainCount = logics == null ? 0 : logics.Length;
            for (var i = 0; i < violations.Count; i++)
                issues.Add(new SelfCheckIssue(ViolationPath(violations[i], mainCount), SelfCheckIssueKind.Error,
                    ViolationMessage(violations[i], mainCount)));

            if (logics != null)
                for (var i = 0; i < logics.Length; i++)
                    if (logics[i] != null)
                        issues.AddNested(SlotPath(i, mainCount), logics[i]);
            if (outOfBattle != null)
                issues.AddNested(nameof(outOfBattle), outOfBattle);

            if (logics != null)
                AddRepeatedImportKeys(issues, violations);
            return issues;
        }

        /// <summary>Нарушения для показа в инспекторе — кэш; null — пересобрать на ближайшей перерисовке</summary>
        private List<BuffDefinitionViolation> _shownViolations;

        /// <summary>Замечания для показа в инспекторе — кэш, собранный из <see cref="_shownViolations"/></summary>
        private List<SelfCheckIssue> _shownIssues;

        /// <summary>
        /// Замечания самопроверки и блок повторов id слотов под полями пресета: нарушения и замечания собираются один
        /// раз на обе части и до изменения данных (кэш сбрасывают <see cref="OnValidate"/> и кнопка «Новый id»), на
        /// перерисовке — только показ
        /// </summary>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawSelfCheck()
        {
            if (_shownViolations == null)
            {
                _shownViolations = CollectViolations();
                _shownIssues = IssuesFrom(_shownViolations);
            }

            var violations = _shownViolations;
            var issues = _shownIssues;
            for (var i = 0; i < issues.Count; i++)
            {
                var issue = issues[i];
                EditorGUILayout.HelpBox(
                    string.IsNullOrEmpty(issue.Field) ? issue.Message : $"{issue.Field}: {issue.Message}",
                    issue.Kind switch
                    {
                        SelfCheckIssueKind.Error => MessageType.Error,
                        SelfCheckIssueKind.Warning => MessageType.Warning,
                        _ => MessageType.Info
                    });
            }

            DrawRepeatedSlotIds(violations);
        }

        /// <summary>
        /// Блок повторов id слотов: строка на каждое повторное вхождение («logics[3] (Тип): id повторяет logics[1]») и
        /// кнопка «Новый id» у неё; первое вхождение сохраняет id. Данные — из перечислителя нарушений; блока нет, если
        /// повторов нет
        /// </summary>
        /// <param name="violations">Нарушения этого пресета, собранные <see cref="CollectViolations"/></param>
        private void DrawRepeatedSlotIds(List<BuffDefinitionViolation> violations)
        {
            var mainCount = logics == null ? 0 : logics.Length;
            var header = false;
            for (var i = 0; i < violations.Count; i++)
            {
                var violation = violations[i];
                if (violation.Kind != BuffDefinitionViolationKind.RepeatedSlotId)
                    continue;
                if (!header)
                {
                    EditorGUILayout.LabelField("Повторы id слотов", EditorStyles.boldLabel);
                    header = true;
                }

                var slot = SlotAt(violation.Slot, mainCount);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(
                    $"{SlotPath(violation.Slot, mainCount)} ({slot.GetType().Name}): id повторяет " +
                    SlotPath(violation.FirstSlot, mainCount));
                if (GUILayout.Button("Новый id", GUILayout.Width(90)))
                {
                    Undo.RecordObject(this, "Новый id слота");
                    slot.ResetSlotId();
                    EditorUtility.SetDirty(this);
                    ResetShownSelfCheck();
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        /// <summary>
        /// Принудить тип записи к одиночной (логики описания общие для экземпляров; канон Vortex <c>MapLevelPreset</c>) и
        /// выдать id пустым слотам основного списка и слоту «вне боя» (отклонение О-76). Пометка ассета изменённым — только
        /// при изменении. Пустые слоты пропускаются (их ловит самопроверка); массив логик null — громкий отказ. Данные
        /// изменены — кэш показа самопроверки сбрасывается
        /// </summary>
        private void OnValidate()
        {
            ResetShownSelfCheck();
            if (type != RecordTypes.Singleton)
            {
                type = RecordTypes.Singleton;
                Debug.LogWarning(
                    $"[BuffDefinitionPreset] {name}: тип записи принудительно установлен в Singleton — логики " +
                    "описания общие для всех экземпляров баффа.", this);
                EditorUtility.SetDirty(this);
            }

            var issued = false;
            for (var i = 0; i < logics.Length; i++)
            {
                var logic = logics[i];
                if (logic == null || logic.HasSlotId)
                    continue;
                logic.ResetSlotId();
                issued = true;
            }

            if (outOfBattle != null && !outOfBattle.HasSlotId)
            {
                outOfBattle.ResetSlotId();
                issued = true;
            }

            if (issued)
                EditorUtility.SetDirty(this);
        }

        /// <summary>Сбросить кэш показа самопроверки — пересоберётся на ближайшей перерисовке</summary>
        private void ResetShownSelfCheck()
        {
            _shownViolations = null;
            _shownIssues = null;
        }

        /// <summary>Подсказка правила стэкинга: заголовок, текущее правило, повторное наложение, врождённые</summary>
        /// <exception cref="InvalidOperationException">Неизвестное правило стэкинга</exception>
        private string StackBehaviorHint()
        {
            var rule = stackBehavior switch
            {
                StackBehavior.Stack => "Stack — новый экземпляр добавляется рядом, действуют все.",
                StackBehavior.Refresh =>
                    "Refresh — если сильнейший из прежних сильнее нового, новый не ложится («потеря баффа», факт); " +
                    "иначе — как Replace.",
                StackBehavior.Replace =>
                    "Replace — каждый прежний экземпляр этого пресета проходит снятие, затем новый — применение.",
                StackBehavior.Ignore =>
                    "Ignore — новый ложится рядом; действует сильнейший из не отключённых, при равной силе — раньше " +
                    "наложенный; после снятия действующего им становится следующий сильнейший. Сроки идут у всех не " +
                    "отключённых, включая недействующих.",
                _ => throw new InvalidOperationException($"Неизвестное правило стэкинга «{stackBehavior}».")
            };

            return "Наложение этого пресета на носитель, где он уже висит.\n" + rule + "\n" +
                   "Несколько наложений в одном действии (например, серия ударов с шансом) проходят это правило по " +
                   "очереди: каждое — против уже лежащих, включая наложенные этим же действием: Stack — экземпляров " +
                   "несколько; Replace — остаётся последний, у вытесненных срабатывают эффекты снятия; Refresh — " +
                   "вытесняет, если не слабее, иначе потеря баффа; Ignore — лежат все, действует сильнейший.\n" +
                   "Врождённые экземпляры заменой не снимаются; пресет врождённого баффа — Ignore (проверяет пресет " +
                   "бойца).";
        }

        /// <summary>Подсказка поведения вне боя: обнуление (слот пуст) или объявления логики слота</summary>
        private string OutOfBattleHint()
        {
            if (outOfBattle == null)
                return "Слот пуст — обнуление: на выходе из боя бафф снимается.";
            return $"{outOfBattle.GetType().Name} — {outOfBattle.Description}\n" +
                   (outOfBattle.ModifiersOutOfBattle
                       ? "Модификаторы вне боя: да — входят в пересчёт вне боя.\n"
                       : "Модификаторы вне боя: нет — вне боя не действуют.\n") +
                   (outOfBattle.DefersApplyEffects
                       ? "Откладывает эффекты применения: да — вне боя наложение создаёт экземпляр и проводит стэкинг " +
                         "без эффектов применения; на входе в бой эффекты применения срабатывают, источник — сам " +
                         "носитель; на выходе из боя снимается.\n"
                       : "Откладывает эффекты применения: нет.\n") +
                   "Реакции баффа вне боя работают, как у остальных действующих; логика, которой нужно молчать вне " +
                   "боя, проверяет режим сама.";
        }

        /// <summary>
        /// Уникальность непустых ключей импорта по основному списку и слоту «вне боя»: повтор — ошибка у позднего
        /// слота. Слоты с нарушением «общий экземпляр» (позиции — из списка нарушений) не сравниваются: у них своё
        /// нарушение
        /// </summary>
        /// <param name="issues">Замечания пресета</param>
        /// <param name="violations">Нарушения этого пресета, собранные <see cref="CollectViolations"/></param>
        private void AddRepeatedImportKeys(List<SelfCheckIssue> issues, List<BuffDefinitionViolation> violations)
        {
            var mainCount = logics.Length;
            var slotCount = mainCount + (outOfBattle == null ? 0 : 1);
            var shared = new bool[slotCount];
            for (var v = 0; v < violations.Count; v++)
                if (violations[v].Kind == BuffDefinitionViolationKind.SharedInstance)
                    shared[violations[v].Slot] = true;

            for (var i = 0; i < slotCount; i++)
            {
                var slot = SlotAt(i, mainCount);
                if (slot == null || shared[i] || string.IsNullOrEmpty(slot.Key))
                    continue;
                for (var j = 0; j < i; j++)
                {
                    var earlier = SlotAt(j, mainCount);
                    if (earlier == null || shared[j] || !string.Equals(earlier.Key, slot.Key, StringComparison.Ordinal))
                        continue;
                    issues.Add(new SelfCheckIssue($"{SlotPath(i, mainCount)}.key", SelfCheckIssueKind.Error,
                        $"Ключ импорта «{slot.Key}» повторяет {SlotPath(j, mainCount)} — повторный импорт не найдёт " +
                        "слот однозначно."));
                    break;
                }
            }
        }

        /// <summary>Логика слота по позиции: основной список, затем «вне боя» (позиция <paramref name="mainCount"/>)</summary>
        private BuffLogic SlotAt(int slot, int mainCount) => slot == mainCount ? outOfBattle : logics[slot];

        /// <summary>Путь поля слота: <c>logics[i]</c>, <c>outOfBattle</c>; −1 — список целиком</summary>
        private static string SlotPath(int slot, int mainCount) =>
            slot < 0 ? "logics" : slot == mainCount ? "outOfBattle" : $"logics[{slot}]";

        /// <summary>Путь поля нарушения: слот, его id, ключ или вид обращения</summary>
        private static string ViolationPath(in BuffDefinitionViolation violation, int mainCount)
        {
            var slot = SlotPath(violation.Slot, mainCount);
            return violation.Kind switch
            {
                BuffDefinitionViolationKind.EmptySlotId => $"{slot}.slotId",
                BuffDefinitionViolationKind.RepeatedSlotId => $"{slot}.slotId",
                BuffDefinitionViolationKind.EmptyKeyName => $"{slot}.keys[#{violation.KeyIndex}]",
                BuffDefinitionViolationKind.KeyHasSeparator => $"{slot}.keys[{violation.Name}]",
                BuffDefinitionViolationKind.RepeatedKeyName => $"{slot}.keys[{violation.Name}]",
                BuffDefinitionViolationKind.ForeignKeyWithoutOwner => $"{slot}.keys[{violation.Name}]",
                BuffDefinitionViolationKind.OutOfBattleCallKind => $"{slot}.callKinds[{violation.Name}]",
                _ => slot
            };
        }

        /// <summary>Текст замечания: текст нарушения (общий с рантаймом) и совет дизайнеру по причине</summary>
        private static string ViolationMessage(in BuffDefinitionViolation violation, int mainCount)
        {
            var text = violation.Describe(mainCount);
            text = char.ToUpperInvariant(text[0]) + text.Substring(1) + ".";
            return violation.Kind switch
            {
                BuffDefinitionViolationKind.SharedInstance => text + " Удалите этот слот и добавьте логику заново.",
                BuffDefinitionViolationKind.EmptySlotId =>
                    text + " Id выдаётся при добавлении слота и при открытии ассета с пустым id.",
                BuffDefinitionViolationKind.RepeatedSlotId =>
                    text + " Повтор возникает после копирования слота или правки ассета вне инспектора — нажмите " +
                    "«Новый id» в блоке повторов под пресетом.",
                _ => text
            };
        }
    }
}
#endif
