using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Targeting
{
    /// <summary>
    /// Указатель на пешке из хранилища (<see cref="source"/>): нажатие выбирает её целью или снимает с выбора
    /// (<see cref="PlayerChoiceController.ToggleTarget"/>), наведение запускает пробу
    /// (<see cref="PlayerTrialController"/>). Подходит ли пешка, решают контроллеры
    /// </summary>
    public class ToggleTargetHandler : MonoBehaviour
    {
        /// <summary>
        /// Хранилище с пешкой
        /// </summary>
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour source;

        private ExamplePawn Pawn => ((IDataStorage)source).GetData<PawnShowData>().Pawn;

        /// <summary>Выключение объекта ухода указателя не присылает</summary>
        private void OnDisable() => LeaveTarget();

        /// <summary>
        /// Выбрать пешку целью или снять с выбора
        /// </summary>
        public void ToggleTarget() => PlayerChoiceController.ToggleTarget(Pawn);

        /// <summary>Указатель вошёл на пешку</summary>
        public void HoverTarget() => PlayerTrialController.Hover(Pawn);

        /// <summary>Указатель ушёл с пешки</summary>
        public void LeaveTarget() => PlayerTrialController.Leave(Pawn);
    }
}
