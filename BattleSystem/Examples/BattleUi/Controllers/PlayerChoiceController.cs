using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.AI.Bus;
using Vortex.BattleSystem.Examples.AI.Settings;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.ImpactWaveSystem.Bus;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.Controllers
{
    /// <summary>
    /// Действия игрока в бою: выбор способности и целей, её запуск и передача хода. Единственный, кто действует за пешек
    /// игрока; меню и пешки передают ему нажатия.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Действия принимаются, только пока открыт ввод (<see cref="IsInputOpen"/>). Закрыт — нажатие не делает
    /// ничего.</item>
    /// <item>Способность без выбора цели запускается сразу по нажатию. Остальные ждут по одной цели на каждой стороне, где её
    /// выбирают; указана последняя — запуск.</item>
    /// <item>Запуск и передача хода выполняются в конце кадра, когда расчёт свободен, а признак превью опущен. С этого
    /// момента и до их конца действие отправлено (<see cref="IsSent"/>): выбор сброшен, ввод закрыт.</item>
    /// <item>Бой отклонил действие — ввод открывается снова. Об отказе в запуске пишет в лог сам запуск, о непереданном
    /// ходе — контроллер. Действие прервано исключением — бой уходит в «Отказ».</item>
    /// <item>Выбор сбрасывают отмена, отправка действия, устаревание предрасчётов, конец хода и выход из боя.</item>
    /// </list>
    /// </remarks>
    public static class PlayerChoiceController
    {
        private static readonly object Key = new();

        /// <summary>Способность, для которой указывают цели; цели не указывают — <c>null</c></summary>
        private static PlayerChoice _choice;

        /// <summary>Предрасчёты ходящей пешки посчитаны и не устарели</summary>
        private static bool _hasForecasts;

        /// <summary>Ввод открыт: ход управляемой игроком пешки, её предрасчёты готовы, бой ничего не ждёт</summary>
        public static BoolData IsInputOpen { get; private set; } = new(false, Key);

        /// <summary>Действие отправлено и ещё не закончено: способность запущена или передаётся ход</summary>
        public static bool IsSent { get; private set; }

        /// <summary>Сменился выбор или признак отправленного действия</summary>
        public static event Action OnChanged;

        /// <summary>Способность, для которой указывают цели; цели не указывают — <c>null</c></summary>
        public static TraitInstance Ability => _choice?.Forecast.Ability;

        /// <summary>
        /// Нажатие на способность: цели выбирать не нужно — запуск, иначе начинается указание целей. Способность уже
        /// выбрана — заменяется новой, выбранные цели сбрасываются. Применить её сейчас нельзя — ничего
        /// </summary>
        /// <param name="ability">Способность ходящей пешки</param>
        public static void Select(TraitInstance ability)
        {
            if (!IsInputOpen || !IsAvailable(ability))
                return;
            if (IsTargetless(ability))
            {
                Launch(ability, new List<ExamplePawn>());
                return;
            }

            _choice = new PlayerChoice(AbilityLogicsBus.GetForecast(ability));
            BattleShowBus.SetPrepared(ability.PresetId);
            Notify();
        }

        /// <summary>
        /// Нажатие на пешку при указании целей: выбрана — снять, другая с той же стороны — заменить. Не подходит — ничего
        /// </summary>
        /// <param name="pawn">Пешка</param>
        public static void ToggleTarget(ExamplePawn pawn)
        {
            if (!IsInputOpen || !IsAllowed(pawn))
                return;
            if (IsSelected(pawn))
                _choice.Selected.Remove(GetSelection(pawn));
            else
                _choice.Selected[GetSelection(pawn)] = pawn;

            var targets = CollectTargets(_choice.Selected);
            if (targets != null)
                Launch(Ability, targets);
            else
                Notify();
        }

        /// <summary>Отменить указание целей; действие уже отправлено или цели не указывают — ничего</summary>
        public static void Cancel()
        {
            if (_choice == null)
                return;
            DropChoice();
            Notify();
        }

        /// <summary>Передать ход</summary>
        /// <returns><c>true</c> — ход передаётся; <c>false</c> — ввод закрыт</returns>
        public static bool EndTurn()
        {
            if (!IsInputOpen)
                return false;
            DropChoice();
            Send(EndTurnAsync(BattleBus.CurrentTurn.Key), "передача хода");
            return true;
        }

        /// <summary>Способность можно применить сейчас; предрасчёта ещё нет или он устарел — нельзя</summary>
        /// <param name="ability">Способность</param>
        public static bool IsAvailable(TraitInstance ability) =>
            AbilityLogicsBus.GetForecast(ability) is { IsActual: true, Answer: { IsAllowed: true } };

        /// <summary>Способность можно применить, и целей для неё не выбирают</summary>
        /// <param name="ability">Способность</param>
        public static bool IsTargetless(TraitInstance ability) =>
            IsAvailable(ability) && AbilityLogicsBus.GetForecast(ability).SelectableTargets.Count == 0;

        /// <summary>Пешку можно выбрать целью; уже выбранные — тоже</summary>
        /// <param name="pawn">Пешка</param>
        public static bool IsAllowed(ExamplePawn pawn) =>
            _choice != null && _choice.Forecast.SelectableTargets.Any(selection => selection.Pawns.Contains(pawn));

        /// <summary>Пешка выбрана целью</summary>
        /// <param name="pawn">Пешка</param>
        public static bool IsSelected(ExamplePawn pawn) =>
            _choice != null && _choice.Selected.Values.Contains(pawn);

        /// <summary>Нужна ещё одна цель, и есть кого выбрать на этой стороне</summary>
        /// <param name="side">Номер стороны боя</param>
        public static bool IsAwaitingTarget(int side) =>
            _choice != null && _choice.Forecast.SelectableTargets.Any(selection =>
                !_choice.Selected.ContainsKey(selection) &&
                selection.Pawns.Any(pawn => BattleBus.Data.Index.GetByPawn(pawn).Side == side));

        /// <summary>
        /// Цели, с которыми способность запустится, если сейчас выбрать пешку; пешка не подходит или целей всё ещё не
        /// хватит — <c>null</c>
        /// </summary>
        /// <param name="pawn">Пешка</param>
        public static IReadOnlyList<ExamplePawn> FindTargetsWith(ExamplePawn pawn)
        {
            if (!IsAllowed(pawn) || IsSelected(pawn))
                return null;
            return CollectTargets(
                new Dictionary<TargetSelection, ExamplePawn>(_choice.Selected) { [GetSelection(pawn)] = pawn });
        }

        /// <summary>Выбор, в который входит подходящая пешка: сторона у неё одна, значит и выбор один</summary>
        private static TargetSelection GetSelection(ExamplePawn pawn) =>
            _choice.Forecast.SelectableTargets.First(selection => selection.Pawns.Contains(pawn));

        /// <summary>Выбранные цели в порядке предрасчёта; хоть одной не хватает — <c>null</c></summary>
        private static List<ExamplePawn> CollectTargets(IReadOnlyDictionary<TargetSelection, ExamplePawn> selected)
        {
            var targets = new List<ExamplePawn>();
            foreach (var selection in _choice.Forecast.SelectableTargets)
            {
                if (!selected.TryGetValue(selection, out var pawn))
                    return null;
                targets.Add(pawn);
            }

            return targets;
        }

        /// <summary>Отправить способность: поза подготовки держится до начала удара</summary>
        private static void Launch(TraitInstance ability, IReadOnlyList<ExamplePawn> targets)
        {
            _choice = null;
            Send(LaunchAsync(ability, targets, BattleBus.CurrentTurn.Key), $"запуск способности {ability}");
        }

        /// <summary>
        /// Отправить действие; оно сорвалось исключением — бой уходит в «Отказ»: ввод сам уже не откроется
        /// </summary>
        /// <param name="action">Действие</param>
        /// <param name="name">Название для причины отказа</param>
        private static void Send(UniTask action, string name)
        {
            IsSent = true;
            Notify();
            action.Forget(exception => BattleUiTools.Fault(name, exception));
        }

        private static async UniTask LaunchAsync(TraitInstance ability, IReadOnlyList<ExamplePawn> targets, TurnKey turn)
        {
            if (!await WaitFree(turn))
                return;
            var launch = ability.LaunchAbility(targets, targets);
            while (!launch.IsFinished && IsGoing(turn))
                await UniTask.NextFrame();
            if (IsGoing(turn))
                CompleteSent();
        }

        private static async UniTask EndTurnAsync(TurnKey turn)
        {
            if (!await WaitFree(turn) || BattleBus.EndTurn(turn))
                return;
            Debug.LogError($"[{nameof(PlayerChoiceController)}] Ход не передан: бой отклонил заявку.");
            CompleteSent();
        }

        /// <summary>
        /// Дождаться конца кадра, когда расчёт свободен, а признак превью опущен: иначе способность не применится, а
        /// посчитается пробой
        /// </summary>
        /// <returns><c>false</c> — ход за это время кончился</returns>
        private static async UniTask<bool> WaitFree(TurnKey turn)
        {
            do
                await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
            while (IsGoing(turn) && (ImpactWaveBus.IsBusy || ImpactWaveBus.IsPreview));
            return IsGoing(turn);
        }

        private static void CompleteSent()
        {
            IsSent = false;
            // Удар виден — позу подготовки снимет его начало
            if (BattleShowBus.PlayingShow == null)
                BattleShowBus.SetPrepared(null);
            Notify();
        }

        private static bool IsGoing(TurnKey turn) =>
            ReferenceEquals(BattleBus.CurrentTurn.Key, turn) && BattleBus.Data.State == BattleState.Battle;

        /// <summary>Забыть способность и цели и вернуть пешку из подготовки</summary>
        private static void DropChoice()
        {
            if (_choice == null)
                return;
            _choice = null;
            BattleShowBus.SetPrepared(null);
        }

        private static void Notify()
        {
            RefreshInput();
            OnChanged?.Invoke();
        }

        private static void RefreshInput() =>
            IsInputOpen.Set(_hasForecasts && !IsSent && !AiBus.WaitLock.IsLocked && IsPlayerChoosing(), Key);

        private static bool IsPlayerChoosing()
        {
            var turn = BattleBus.CurrentTurn;
            return BattleBus.Data.State == BattleState.Battle && turn.Kind == TurnKind.Control && !turn.IsEnding &&
                   turn.Side == BattleSides.Player &&
                   !BattleBus.GetExtension<BattleAiSettings>().IsControlled(BattleSides.Player);
        }

        private static void OnForecastsUpdated(ExamplePawn pawn)
        {
            if (pawn != BattleBus.CurrentTurn.Pawn)
                return;
            _hasForecasts = true;
            RefreshInput();
        }

        private static void OnForecastsOutdated(ExamplePawn pawn)
        {
            _hasForecasts = false;
            DropChoice();
            Notify();
        }

        /// <summary>Ход начался или кончился, бой сменил этап: прежние действия больше ни к чему не относятся</summary>
        private static void Reset()
        {
            _hasForecasts = false;
            IsSent = false;
            DropChoice();
            Notify();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            OnChanged = null;
            IsInputOpen = new BoolData(false, Key);
            _choice = null;
            _hasForecasts = false;
            IsSent = false;
        }

        /// <summary>Подписки на бой — после сброса шин, до загрузки сцены</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AttachOnStart()
        {
            BattleBus.OnTurnStarted += Reset;
            BattleBus.OnTurnEnded += Reset;
            BattleBus.OnStateChanged += (_, _) => Reset();
            AbilityLogicsBus.OnForecastsUpdated += OnForecastsUpdated;
            AbilityLogicsBus.OnForecastsOutdated += OnForecastsOutdated;
            AiBus.WaitLock.IsLocked.OnUpdate += _ => RefreshInput();
        }
    }
}
