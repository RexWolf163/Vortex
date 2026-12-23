#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Traits.Logics
{
    /// <summary>
    /// Редакторная часть реакции черты: выпадающий список видов кадра из каталога видов настроек основы и самопроверка
    /// роли — видов обращения капсулы нет, виды кадра без пустых и повторов, из каталога и не вид подписи реакций;
    /// затем — параметры конкретной реакции. Данные не меняет.
    /// </summary>
    public abstract partial class TraitReaction
    {
        /// <summary>Имя сериализуемого поля «виды кадра» — путь замечания для самопроверок других пакетов</summary>
        public const string FrameKindsField = nameof(frameKinds);

        private static BattleSystemImpactRulesSettings _editorSettings;

        /// <summary>Самопроверка роли реакции черты; параметры конкретной реакции — в <see cref="SelfCheckReaction"/></summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        protected sealed override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            if (AnsweredKinds is { Count: > 0 })
                issues.Add(Error(AnsweredKindsField,
                    "У реакции черты есть виды обращения капсулы — реакция отвечает только на кадры (виды кадра)."));
            if (frameKinds == null)
                issues.Add(Error(nameof(frameKinds), "Виды кадра не заданы (null)."));
            else
                CheckFrameKinds(issues);
            SelfCheckReaction(issues);
        }

        /// <summary>Самопроверка параметров конкретной реакции; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected virtual void SelfCheckReaction(List<SelfCheckIssue> issues)
        {
        }

        /// <summary>
        /// Виды кадра без пустых и повторов, не вид подписи реакций (кадра такого вида нет) и из каталога видов; без
        /// ассета настроек каталог не сверяется — об этом пишет самопроверка логики основы
        /// </summary>
        private void CheckFrameKinds(List<SelfCheckIssue> issues)
        {
            var settings = EditorSettings;
            var catalog = new HashSet<string>(FrameKindOptions(), StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kind in frameKinds)
            {
                if (string.IsNullOrEmpty(kind))
                    issues.Add(Error(nameof(frameKinds), "Пустой вид кадра."));
                else if (!seen.Add(kind))
                    issues.Add(Error(nameof(frameKinds), $"Вид кадра «{kind}» повторяется."));
                else if (IsReactionSignature(kind))
                    issues.Add(Error(nameof(frameKinds),
                        $"«{kind}» — вид подписи реакций, кадра такого вида нет: реакция не сработает."));
                else if (settings != null && !catalog.Contains(kind))
                    issues.Add(Error(nameof(frameKinds), $"Вида кадра «{kind}» нет в каталоге видов."));
            }
        }

        /// <summary>
        /// Источник выпадающего списка видов кадра: ключи каталога видов настроек основы, кроме вида подписи реакций
        /// </summary>
        private IEnumerable<string> FrameKindOptions()
        {
            var settings = EditorSettings;
            if (settings == null)
                yield break;
            foreach (var entry in settings.CallKindCatalog)
                if (entry != null && !string.IsNullOrEmpty(entry.Key) && !IsReactionSignature(entry.Key))
                    yield return entry.Key;
        }

        /// <summary>Вид — вид подписи реакций основы: кадра такого вида нет, видом кадра он быть не может</summary>
        /// <param name="kind">Вид обращения</param>
        private static bool IsReactionSignature(string kind) =>
            string.Equals(kind, CallKinds.Reaction, StringComparison.Ordinal);

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);

        /// <summary>Ассет настроек основы в редакторе (кэш загрузки)</summary>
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
    }
}
#endif
