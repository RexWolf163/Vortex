using System;
using System.Collections.Generic;
using System.Threading;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.BattleUi.View;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.Examples.Battlefields.Controllers;
using Vortex.BattleSystem.Examples.Battlefields.Model;
using Vortex.BattleSystem.Examples.CharacterBattle;
using Vortex.BattleSystem.Examples.EnemySquads.Controllers;
using Vortex.BattleSystem.Examples.Squad.Controllers;
using Vortex.BattleSystem.ImpactRules.Settings;
using BattleState = Vortex.BattleSystem.Examples.Battle.Model.Enums.BattleState;

namespace Vortex.BattleSystem.Examples.BattleUi.Controllers
{
    /// <summary>
    /// Запуск боя для сценария: собирает стороны по заказу, проверяет всё нужное до старта, ждёт закрытия боя и отдаёт
    /// исход.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Одновременно идёт один бой: второй старт отклоняет сам бой, запущенный раньше это не задевает.</item>
    /// <item>Свои — первые герои отряда по порядку, сколько помещается на стороне.</item>
    /// <item>Отказавший бой закрывается только вместе с игрой: <see cref="Exit"/> и <see cref="Restart"/> в нём не
    /// работают, запуск продолжает ждать.</item>
    /// </list>
    /// </remarks>
    public static class BattleLaunchController
    {
        /// <summary>Заказ идущего боя; боя нет — <c>null</c></summary>
        private static BattleOrder _order;

        /// <summary>
        /// Провести бой: старт на следующем кадре, ожидание закрытия, исход. «Начать заново» ожидание не прерывает
        /// </summary>
        /// <param name="enemySquad">Ключ отряда противника</param>
        /// <param name="battlefield">Ключ поля боя</param>
        /// <param name="token">
        /// Отмена ожидания. Сам бой она не закрывает: доиграть и закрыть его можно, исход никому не достанется
        /// </param>
        /// <returns><see cref="BattleOutcome.None"/> — бой не начался, причина в логе</returns>
        /// <exception cref="OperationCanceledException">Ожидание отменено, или бой погас вместе с игрой</exception>
        public static async UniTask<BattleOutcome> Run(string enemySquad, string battlefield, CancellationToken token)
        {
            await BattlePawnIndex.WaitReady(token);
            // Сценарий может запустить бой прямо из события загрузки игры, а снимок боя из сохранения применяется следом,
            // в том же кадре, и погасил бы начатый бой. Кадром позже снимок уже принят, и новый бой его заменяет
            await UniTask.NextFrame(token);
            var order = new BattleOrder(enemySquad, battlefield);
            if (!TryStart(order))
                return BattleOutcome.None;

            _order = order;
            BattleBus.OnStateChanged += OnStateChanged;
            var isGone = await order.Closed.Task.AttachExternalCancellation(token).SuppressCancellationThrow();
            // Бой закрылся внутри своей рассылки, а сценарий может сразу начать следующий: оттуда бой его не примет.
            // Погас вместе с игрой — сценарий остановят чуть позже в этом же кадре, до остановки он пошёл бы дальше
            await UniTask.Yield();
            if (isGone || token.IsCancellationRequested)
                throw new OperationCanceledException();
            return order.Outcome;
        }

        /// <summary>
        /// Закрыть законченный бой: итог переносится героям, запуск отдаёт исход. Бой не закончен — отказ с ошибкой в лог
        /// </summary>
        public static void Exit()
        {
            if (_order == null)
                throw new InvalidOperationException("Закрывать нечего: бой не запускали через заказ.");
            _order.Outcome = BattleBus.Data.Winner == BattleSides.Player ? BattleOutcome.Win : BattleOutcome.Fail;
            if (!BattleBus.Save())
                _order.Outcome = BattleOutcome.None;
        }

        /// <summary>
        /// Начать тот же бой заново: законченный отбрасывается без переноса, стороны собираются по заказу. Новый бой не
        /// начался — запуск отдаёт <see cref="BattleOutcome.None"/>. Бой не закончен — отказ с ошибкой в лог
        /// </summary>
        public static void Restart()
        {
            var order = _order ??
                        throw new InvalidOperationException("Начинать заново нечего: бой не запускали через заказ.");
            // Бой гаснет и тут же загорается снова: для запуска это не закрытие
            BattleBus.OnStateChanged -= OnStateChanged;
            var isStarted = !BattleBus.Rollback() || TryStart(order);
            if (isStarted)
            {
                BattleBus.OnStateChanged += OnStateChanged;
                return;
            }

            _order = null;
            order.Closed.TrySetResult();
        }

        /// <summary>
        /// Бой погас — заказ закрыт. Исход не выбран — бой погас вместе с игрой, отдавать сценарию нечего
        /// </summary>
        private static void OnStateChanged(BattleState previous, BattleState next)
        {
            if (next != BattleState.Off)
                return;
            var order = _order;
            _order = null;
            BattleBus.OnStateChanged -= OnStateChanged;
            if (order.Outcome == BattleOutcome.None)
                order.Closed.TrySetCanceled();
            else
                order.Closed.TrySetResult();
        }

        /// <summary>Собрать стороны и поле по заказу и начать бой; чего-то нет — ошибка в лог и <c>false</c></summary>
        private static bool TryStart(BattleOrder order)
        {
            var players = CreatePlayerSide();
            if (players.Count == 0)
                return Refuse(order, "в отряде игрока нет героев");
            var enemies = EnemySquadController.CreateSide(order.EnemySquad);
            if (enemies == null)
                return Refuse(order, "отряд противника не собран");
            if (BattlefieldController.GetPrefab(order.Battlefield) == null)
                return Refuse(order, "поля боя нет");
            if (!HavePrefabs(order, players) || !HavePrefabs(order, enemies))
                return false;

            var extensions = new IBattleExtension[] { new BattlefieldData(order.Battlefield) };
            return BattleBus.StartFromSetup(new BattleSetup(players, enemies, extensions)) ||
                   Refuse(order, "бой отклонил старт");
        }

        private static IReadOnlyList<IBattleParticipant> CreatePlayerSide()
        {
            var settings = SettingsAssetFinder.Find<BattleSystemBattleSettings>(out var problem);
            if (settings == null)
                throw new InvalidOperationException(problem);
            var side = new List<IBattleParticipant>();
            foreach (var hero in SquadController.Heroes)
            {
                if (side.Count == settings.MaxPawnsPerSide)
                    break;
                side.Add(CharacterParticipant.CreateHero(hero.Character));
            }

            return side;
        }

        private static bool HavePrefabs(BattleOrder order, IReadOnlyList<IBattleParticipant> side)
        {
            foreach (var participant in side)
            {
                var definition = CharacterParticipant.GetDefinition(participant.CreateBirthData());
                if (!BattlePawnIndex.HasPrefab(definition.GuidPreset))
                    return Refuse(order, $"у персонажа «{definition.Name}» нет префаба пешки");
            }

            return true;
        }

        private static bool Refuse(BattleOrder order, string reason)
        {
            Debug.LogError($"[{nameof(BattleLaunchController)}] Бой «{order.EnemySquad}» на поле " +
                           $"«{order.Battlefield}» не начат: {reason}.");
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => _order = null;
    }
}
