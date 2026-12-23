using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Изгнание пешки из боя: заявка (пешка этого боя, ещё не изгнана и не в заявке) и её применение на простое —
    /// признак изгнания записи, перестройка списка доступных пешек и событие «изгнание применено». Запись остаётся в
    /// индексе до конца боя.
    /// </summary>
    internal static class BattleExileController
    {
        /// <summary>Заявка изгнания</summary>
        /// <param name="pawn">Пешка</param>
        /// <returns>Принята; нет — пешки нет в бою, она уже изгнана или в заявке (ошибка в лог)</returns>
        internal static bool Request(BasePawn pawn)
        {
            var data = BattleController.Data;
            var entry = data.Index.GetByPawn(pawn);
            if (entry == null)
                return Refuse("пешки нет в этом бою");
            if (entry.IsExiled || data.PendingExiles.Contains(entry))
                return Refuse($"пешка №{entry.Number} уже изгнана или ждёт изгнания");

            data.AddPendingExile(entry);
            return true;
        }

        /// <summary>
        /// Применить заявки: признак изгнания каждой записи, перестройка доступных пешек, затем событие «изгнание
        /// применено» по каждой изгнанной; исключение подписчика рассылку остальным не прерывает
        /// </summary>
        /// <returns>
        /// Проход простоя продолжать; нет — подписчик бросил исключение, и бой уходит в «Отказ»: этап сменится только в
        /// конце шага, до него бой ничего больше не принимает
        /// </returns>
        internal static bool ApplyPending()
        {
            var data = BattleController.Data;
            if (data.PendingExiles.Count == 0)
                return true;

            var exiled = new BasePawn[data.PendingExiles.Count];
            for (var i = 0; i < data.PendingExiles.Count; i++)
            {
                data.PendingExiles[i].MarkExiled();
                exiled[i] = data.PendingExiles[i].Pawn;
            }

            data.ClearPendingExiles();
            BattleRoster.Instance.Rebuild();
            var isDelivered = true;
            foreach (var pawn in exiled)
            {
                var exception = BattleBus.NotifyExiled(pawn);
                if (exception == null)
                    continue;
                isDelivered = false;
                BattleFaultController.Fail(BattleFailureSource.BattleException,
                    "подписчик изгнания бросил исключение", exception);
            }

            return isDelivered;
        }

        private static bool Refuse(string problem)
        {
            BattleTools.Error($"Изгнание отклонено: {problem}.");
            return false;
        }
    }
}
