using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Публикация реактивных значений параметров (<see cref="Parameter.Current"/>): после каждого корня — у пешек, чьи поля
    /// он менял; при опускании признака превью — у пешек, которым публиковали итоги превью. Исключение подписчика не
    /// перехватывается
    /// </summary>
    internal static class ParameterValueController
    {
        /// <summary>
        /// Опубликовать значения пешек корня. Корень прошёл при поднятом признаке — пешки запоминаются до его опускания:
        /// тогда им публикуются настоящие значения. Оповещение об опускании может не дойти — его оборвёт исключение более
        /// раннего подписчика; тогда настоящие значения публикует ближайший завершённый корень
        /// </summary>
        /// <param name="log">Журнал завершённого корня</param>
        internal static void PublishRoot(ImpactRootLog log)
        {
            if (!ImpactWaveBus.IsPreview && BaseState.PreviewValuePawns.Count > 0)
                PublishReal(false);

            foreach (var frame in log.Frames)
            {
                if (frame.Changes.Count == 0)
                    continue;

                PublishFromRoot(frame.Source as BasePawn);
                foreach (var target in frame.Targets)
                    PublishFromRoot(target as BasePawn);
            }
        }

        private static void PublishFromRoot(BasePawn pawn)
        {
            if (pawn == null)
                return;

            if (ImpactWaveBus.IsPreview)
                Remember(pawn);
            Publish(pawn);
        }

        /// <summary>Запомнить пешку до опускания признака; первая — подписка на признак</summary>
        private static void Remember(BasePawn pawn)
        {
            var pawns = BaseState.PreviewValuePawns;
            if (pawns.Count == 0)
            {
                ImpactWaveBus.IsPreview.OnUpdate -= PublishReal;
                ImpactWaveBus.IsPreview.OnUpdate += PublishReal;
            }

            pawns.Add(pawn);
        }

        /// <summary>Признак опущен: запомненным пешкам — настоящие значения</summary>
        private static void PublishReal(bool isPreview)
        {
            ImpactWaveBus.IsPreview.OnUpdate -= PublishReal;
            var pawns = new List<BasePawn>(BaseState.PreviewValuePawns);
            BaseState.PreviewValuePawns.Clear();
            foreach (var pawn in pawns)
                Publish(pawn);
        }

        private static void Publish(BasePawn pawn)
        {
            foreach (var parameter in pawn.Parameters)
                parameter.Current.Publish(parameter.GetPreview());
        }
    }
}
