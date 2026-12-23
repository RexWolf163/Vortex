using System;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Вход пакета из чужой рассылки или с кадра: работа идёт, только пока бой в «бою», а исключение уводит бой в
    /// «Отказ». Без этого завершения корней и действий только пишут исключение в лог, и ожидающий не узнал бы о сбое.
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
            if (BattleBus.Data.State != BattleState.Battle)
                return;

            try
            {
                work();
            }
            catch (Exception exception)
            {
                if (BattleBus.Data.State == BattleState.Battle)
                    BattleBus.Fault($"Способности: {entry}.", exception);
                else
                    AbilityLogicsTools.Error($"Способности, бой уже не в «бою»: {entry}. {exception}");
            }
        }
    }
}
