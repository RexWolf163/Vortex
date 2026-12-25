using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.AI.Bus;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.Traits.Bus;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Show
{
    /// <summary>
    /// Шина показа боя: переводит расчёт в рассказ для пешек — кто применил способность, по кому и чем кончилось, — и
    /// помнит, что из него уже на экране. Расчёт готов раньше удара: до удара экран показывает прежнее здоровье.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Показ одного применения (<see cref="AbilityShow"/>): создан — <see cref="OnShowCreated"/>, пешка
    /// применившего встаёт в атаку; поза дошла до экрана — <see cref="StartAttack"/>; удар анимации —
    /// <see cref="Hit"/>; анимация кончилась — <see cref="Finish"/>. Одновременно идёт один показ: новое применение
    /// закрывает прежний.</item>
    /// <item>Показана цель — <see cref="OnTargetShown"/> один раз, <see cref="OnHit"/> на каждое попадание по ней и
    /// <see cref="OnBuffChanged"/> на каждое изменение с её баффами. Закрытие показа показывает всё, что не успело
    /// показаться.</item>
    /// <item>Урон, лечение и баффы вне применений, в волнах хода, приходят только событиями <see cref="OnHit"/> и
    /// <see cref="OnBuffChanged"/>, по одному на кадр расчёта. Волна начала хода — сразу за самим ходом.</item>
    /// <item>Здоровье на экране — <see cref="GetShownHealth"/>: настоящее минус то, что посчитано, но ещё не показано.
    /// Перечитывать его и позу покоя — по <see cref="OnShownChanged"/>.</item>
    /// <item>Расчёт ходов показа не ждёт. Ходы и волны хода, посчитанные посреди показа, экран видит после его конца, по
    /// порядку: <see cref="OnTurnShown"/>, <see cref="ShownMover"/>.</item>
    /// <item>Шина держит замок ожидания ИИ (<see cref="AiBus.WaitLock"/>), пока не собраны обе стороны поля и пока идёт
    /// показ. Ввод игрока закрывает тот же замок.</item>
    /// <item>Шина только читает бой: способностей не запускает, ход не завершает.</item>
    /// <item>Исключение подписчика — ошибка в лог, остальные подписчики событие получают: упавший компонент префаба не
    /// останавливает ни показ, ни расчёт. Упал подписчик признака <see cref="IsShowing"/> или замка — бой уходит в
    /// «Отказ». Подписки на события снимаются при старте игры.</item>
    /// </list>
    /// </remarks>
    public static class BattleShowBus
    {
        /// <summary>Событие боя вне применений, которое экран ещё не видел: начало хода или волна хода</summary>
        private sealed class WaitingStep
        {
            /// <summary>Чей ход начался; шаг — волна — <c>null</c></summary>
            internal ExamplePawn Mover;

            internal TurnKind Kind;

            internal List<(ExamplePawn Pawn, PawnHit Hit)> Hits = new();

            internal List<(ExamplePawn Pawn, PawnBuffChange Change)> BuffChanges = new();
        }

        private static readonly object Key = new();

        /// <summary>Держатель замка ожидания на время показа</summary>
        private static readonly object ShowHolder = new();

        /// <summary>Держатель замка ожидания, пока поле не собрано</summary>
        private static readonly object FieldHolder = new();

        private static readonly List<IPawnPlaces> Sides = new();

        /// <summary>Стороны поля, которые собрали своих пешек в этом бою</summary>
        private static readonly HashSet<IPawnPlaces> BuiltSides = new();

        /// <summary>Ходы и волны хода, которые ждут конца показа, по порядку; показа нет — очередь пуста</summary>
        private static readonly Queue<WaitingStep> WaitingSteps = new();

        /// <summary>Волна начала хода: посчитана раньше, чем ход объявлен, а показывается после него</summary>
        private static WaitingStep _turnStartWave;

        /// <summary>Ходы боя, которые дошли до экрана: чей каждый</summary>
        private static readonly List<ExamplePawn> TurnsOnScreen = new();

        /// <summary>
        /// Здоровье пешек на экране, ×100. Меняется показанным ударом и волной хода; затих расчёт — сверяется с настоящим
        /// (<see cref="SyncShownHealth"/>)
        /// </summary>
        private static readonly Dictionary<ExamplePawn, long> ShownHealth = new();

        /// <summary>Последний показ, идёт он или закрыт; показов в этом бою не было — <c>null</c></summary>
        private static AbilityShow _show;

        /// <summary>
        /// Показ идёт: применение посчитано, но показано не целиком. Пока признак поднят, ход дальше не вести
        /// </summary>
        public static BoolData IsShowing { get; private set; } = new(false, Key);

        /// <summary>Показ, который идёт сейчас; не идёт — <c>null</c></summary>
        public static AbilityShow PlayingShow => _show is { IsClosed: false } ? _show : null;

        /// <summary>
        /// Чей ход на экране: последний показанный. Держится и между ходами; ни один ход ещё не показан — <c>null</c>
        /// </summary>
        public static ExamplePawn ShownMover => TurnsOnScreen.Count > 0 ? TurnsOnScreen[^1] : null;

        /// <summary>Показанные ходы этого боя по порядку: чей каждый. Последний — <see cref="ShownMover"/></summary>
        public static IReadOnlyList<ExamplePawn> ShownTurns { get; } = TurnsOnScreen.AsReadOnly();

        /// <summary>
        /// Ход дошёл до экрана: пешка и вид хода. Приходит сразу с началом хода, а если идёт показ — после его конца
        /// </summary>
        public static event Action<ExamplePawn, TurnKind> OnTurnShown;

        /// <summary>
        /// Способность, которую готовит пешка, делающая ход, — guid записи; подготовки нет — <c>null</c>
        /// </summary>
        public static string PreparedAbility { get; private set; }

        /// <summary>Применение посчитано, показ создан. Изнутри расчёта: операции боя из обработчика отклоняются</summary>
        public static event Action<AbilityShow> OnShowCreated;

        /// <summary>Пешка применившего встала в атаку — пора запускать анимацию способности</summary>
        public static event Action<AbilityShow> OnAttackStarted;

        /// <summary>Цель применения показана: один раз на цель</summary>
        public static event Action<AbilityShow, AbilityShowTarget> OnTargetShown;

        /// <summary>Попадание по пешке: одно на кадр расчёта, в порядке кадров</summary>
        public static event Action<ExamplePawn, PawnHit> OnHit;

        /// <summary>Бафф пешки лёг, не лёг, снят или кончился — после попаданий того же показа или волны</summary>
        public static event Action<ExamplePawn, PawnBuffChange> OnBuffChanged;

        /// <summary>
        /// Могло измениться то, что видно на экране: показана цель, расчёт затих или сменился ход. Перечитать здоровье и
        /// позу покоя
        /// </summary>
        public static event Action OnShownChanged;

        /// <summary>Сменилась готовящаяся способность — <see cref="PreparedAbility"/></summary>
        public static event Action OnPreparedChanged;

        /// <summary>Сторона поля сообщает места своих пешек; снять — <see cref="Unregister"/></summary>
        /// <param name="side">Сторона поля</param>
        public static void Register(IPawnPlaces side) => Sides.Add(side);

        /// <summary>Сторона поля больше не отдаёт места</summary>
        /// <param name="side">Сторона поля</param>
        public static void Unregister(IPawnPlaces side) => Sides.Remove(side);

        /// <summary>
        /// Сторона поля собрала своих пешек. Собраны обе — действия в бою разрешены; до этого бой ждёт поле
        /// </summary>
        /// <param name="side">Сторона поля</param>
        public static void ReportBuilt(IPawnPlaces side)
        {
            BuiltSides.Add(side);
            if (BuiltSides.Count == BattleSides.Count)
                AiBus.WaitLock.Unlock(FieldHolder);
        }

        /// <summary>Последнее применение пешки; последней применяла не она — <c>null</c></summary>
        /// <param name="caster">Применивший</param>
        public static AbilityShow GetShow(ExamplePawn caster) =>
            _show != null && _show.Caster == caster ? _show : null;

        /// <summary>
        /// Пешка стороны, чей ход был на экране последним; её сторона ещё не ходила — первая в составе. Нет боя —
        /// <c>null</c>
        /// </summary>
        /// <param name="side">Сторона</param>
        public static ExamplePawn GetLastMover(int side)
        {
            for (var i = TurnsOnScreen.Count - 1; i >= 0; i--)
                if (BattleBus.Data.Index.GetByPawn(TurnsOnScreen[i]).Side == side)
                    return TurnsOnScreen[i];
            var pawns = BattleBus.Data.Index.GetSide(side);
            return pawns.Count > 0 ? pawns[0].Pawn : null;
        }

        /// <summary>
        /// Здоровье пешки на экране, ×100: настоящее без посчитанного, но ещё не показанного изменения. Верно и посреди
        /// расчёта. До первого затишья боя — настоящее
        /// </summary>
        /// <param name="pawn">Пешка</param>
        public static long GetShownHealth(ExamplePawn pawn) =>
            ShownHealth.TryGetValue(pawn, out var health) ? health : GetHealth(pawn);

        /// <summary>
        /// Пешка применившего встала в атаку: анимация способности запускается, подготовка окончена
        /// </summary>
        /// <param name="show">Показ этого применения</param>
        public static void StartAttack(AbilityShow show)
        {
            show.IsStarted = true;
            Raise(OnAttackStarted, nameof(OnAttackStarted), handler => handler(show));
            // Удар уже запущен — снятая подготовка его не прервёт
            SetPrepared(null);
        }

        /// <summary>Удар анимации: цели показаны. Уже показанные повторно не показываются</summary>
        /// <param name="caster">Применивший</param>
        /// <param name="targetNumber">Номер цели по порядку, с 1; 0 и меньше — все. Номер вне списка — ничего</param>
        public static void Hit(ExamplePawn caster, int targetNumber)
        {
            var show = GetShow(caster);
            if (show is not { IsStarted: true })
            {
                Debug.LogWarning($"[{nameof(BattleShowBus)}] Удар пешки {caster}, но её применение сейчас не идёт.");
                return;
            }

            if (show.IsClosed || targetNumber > show.Targets.Count)
                return;
            if (targetNumber <= 0)
                Show(show, show.Targets);
            else
                Show(show, new[] { show.Targets[targetNumber - 1] });
        }

        /// <summary>
        /// Анимация применения окончена или её не будет: всё, что не показано, показывается сейчас, за ним — ходы и волны
        /// хода, которые ждали конца показа. Показ уже закрыт — ничего
        /// </summary>
        /// <param name="show">Показ этого применения</param>
        public static void Finish(AbilityShow show)
        {
            if (show.IsClosed)
                return;
            show.IsClosed = true;
            Show(show, show.Targets);
            // Ход — раньше, чем опустится признак показа: пешка, которой теперь ходить, не успеет уйти с поля
            ShowWaitingSteps();
            if (show == _show)
                LowerShowing();
        }

        /// <summary>Показ больше не идёт: ввод и ИИ свободны</summary>
        private static void LowerShowing()
        {
            // Атаки не было — позу подготовки снять некому
            SetPrepared(null);
            SetShowing(false);
        }

        /// <summary>
        /// Поднять или опустить признак показа вместе с замком. Их подписчик бросил исключение — бой уходит в «Отказ»;
        /// перевод не принят (идёт рассылка боя) — исключение уходит вызвавшему: из рассылки его примет сам бой
        /// </summary>
        private static void SetShowing(bool isShowing)
        {
            try
            {
                IsShowing.Set(isShowing, Key);
                if (isShowing)
                    AiBus.WaitLock.Lock(ShowHolder);
                else
                    AiBus.WaitLock.Unlock(ShowHolder);
            }
            catch (Exception exception)
            {
                if (!BattleBus.Fault($"Интерфейс боя: {(isShowing ? "начало" : "конец")} показа.", exception))
                    throw;
            }
        }

        /// <summary>Поставить или снять (<c>null</c>) подготовку способности у пешки, делающей ход</summary>
        /// <param name="abilityId">Guid записи способности</param>
        public static void SetPrepared(string abilityId)
        {
            if (PreparedAbility == abilityId)
                return;
            PreparedAbility = abilityId;
            Raise(OnPreparedChanged, nameof(OnPreparedChanged), handler => handler());
        }

        /// <summary>Откуда пешка начинает атаку; места нет — <c>null</c></summary>
        /// <param name="pawn">Пешка</param>
        public static Transform GetStartPoint(ExamplePawn pawn) => Find(pawn, (side, p) => side.GetStartPoint(p));

        /// <summary>Где пешка стоит — точка пола; места нет — <c>null</c></summary>
        /// <param name="pawn">Пешка</param>
        public static Transform GetFloorPoint(ExamplePawn pawn) => Find(pawn, (side, p) => side.GetFloorPoint(p));

        /// <summary>
        /// Точки, куда приходит атакующий, — по целям удара последнего применения пешки, в их порядке; ударов не было —
        /// по всем целям. Цель без места пропускается
        /// </summary>
        /// <param name="caster">Применивший</param>
        /// <param name="points">Сюда — точки</param>
        public static void GetTargetPoints(ExamplePawn caster, List<Transform> points) =>
            CollectTargets(caster, points, (side, pawn) => side.GetTargetPoint(pawn));

        /// <summary>Точки пола под целями последнего применения пешки — как <see cref="GetTargetPoints"/></summary>
        /// <param name="caster">Применивший</param>
        /// <param name="points">Сюда — точки</param>
        public static void GetTargetFloorPoints(ExamplePawn caster, List<Transform> points) =>
            CollectTargets(caster, points, (side, pawn) => side.GetFloorPoint(pawn));

        /// <summary>Точки эффектов на целях последнего применения пешки — как <see cref="GetTargetPoints"/></summary>
        /// <param name="caster">Применивший</param>
        /// <param name="points">Сюда — точки</param>
        public static void GetTargetHitPoints(ExamplePawn caster, List<Transform> points) =>
            CollectTargets(caster, points, (side, pawn) => side.GetHitPoint(pawn));

        /// <summary>
        /// Показать цели, которые ещё не показаны, и своё изменение применившего. Отметки ставятся раньше рассылки:
        /// подписчики видят здоровье уже после удара
        /// </summary>
        private static void Show(AbilityShow show, IReadOnlyList<AbilityShowTarget> targets)
        {
            if (!show.IsOwnChangeShown)
            {
                show.IsOwnChangeShown = true;
                AddShownHealth(show.Caster, show.OwnHealthChange);
            }

            var shown = new List<AbilityShowTarget>();
            foreach (var target in targets)
            {
                if (target.IsShown)
                    continue;
                target.IsShown = true;
                AddShownHealth(target.Pawn, target.HealthChange);
                shown.Add(target);
            }

            foreach (var target in shown)
            {
                Raise(OnTargetShown, nameof(OnTargetShown), handler => handler(show, target));
                foreach (var hit in target.Hits)
                    RaiseHit(target.Pawn, hit);
                foreach (var change in target.BuffChanges)
                    RaiseBuffChange(target.Pawn, change);
            }

            RaiseShownChanged();
        }

        /// <summary>
        /// Применение посчитано. Новый показ становится последним раньше, чем закрывается прежний: признак показа между
        /// ними не опускается. Боя уже нет или способность не применилась — показа нет. Поля на экране нет — показ
        /// закрывается сразу: доиграть его некому
        /// </summary>
        private static void OnLaunchCompleted(AbilityLaunch launch)
        {
            if (IsOutOfBattle(BattleBus.Data.State) || !BattleShowReader.IsApplied(launch))
                return;
            var previous = _show;
            _show = BattleShowReader.Read(launch);
            if (previous != null)
                Finish(previous);
            var show = _show;
            SetShowing(true);
            // Признак сорвал подписчик: бой в «Отказе», показ уже закрыт
            if (show.IsClosed)
                return;
            foreach (var side in Sides)
                Raise<Action<AbilityShow>>(side.BringTargets, nameof(IPawnPlaces.BringTargets), bring => bring(show));
            Raise(OnShowCreated, nameof(OnShowCreated), handler => handler(show));
            if (Sides.Count == 0)
                Finish(show);
        }

        private static void OnTurnStarted()
        {
            WaitingSteps.Enqueue(new WaitingStep
            {
                Mover = BattleBus.CurrentTurn.Pawn,
                Kind = BattleBus.CurrentTurn.Kind
            });
            if (_turnStartWave != null)
                WaitingSteps.Enqueue(_turnStartWave);
            _turnStartWave = null;
            if (IsShowing)
                RaiseShownChanged();
            else
                ShowWaitingSteps();
        }

        private static void OnObserverRootCompleted(ImpactRootLog log)
        {
            if (IsOutOfBattle(BattleBus.Data.State))
                return;
            var wave = new WaitingStep
            {
                Hits = BattleShowReader.Read(log),
                BuffChanges = BattleShowReader.ReadBuffChanges(log)
            };
            if (wave.Hits.Count == 0 && wave.BuffChanges.Count == 0)
                return;
            if (BattleShowReader.GetRootKind(log) == ExampleCallKinds.TurnStart)
            {
                _turnStartWave = wave;
                return;
            }

            WaitingSteps.Enqueue(wave);
            if (!IsShowing)
                ShowWaitingSteps();
        }

        /// <summary>Показать ходы и волны хода, которых экран ещё не видел, по порядку</summary>
        private static void ShowWaitingSteps()
        {
            if (WaitingSteps.Count == 0)
                return;
            while (WaitingSteps.Count > 0)
            {
                var step = WaitingSteps.Dequeue();
                if (step.Mover != null)
                {
                    TurnsOnScreen.Add(step.Mover);
                    Raise(OnTurnShown, nameof(OnTurnShown), handler => handler(step.Mover, step.Kind));
                }

                foreach (var (pawn, hit) in step.Hits)
                    AddShownHealth(pawn, hit.Change);
                foreach (var (pawn, hit) in step.Hits)
                    RaiseHit(pawn, hit);
                foreach (var (pawn, change) in step.BuffChanges)
                    RaiseBuffChange(pawn, change);
            }

            RaiseShownChanged();
        }

        /// <summary>
        /// Бой окончен, загружается или отказал: замок показа отпускается, показ закрывается и забывается. При отказе бой
        /// ещё на экране — недосказанное показывается; иначе пешек в бою уже нет, и показ обрывается без событий.
        /// Загружается — бой ждёт сборки поля
        /// </summary>
        private static void OnStateChanged(BattleState previous, BattleState next)
        {
            if (!IsOutOfBattle(next))
                return;
            // Конец показа мог сорваться, не дойдя до замка. Вне боя не действует никто — отпустить его можно сразу
            AiBus.WaitLock.Unlock(ShowHolder);
            WaitingSteps.Clear();
            _turnStartWave = null;
            if (PlayingShow != null && next == BattleState.Faulted)
            {
                Finish(_show);
            }
            else if (PlayingShow != null)
            {
                _show.IsClosed = true;
                LowerShowing();
            }

            _show = null;
            TurnsOnScreen.Clear();
            ShownHealth.Clear();
            SetPrepared(null);
            BuiltSides.Clear();
            if (next == BattleState.Loading)
                AiBus.WaitLock.Lock(FieldHolder);
            else
                AiBus.WaitLock.Unlock(FieldHolder);
        }

        private static bool IsOutOfBattle(BattleState state) =>
            state is BattleState.Off or BattleState.Loading or BattleState.Faulted;

        private static void RaiseHit(ExamplePawn pawn, PawnHit hit) =>
            Raise(OnHit, nameof(OnHit), handler => handler(pawn, hit));

        private static void RaiseBuffChange(ExamplePawn pawn, PawnBuffChange change) =>
            Raise(OnBuffChanged, nameof(OnBuffChanged), handler => handler(pawn, change));

        private static void RaiseShownChanged()
        {
            if (!ImpactWaveBus.IsBusy)
                SyncShownHealth();
            Raise(OnShownChanged, nameof(OnShownChanged), handler => handler());
        }

        /// <summary>
        /// Здоровье на экране — по настоящему, за вычетом непоказанного. Только в затишье: посреди расчёта часть итога
        /// уже записана, а показа для неё ещё нет
        /// </summary>
        private static void SyncShownHealth()
        {
            foreach (var entry in BattleBus.Data.Index.All)
                ShownHealth[entry.Pawn] = GetHealth(entry.Pawn);
            foreach (var step in WaitingSteps)
            foreach (var (pawn, hit) in step.Hits)
                AddShownHealth(pawn, -hit.Change);
            if (_show == null)
                return;
            if (!_show.IsOwnChangeShown)
                AddShownHealth(_show.Caster, -_show.OwnHealthChange);
            foreach (var target in _show.Targets)
                if (!target.IsShown)
                    AddShownHealth(target.Pawn, -target.HealthChange);
        }

        /// <summary>Сдвинуть здоровье на экране; пешки ещё не было ни в одной сверке — ничего</summary>
        private static void AddShownHealth(ExamplePawn pawn, long change)
        {
            if (ShownHealth.TryGetValue(pawn, out var health))
                ShownHealth[pawn] = health + change;
        }

        private static long GetHealth(ExamplePawn pawn) =>
            pawn.GetParameter(ExampleParameterKeys.Hp).Value.RealValue;

        /// <summary>Место пешки у первой стороны, которая её знает; ни одной — <c>null</c></summary>
        private static Transform Find(ExamplePawn pawn, Func<IPawnPlaces, ExamplePawn, Transform> read)
        {
            foreach (var side in Sides)
            {
                var point = read(side, pawn);
                if (point != null)
                    return point;
            }

            return null;
        }

        private static void CollectTargets(ExamplePawn caster, List<Transform> points,
            Func<IPawnPlaces, ExamplePawn, Transform> read)
        {
            var show = GetShow(caster);
            if (show == null)
                return;
            // Атака с поддержкой идёт к тем, кого бьёт: усиленный союзник или сам применивший место удара не сдвигают
            var hasStruck = false;
            foreach (var target in show.Targets)
                hasStruck |= target.IsStruck;
            foreach (var target in show.Targets)
            {
                if (hasStruck && !target.IsStruck)
                    continue;
                var point = Find(target.Pawn, read);
                if (point != null)
                    points.Add(point);
            }
        }

        /// <summary>Рассылка по одному подписчику: исключение подписчика — в лог, остальные событие получают</summary>
        private static void Raise<T>(T handlers, string eventName, Action<T> invoke) where T : Delegate
        {
            if (handlers == null)
                return;
            foreach (var handler in handlers.GetInvocationList())
                try
                {
                    invoke((T)handler);
                }
                catch (Exception exception)
                {
                    var target = handler.Target as UnityEngine.Object;
                    Debug.LogError($"[{nameof(BattleShowBus)}] {handler.Method.DeclaringType?.Name}."
                                   + $"{handler.Method.Name} упал на событии {eventName}.", target);
                    Debug.LogException(exception, target);
                }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            OnShowCreated = null;
            OnAttackStarted = null;
            OnTargetShown = null;
            OnHit = null;
            OnShownChanged = null;
            OnPreparedChanged = null;
            OnTurnShown = null;
            OnBuffChanged = null;
            TurnsOnScreen.Clear();
            WaitingSteps.Clear();
            _turnStartWave = null;
            BuiltSides.Clear();
            Sides.Clear();
            ShownHealth.Clear();
            _show = null;
            PreparedAbility = null;
            IsShowing = new BoolData(false, Key);
        }

        /// <summary>Подписка на бой — до загрузки сцены: применение не пропадёт, даже если поле ещё не собрано</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AttachOnStart()
        {
            TraitsBus.OnLaunchCompleted += OnLaunchCompleted;
            BattleBus.OnObserverRootCompleted += OnObserverRootCompleted;
            BattleBus.OnIdle += RaiseShownChanged;
            BattleBus.OnTurnStarted += OnTurnStarted;
            BattleBus.OnTurnEnded += RaiseShownChanged;
            BattleBus.OnStateChanged += OnStateChanged;
        }
    }
}
