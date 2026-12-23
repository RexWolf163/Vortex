using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Помощник счётчиков действия для логик: поле счётчика пешки в наборе действия текущего кадра. Читают и пишут
    /// счётчик логики своего кадра — как любое поле ImpactWave (значение и накопитель; запись — в накопитель с подписью).
    /// Вне кадра логики и за пределами действия счётчиков нет.
    /// </summary>
    public static class ActionCounterController
    {
        /// <summary>Поле счётчика пешки в действии текущего кадра</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="key">Ключ счётчика — основы (<see cref="BaseCounterKeys"/>) или индивидуальный ключ пешки</param>
        /// <returns>Поле; null — вызов вне кадра логики, у пешки нет набора в этом действии или нет такого ключа
        /// (ошибка в лог)</returns>
        public static ImpactField GetCounter(this BasePawn pawn, string key)
        {
            if (BaseState.Frame is not { } frame || frame.Metadata.Action is not { } action)
            {
                BattleBaseTools.Error("Счётчики действия читает и пишет только логика своего кадра.");
                return null;
            }

            if (pawn == null || !action.Counters.TryGetValue(pawn, out var counters))
            {
                BattleBaseTools.Error($"У пешки {pawn} нет набора счётчиков в действии кадра.");
                return null;
            }

            if (!counters.TryGet(key, out var field))
            {
                BattleBaseTools.Error($"У пешки {pawn} нет счётчика «{key}».");
                return null;
            }

            return field;
        }
    }
}
