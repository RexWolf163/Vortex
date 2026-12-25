using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Bus;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.Controllers
{
    /// <summary>
    /// Проба способности по наведению указателя: кто погибнет и у кого изменятся здоровье и мана, если применить её
    /// сейчас. Бой не меняет.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Пробуется то, что запустило бы нажатие: наведена допустимая цель, и с ней целей хватает, либо наведена
    /// способность, которой цели не выбирают.</item>
    /// <item>Проба одна. Наведение на другое идущую отменяет, новая начинается со следующего кадра.</item>
    /// <item>Итог держится и после ухода указателя. Снимают его наведение на другую цель или способность, смена выбора и
    /// закрытие ввода: запуск, конец хода, устаревание предрасчётов.</item>
    /// <item>Уклонение и возможный крит в итог не входят. Способность, которая бьёт случайных врагов, пробуется так,
    /// будто задеты все, кого она может выбрать.</item>
    /// <item>Проба прервана исключением — бой уходит в «Отказ»: так же сорвался бы и запуск.</item>
    /// </list>
    /// </remarks>
    public static class PlayerTrialController
    {
        /// <summary>На что наведён указатель: пешка или способность; ни на что — оба <c>null</c></summary>
        private static ExamplePawn _hoveredPawn;

        private static TraitInstance _hoveredAbility;

        /// <summary>Последняя проба: идёт или посчитана; пробовать нечего — <c>null</c></summary>
        private static PlayerTrial _trial;

        /// <summary>Проба начата и ещё не посчитана</summary>
        public static bool IsRunning => _trial is { Outcomes: null };

        /// <summary>Проба началась, посчитана или снята</summary>
        public static event Action OnChanged;

        /// <summary>Пешка погибнет</summary>
        /// <param name="pawn">Пешка</param>
        public static bool IsKilled(ExamplePawn pawn) => Find(pawn) is { IsKilled: true };

        /// <summary>У пешки изменится здоровье или мана</summary>
        /// <param name="pawn">Пешка</param>
        public static bool IsAffected(ExamplePawn pawn) => Find(pawn) != null;

        /// <summary>Указатель на пешке. Как цель она не подходит — прежний итог остаётся</summary>
        /// <param name="pawn">Пешка</param>
        public static void Hover(ExamplePawn pawn)
        {
            _hoveredPawn = pawn;
            _hoveredAbility = null;
            var next = FindNext();
            if (next != null)
                Replace(next);
        }

        /// <summary>Указатель на способности: прежний итог относится к другой — снимается</summary>
        /// <param name="ability">Способность ходящей пешки</param>
        public static void Hover(TraitInstance ability)
        {
            _hoveredPawn = null;
            _hoveredAbility = ability;
            Replace(FindNext());
        }

        /// <summary>Указатель ушёл с пешки; итог остаётся. Он уже на чём-то другом — ничего</summary>
        /// <param name="pawn">Пешка</param>
        public static void Leave(ExamplePawn pawn)
        {
            if (_hoveredPawn == pawn)
                _hoveredPawn = null;
        }

        /// <summary>Указатель ушёл со способности; итог остаётся. Он уже на чём-то другом — ничего</summary>
        /// <param name="ability">Способность</param>
        public static void Leave(TraitInstance ability)
        {
            if (_hoveredAbility == ability)
                _hoveredAbility = null;
        }

        private static PawnOutcome Find(ExamplePawn pawn) =>
            _trial?.Outcomes?.FirstOrDefault(outcome => outcome.Pawn == pawn);

        /// <summary>Что пробовать при нынешнем наведении и выборе; нечего — <c>null</c></summary>
        private static PlayerTrial FindNext()
        {
            if (!PlayerChoiceController.IsInputOpen)
                return null;
            if (_hoveredAbility != null && PlayerChoiceController.IsTargetless(_hoveredAbility))
                return new PlayerTrial(_hoveredAbility, new List<ExamplePawn>());
            var targets = _hoveredPawn != null ? PlayerChoiceController.FindTargetsWith(_hoveredPawn) : null;
            return targets != null ? new PlayerTrial(PlayerChoiceController.Ability, targets) : null;
        }

        /// <summary>Снять прежнюю пробу и начать новую; та же самая — остаётся, <c>null</c> — только снять</summary>
        private static void Replace(PlayerTrial next)
        {
            var previous = _trial;
            if (IsSame(previous, next))
                return;
            _trial = next;
            if (previous != null)
                LowerPreview(previous);
            if (next != null)
                Run(next).Forget(exception => BattleUiTools.Fault($"проба {next.Ability}", exception));
            OnChanged?.Invoke();
        }

        private static bool IsSame(PlayerTrial previous, PlayerTrial next) =>
            previous == next || (previous != null && next != null && previous.Ability == next.Ability &&
                                 previous.Targets.SequenceEqual(next.Targets));

        private static async UniTask Run(PlayerTrial trial)
        {
            do
                await UniTask.NextFrame();
            while (trial == _trial && (ImpactWaveBus.IsBusy || ImpactWaveBus.IsPreview));
            if (trial != _trial)
                return;

            BattleBus.SetPreview(true);
            trial.IsRaised = true;
            try
            {
                AbilityLogicsBus.RunTrial(trial.Ability, trial.Targets, result => Complete(trial, result));
            }
            catch
            {
                Replace(null);
                throw;
            }
        }

        /// <summary>
        /// Проба посчитана; <c>null</c> — отменена опусканием признака превью: снята здесь или его опустил кто-то другой
        /// </summary>
        private static void Complete(PlayerTrial trial, AbilityTrial result)
        {
            if (result == null)
            {
                trial.IsRaised = false;
                if (trial == _trial)
                    Replace(null);
                return;
            }

            trial.Outcomes = result.Pawns;
            LowerPreview(trial);
            OnChanged?.Invoke();
        }

        /// <summary>
        /// Опустить признак превью, если его подняла эта проба. Бой уже гаснет или отказал — признак опускает он сам
        /// </summary>
        private static void LowerPreview(PlayerTrial trial)
        {
            if (!trial.IsRaised)
                return;
            trial.IsRaised = false;
            if (BattleBus.Data.State == BattleState.Battle && !ImpactWaveBus.IsFaulted)
                BattleBus.SetPreview(false);
        }

        /// <summary>Выбор или ввод сменились: пробуется то, на чём сейчас указатель, прежний итог снимается</summary>
        private static void Refresh() => Replace(FindNext());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            OnChanged = null;
            _hoveredPawn = null;
            _hoveredAbility = null;
            _trial = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AttachOnStart()
        {
            PlayerChoiceController.OnChanged += Refresh;
            PlayerChoiceController.IsInputOpen.OnUpdate += _ => Refresh();
        }
    }
}
