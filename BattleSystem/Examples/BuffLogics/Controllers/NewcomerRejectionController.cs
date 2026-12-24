using System;
using System.Linq;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Controllers
{
    /// <summary>
    /// Отказ новому баффу в наложении: запись отказа и вопрос, отклонён ли новичок. Кого и когда отклонять, решают
    /// логики баффа.
    /// </summary>
    internal static class NewcomerRejectionController
    {
        /// <summary>Отклонить наложение: записать в журнал кадра «запрещаю переход»</summary>
        /// <param name="metadata">Метаданные кадра, в котором принято решение</param>
        /// <param name="newcomer">Новый бафф</param>
        /// <param name="reason">Почему отклонён — для текста исключения</param>
        /// <exception cref="InvalidOperationException">Основа не приняла запись</exception>
        internal static void Reject(CallMetadata metadata, TraitInstance newcomer, string reason)
        {
            if (!metadata.AddRecord(new[] { JournalTags.ForbidTransition }, null))
                throw new InvalidOperationException($"{newcomer}: основа не приняла отказ в наложении — {reason}.");
        }

        /// <summary>
        /// Новичок отклонён: в журнале корня его наложения есть «запрещаю переход», чья бы запись это ни была. Ответ
        /// окончателен только в дочернем кадре — после всех реакций корневого, какой бы ни был у них приоритет
        /// </summary>
        /// <param name="root">Корень наложения новичка</param>
        internal static bool IsRejected(RootView root) =>
            root.Metadata.Journal.Any(record => record.Tags.Contains(JournalTags.ForbidTransition));
    }
}
