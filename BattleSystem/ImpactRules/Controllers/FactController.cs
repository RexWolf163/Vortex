using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Запись фактов в приёмник метаданных; нет приёмника — предупреждение в лог Vortex. Логики пишут только в своём
    /// кадре; «цель недоступна» пишет сама капсула основы.
    /// </summary>
    public static class FactController
    {
        /// <summary>Записать факт — только логикой своего кадра: подписчики приёмника продолжают цепочку этого кадра</summary>
        /// <param name="metadata">Метаданные кадра логики</param>
        /// <param name="fact">Факт</param>
        /// <returns>
        /// Записан, некуда (предупреждение) или кадр пробы (факт наружу не уходит); нет — метаданные не текущего кадра
        /// (ошибка в лог)
        /// </returns>
        public static bool RecordFact(this CallMetadata metadata, object fact)
        {
            if (!BaseState.IsCurrentFrame(metadata))
            {
                BattleBaseTools.Error("Факт пишет только логика своего кадра.");
                return false;
            }

            Write(metadata, fact);
            return true;
        }

        /// <summary>
        /// Записать «цель недоступна». Причина согласуется с исполнителем: «не указан» — исполнителя нет; «снят» и «цель
        /// недоступна» — исполнитель есть; «источник недоступен» проверяется раньше исполнителя — он может быть и не быть.
        /// Нарушение — ошибка в лог, запись не делается.
        /// </summary>
        /// <param name="metadata">Метаданные кадра</param>
        /// <param name="target">Цель</param>
        /// <param name="reason">Причина</param>
        internal static void RecordTargetUnavailable(this CallMetadata metadata, BasePawn target,
            UnavailableReason reason)
        {
            var consistent = reason switch
            {
                UnavailableReason.ExecutorMissing => metadata.Executor == null,
                UnavailableReason.ExecutorRemoved => metadata.Executor != null,
                UnavailableReason.SourceUnavailable => true,
                UnavailableReason.TargetUnavailable => metadata.Executor != null,
                _ => false
            };
            if (!consistent || target == null)
            {
                BattleBaseTools.Error($"Запись «цель недоступна» не согласована: причина {reason}, " +
                                      $"исполнитель {(metadata.Executor == null ? "нет" : "есть")}, цель {target}.");
                return;
            }

            Write(metadata, new TargetUnavailableFact(target, reason, metadata.Executor, metadata.CallKind));
        }

        /// <summary>
        /// Отдать факт приёмнику метаданных; нет приёмника — предупреждение. Факт пробы наружу не уходит: событие не
        /// произошло
        /// </summary>
        private static void Write(CallMetadata metadata, object fact)
        {
            if (metadata.Action.Kind == CalculationKind.Preview)
                return;

            if (metadata.FactSink != null)
                metadata.FactSink.Record(fact);
            else
                BattleBaseTools.Warning($"Нет приёмника фактов: {fact}");
        }
    }
}
