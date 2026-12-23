using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Цели способности: собирает вход видов из индекса боя и спрашивает у них допустимых, определённых при запуске и
    /// случайных — выбранных броском или всех возможных для пробы. Кто подходит виду, решает сам вид. Изгнанных союзников
    /// и противников виды не видят; изгнанному герою в применении отказывает основа.
    /// </summary>
    internal static partial class TargetsController
    {
        /// <summary>
        /// Больше номеров за один подбор вид не спрашивает: подбору без повторов из 255 пешек хватает 255. Предел
        /// обрывает вид, который повторяет вопрос, пока ответ не сменится
        /// </summary>
        private const int MaxPicks = 1000;

        /// <summary>Допустимые цели видов: кого способность может задеть, пока выбор не сделан</summary>
        /// <param name="hero">Пешка-владелец способности</param>
        /// <param name="kinds">Виды цели без повторов</param>
        internal static TargetsByKind GetAllowed(ExamplePawn hero, IReadOnlyList<TargetKind> kinds)
        {
            var query = CreateQuery(hero);
            var groups = new List<TargetGroup>(kinds.Count);
            foreach (var kind in kinds)
                groups.Add(new TargetGroup(kind.GetType(), kind.GetAllowed(query)));
            return new TargetsByKind(groups);
        }

        /// <summary>Из допустимых целей — строки только тех видов, которые выбирает игрок</summary>
        /// <param name="allowed">Допустимые цели всех видов способности</param>
        /// <param name="kinds">Все виды цели способности без повторов</param>
        internal static TargetsByKind GetSelectable(TargetsByKind allowed, IReadOnlyList<TargetKind> kinds)
        {
            var groups = new List<TargetGroup>();
            foreach (var kind in kinds)
                if (kind.Choice == TargetChoice.Player && allowed.TryGet(kind.GetType(), out var group))
                    groups.Add(group);
            return new TargetsByKind(groups);
        }

        /// <summary>Сузить строки на выбор игрока до разрешённых пешек. Строка может опустеть</summary>
        /// <param name="selectable">Строки, которые выбирает игрок, — из <see cref="GetSelectable"/></param>
        /// <param name="permitted">Пешки, которых разрешила проверка запуска</param>
        internal static TargetsByKind Narrow(TargetsByKind selectable, IReadOnlyList<BasePawn> permitted)
        {
            var groups = new List<TargetGroup>(selectable.Groups.Count);
            foreach (var group in selectable.Groups)
                groups.Add(new TargetGroup(group.Kind, GetChosen(group.Pawns, permitted)));
            return new TargetsByKind(groups);
        }

        /// <summary>Допустимые цели всех видов, где строки на выбор игрока заменены суженными</summary>
        /// <param name="allowed">Допустимые цели всех видов способности</param>
        /// <param name="narrowed">Её же суженные строки, которые выбирает игрок, — из <see cref="Narrow"/></param>
        internal static TargetsByKind ReplaceSelectable(TargetsByKind allowed, TargetsByKind narrowed)
        {
            var groups = new List<TargetGroup>(allowed.Groups.Count);
            foreach (var group in allowed.Groups)
                groups.Add(narrowed.TryGet(group.Kind, out var replacement) ? replacement : group);
            return new TargetsByKind(groups);
        }

        /// <summary>Определить цели при запуске — по всем видам, кроме случайных</summary>
        /// <param name="hero">Пешка-владелец способности</param>
        /// <param name="kinds">Виды цели без повторов</param>
        /// <param name="selected">Цели, которые передал вызывающий</param>
        /// <exception cref="ArgumentException">
        /// На вид, который выбирает игрок, пришлась не одна цель, или переданная цель не подошла ни одному такому виду
        /// </exception>
        internal static TargetsByKind Resolve(ExamplePawn hero, IReadOnlyList<TargetKind> kinds,
            IReadOnlyList<BasePawn> selected)
        {
            var query = CreateQuery(hero);
            var chosen = new List<ExamplePawn>(selected.Count);
            foreach (var pawn in selected)
                chosen.Add(pawn as ExamplePawn ?? throw new ArgumentException(
                    $"Цель запуска {pawn} — не пешка образца.", nameof(selected)));

            var used = new List<ExamplePawn>(chosen.Count);
            var groups = new List<TargetGroup>(kinds.Count);
            foreach (var kind in kinds)
            {
                if (kind.Choice == TargetChoice.Random)
                    continue;
                var group = new TargetGroup(kind.GetType(), kind.Resolve(query, chosen));
                groups.Add(group);
                if (kind.Choice != TargetChoice.Player)
                    continue;
                if (group.Pawns.Count != 1)
                    throw new ArgumentException($"Запуск способности {hero}: на вид цели {group.Kind.Name} передано " +
                                                $"целей {group.Pawns.Count}, а нужна одна.", nameof(selected));
                used.Add(group.Pawns[0]);
            }

            foreach (var pawn in chosen)
                if (!Contains(used, pawn))
                    throw new ArgumentException(
                        $"Запуск способности {hero}: цель {pawn} не подходит ни одному виду цели, который выбирают.",
                        nameof(selected));
            return new TargetsByKind(groups);
        }

        /// <summary>Выбрать цели случайных видов броском боя</summary>
        /// <param name="hero">Пешка-владелец способности</param>
        /// <param name="kinds">Виды цели без повторов</param>
        /// <param name="resolved">Цели, определённые при запуске: выбранных игроком случай не берёт</param>
        /// <returns>По строке на случайный вид; видов нет — пусто</returns>
        internal static List<TargetGroup> PickRandom(ExamplePawn hero, IReadOnlyList<TargetKind> kinds,
            TargetsByKind resolved) =>
            ResolveRandom(hero, kinds, GetPlayerChoice(kinds, resolved), RandomPickController.RollPick);

        /// <summary>Все возможные цели случайных видов — для пробы, без броска</summary>
        /// <param name="hero">Пешка-владелец способности</param>
        /// <param name="kinds">Виды цели без повторов</param>
        /// <param name="resolved">Цели, определённые при запуске: выбранных игроком случай не берёт</param>
        /// <param name="shares">Доля вида, у которого бой возьмёт не всех; берёт всех — строки нет</param>
        /// <returns>По строке на случайный вид; видов нет — пусто</returns>
        internal static List<TargetGroup> GetCandidates(ExamplePawn hero, IReadOnlyList<TargetKind> kinds,
            TargetsByKind resolved, out List<RandomShare> shares)
        {
            var query = CreateQuery(hero);
            var chosen = GetPlayerChoice(kinds, resolved);
            var groups = new List<TargetGroup>();
            shares = new List<RandomShare>();
            foreach (var kind in kinds)
            {
                if (kind is not RandomTargetKind random)
                    continue;
                var group = new TargetGroup(kind.GetType(), random.Resolve(query, chosen));
                var picked = Pick(random, group.Pawns, PickFirst).Count;
                groups.Add(group);
                if (picked != group.Pawns.Count)
                    shares.Add(new RandomShare(group.Kind, picked, group.Pawns.Count));
            }

            return groups;
        }

        /// <summary>Цели, которые выбрал игрок</summary>
        /// <param name="kinds">Виды цели без повторов</param>
        /// <param name="resolved">Цели, определённые при запуске</param>
        /// <returns>Цели видов, которые выбирает игрок; таких видов нет — пусто</returns>
        internal static List<ExamplePawn> GetPlayerChoice(IReadOnlyList<TargetKind> kinds, TargetsByKind resolved)
        {
            var chosen = new List<ExamplePawn>();
            foreach (var kind in kinds)
                if (kind.Choice == TargetChoice.Player)
                    chosen.AddRange(GetPawns(resolved, kind.GetType()));
            return chosen;
        }

        /// <summary>
        /// Сколько целей достанется каждому случайному виду — без броска: число от случая не зависит. Выбором игрока
        /// считается первая допустимая цель каждого его вида
        /// </summary>
        /// <param name="hero">Пешка-владелец способности</param>
        /// <param name="kinds">Виды цели без повторов</param>
        /// <param name="allowed">Допустимые цели видов</param>
        /// <returns>По строке на случайный вид; состав строк — не прогноз, верно только их число пешек</returns>
        internal static List<TargetGroup> SampleRandom(ExamplePawn hero, IReadOnlyList<TargetKind> kinds,
            TargetsByKind allowed)
        {
            var chosen = new List<ExamplePawn>();
            foreach (var kind in kinds)
            {
                if (kind.Choice != TargetChoice.Player)
                    continue;
                var pawns = GetPawns(allowed, kind.GetType());
                if (pawns.Count > 0)
                    chosen.Add(pawns[0]);
            }

            return ResolveRandom(hero, kinds, chosen, PickFirst);
        }

        /// <summary>Пешки вида</summary>
        /// <param name="targets">Цели по видам</param>
        /// <param name="kind">Точный тип вида цели</param>
        /// <exception cref="InvalidOperationException">Вид не определяли</exception>
        internal static IReadOnlyList<ExamplePawn> GetPawns(TargetsByKind targets, Type kind) =>
            targets.TryGet(kind, out var group)
                ? group.Pawns
                : throw new InvalidOperationException($"Цели вида {kind.Name} не определены.");

        /// <summary>Пешки вида, который стоит в настройке логики</summary>
        /// <param name="targets">Цели по видам</param>
        /// <param name="user">Логика с видом цели</param>
        /// <exception cref="InvalidOperationException">Вид не определяли</exception>
        internal static IReadOnlyList<ExamplePawn> GetPawns(TargetsByKind targets, ITargetKindUser user) =>
            GetPawns(targets, user.TargetKind.GetType());

        /// <summary>Живые сейчас пешки вида, который стоит в настройке логики. Новый список при каждом вызове</summary>
        /// <param name="targets">Цели по видам</param>
        /// <param name="user">Логика с видом цели</param>
        /// <exception cref="InvalidOperationException">Вид не определяли</exception>
        internal static List<ExamplePawn> GetLiving(TargetsByKind targets, ITargetKindUser user) =>
            GetLiving(GetPawns(targets, user));

        /// <summary>Пешка — цель вида, который стоит в настройке логики; жива ли она, не важно</summary>
        /// <param name="targets">Цели по видам</param>
        /// <param name="user">Логика с видом цели</param>
        /// <param name="pawn">Пешка</param>
        /// <exception cref="InvalidOperationException">Вид не определяли</exception>
        internal static bool IsTarget(TargetsByKind targets, ITargetKindUser user, ExamplePawn pawn) =>
            Contains(GetPawns(targets, user), pawn);

        private static List<TargetGroup> ResolveRandom(ExamplePawn hero, IReadOnlyList<TargetKind> kinds,
            IReadOnlyList<ExamplePawn> chosen, Func<int, int> pick)
        {
            var query = CreateQuery(hero);
            var groups = new List<TargetGroup>();
            foreach (var kind in kinds)
                if (kind is RandomTargetKind random)
                    groups.Add(new TargetGroup(kind.GetType(), Pick(random, random.Resolve(query, chosen), pick)));
            return groups;
        }

        /// <summary>Выбор одного случайного вида; вопросы вида проверяются одинаково в бою, пробе и запросе</summary>
        /// <exception cref="ArgumentOutOfRangeException">Вид спросил номер не из 1–255 вариантов</exception>
        /// <exception cref="InvalidOperationException">Вид спросил больше <see cref="MaxPicks"/> номеров</exception>
        private static IReadOnlyList<ExamplePawn> Pick(RandomTargetKind kind, IReadOnlyList<ExamplePawn> candidates,
            Func<int, int> pick)
        {
            var asked = 0;
            return kind.Pick(candidates, options =>
            {
                if (options < 1 || options > byte.MaxValue)
                    throw new ArgumentOutOfRangeException(nameof(options), options,
                        $"Вид цели {kind.GetType().Name}: вариантов должно быть от 1 до {byte.MaxValue}.");
                if (++asked > MaxPicks)
                    throw new InvalidOperationException(
                        $"Вид цели {kind.GetType().Name} спросил больше {MaxPicks} случайных номеров за один подбор: " +
                        "взятую пешку убирают из вариантов, а не повторяют вопрос.");
                return pick(options);
            });
        }

        /// <summary>Вход видов: герой и стороны индекса боя без изгнанных, с местами противников</summary>
        private static TargetQuery CreateQuery(ExamplePawn hero)
        {
            var index = BattleBus.Data.Index;
            var own = index.GetByPawn(hero) ?? throw new InvalidOperationException(
                $"Цели способности: пешки {hero} нет в составе боя.");
            var enemies = new List<ExamplePawn>();
            var places = new List<int>();
            foreach (var entry in GetPresent(index.GetSide(1 - own.Side)))
            {
                enemies.Add(entry.Pawn);
                places.Add(entry.Number);
            }

            var allies = new List<ExamplePawn>();
            foreach (var entry in GetPresent(index.GetSide(own.Side)))
                allies.Add(entry.Pawn);
            return new TargetQuery(hero, allies, enemies, places);
        }

        private static IEnumerable<BattlePawnEntry> GetPresent(IReadOnlyList<BattlePawnEntry> side)
        {
            foreach (var entry in side)
                if (!entry.IsExiled)
                    yield return entry;
        }

        /// <summary>Номер без броска: нужно только число целей, а оно от случая не зависит</summary>
        private static int PickFirst(int options) => 0;
    }
}
