using System.Collections.Generic;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Одноразовая запись журнала кадра: автор, теги и содержимое. Создаётся один раз и больше не меняется и не
    /// удаляется — «исправить» значит добавить новую запись. Автора подставляет основа. Содержимое для основы непрозрачно;
    /// его неизменяемость — протокол периферии: основа объект содержимого не меняет и не проверяет.
    /// </summary>
    public sealed class JournalRecord
    {
        internal JournalRecord(Signature author, IReadOnlyList<string> tags, object content)
        {
            Author = author;
            Tags = tags;
            Content = content;
        }

        /// <summary>Автор — подпись логики, добавившей запись (у записей основы — носитель основы)</summary>
        public Signature Author { get; }

        /// <summary>Теги — ключи словаря тегов; копия, неизменяема</summary>
        public IReadOnlyList<string> Tags { get; }

        /// <summary>Содержимое; для основы непрозрачно</summary>
        public object Content { get; }
    }
}
