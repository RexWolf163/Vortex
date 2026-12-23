using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Execution;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Журнал кадра: добавление одноразовых записей и правило перехода. Записи только добавляются — логикой своего кадра,
    /// автора подставляет основа; меняться и удаляться они не могут. Теги — ключи словаря; основа толкует только свои
    /// системные теги: «переход исполнен», «эффекты исполнены» и «данные постановщика» добавляет сама, «запрещаю
    /// переход» добавляет защита в журнал корневого кадра корня перехода. Переход принят, если в журнале корневого кадра
    /// есть «переход исполнен» и «эффекты исполнены» и нет «запрещаю переход».
    /// </summary>
    public static class JournalController
    {
        /// <summary>Добавить запись в журнал своего кадра</summary>
        /// <param name="metadata">Метаданные кадра логики</param>
        /// <param name="tags">Теги — ключи словаря; копируются</param>
        /// <param name="content">Содержимое; для основы непрозрачно, неизменяемость — протокол периферии</param>
        /// <returns>
        /// Добавлена; нет — метаданные не текущего кадра, пустые теги или тег, который добавляет только основа, или
        /// «запрещаю переход» вне журнала корневого кадра наложения или снятия (ошибка в лог)
        /// </returns>
        public static bool AddRecord(this CallMetadata metadata, IReadOnlyList<string> tags, object content)
        {
            if (!BaseState.IsCurrentFrame(metadata))
            {
                BattleBaseTools.Error("Запись журнала добавляет только логика своего кадра.");
                return false;
            }

            var author = BaseState.Frame.Value.Author;

            if (tags == null)
            {
                BattleBaseTools.Error("Запись журнала без тегов.");
                return false;
            }

            var copy = new string[tags.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var tag = tags[i];
                if (string.IsNullOrEmpty(tag))
                {
                    BattleBaseTools.Error("Пустой тег записи журнала.");
                    return false;
                }

                if (JournalTags.IsBaseOnly(tag))
                {
                    BattleBaseTools.Error($"Тег «{tag}» добавляет только основа.");
                    return false;
                }

                if (string.Equals(tag, JournalTags.ForbidTransition, StringComparison.Ordinal) &&
                    !IsTransitionRootFrame(metadata))
                {
                    BattleBaseTools.Error("«Запрещаю переход» действует только в журнале корневого кадра наложения " +
                                          "или снятия.");
                    return false;
                }

                copy[i] = tag;
            }

            metadata.JournalRecords.Add(new JournalRecord(author, Array.AsReadOnly(copy), content));
            return true;
        }

        /// <summary>
        /// Добавить запись основы с одним системным тегом — однократно: тег уже есть в журнале — ничего. Автор — носитель
        /// основы и вид кадра, из которого запись сделана
        /// </summary>
        /// <param name="metadata">Метаданные, в чей журнал пишется запись</param>
        /// <param name="tag">Системный тег основы</param>
        /// <param name="content">Содержимое</param>
        /// <param name="authorKind">Вид кадра-автора; null — вид самих метаданных</param>
        internal static void AddBaseRecord(CallMetadata metadata, string tag, object content, string authorKind = null)
        {
            if (HasTag(metadata, tag))
                return;

            metadata.JournalRecords.Add(new JournalRecord(BaseSignatures.Of(authorKind ?? metadata.CallKind),
                Array.AsReadOnly(new[] { tag }), content));
        }

        /// <summary>
        /// Переход корня допущен к эффектам: в журнале его корневого кадра есть «переход исполнен» и нет «запрещаю
        /// переход» — читает капсула кадра эффектов
        /// </summary>
        /// <param name="root">Корень наложения или снятия</param>
        internal static bool IsTransitionAllowed(RootView root) =>
            HasTag(root.Metadata, JournalTags.TransitionExecuted) && !HasTag(root.Metadata, JournalTags.ForbidTransition);

        /// <summary>
        /// Переход корня принят: допущен к эффектам и эффекты исполнены — в журнале корневого кадра есть «эффекты
        /// исполнены». Кадр эффектов не встал или не исполнился (предел цепочки, лимит ImpactWave, недоступность) —
        /// переход не принят, как при запрете. Читает делегат
        /// </summary>
        /// <param name="root">Корень наложения или снятия</param>
        internal static bool IsTransitionAccepted(RootView root) =>
            IsTransitionAllowed(root) && HasTag(root.Metadata, JournalTags.EffectsExecuted);

        /// <summary>В журнале есть запись с тегом</summary>
        internal static bool HasTag(CallMetadata metadata, string tag)
        {
            foreach (var record in metadata.JournalRecords)
                foreach (var recordTag in record.Tags)
                    if (string.Equals(recordTag, tag, StringComparison.Ordinal))
                        return true;
            return false;
        }

        /// <summary>Метаданные — корневой кадр корня «наложение» или «снятие»</summary>
        private static bool IsTransitionRootFrame(CallMetadata metadata) =>
            metadata.Root != null && ReferenceEquals(metadata.Root.Metadata, metadata) &&
            (string.Equals(metadata.CallKind, CallKinds.Apply, StringComparison.Ordinal) ||
             string.Equals(metadata.CallKind, CallKinds.Remove, StringComparison.Ordinal));
    }
}
