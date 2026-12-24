using System;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Вход пакета из чужой рассылки, из расчёта или с кадра: работа идёт, только пока бой в «бою» (кроме ответа об
    /// отмене), а исключение уводит бой в «Отказ». Без этого завершения корней и действий только пишут исключение в лог, и
    /// ожидающий не узнал бы о сбое.
    /// </summary>
    /// <remarks>
    /// Не для подписчиков факта, изгнания, простоя боя, хода и смены этапа: бой там отказывает сам, а его операции
    /// отклоняет — оттуда исключение бросают дальше.
    /// </remarks>
    internal static class BattleEntryController
    {
        /// <summary>Выполнить работу входа; вне «боя» — ничего</summary>
        /// <param name="entry">Название входа для сообщения об отказе</param>
        /// <param name="work">Работа</param>
        internal static void Run(string entry, Action work)
        {
            if (BattleBus.Data.State == BattleState.Battle)
                RunAtAnyState(entry, work);
        }

        /// <summary>
        /// Выполнить работу на любом этапе боя — для ответа, который ждут и после выхода из него. Исключение вне «боя»
        /// или когда бой отклонил перевод в «Отказ» — ошибка в лог
        /// </summary>
        /// <param name="entry">Название входа для сообщения об отказе</param>
        /// <param name="work">Работа</param>
        internal static void RunAtAnyState(string entry, Action work)
        {
            try
            {
                work();
            }
            catch (Exception exception)
            {
                // Изнутри шага и рассылки боя «Отказ» отклоняется — тогда причина остаётся хотя бы в логе
                if (BattleBus.Data.State == BattleState.Battle && BattleBus.Fault($"Способности: {entry}.", exception))
                    return;
                AbilityLogicsTools.Error($"Способности, бой в «{BattleBus.Data.State}»: {entry}. {exception}");
            }
        }
    }
}
