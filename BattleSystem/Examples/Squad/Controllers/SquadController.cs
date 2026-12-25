using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Character.Controllers;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Squad.Model;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.BattleSystem.Examples.Squad.Controllers
{
    /// <summary>
    /// Отряд игрока: кто в нём состоит, выдача героя, опыт и эволюция.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Загруженных героев отряд восстанавливает на переходе игры в <c>Play</c>. Он всегда идёт раньше
    /// <c>GameController.OnLoadGame</c>, поэтому подписчики загрузки читают героев при любом порядке подписки. До
    /// <c>OnLoadGame</c> героев не читают.</item>
    /// <item>Кто из героев идёт в бой, отряд не хранит.</item>
    /// <item>Во время боя героев не эволюционируют: бой, загруженный из сохранения, прежнего персонажа в отряде не
    /// найдёт и доиграет без передачи ему результата.</item>
    /// <item>После каждого изменения приходит общее событие данных игры, об уровне оповещает сам персонаж.</item>
    /// </list>
    /// </remarks>
    public static class SquadController
    {
        private const int StartLevel = 1;

        /// <summary>
        /// Герой эволюционировал: запись героя, прежний персонаж, прежний опыт. Приходит после замены: в записи уже
        /// новый персонаж первого уровня без опыта. Что перенести от прежнего, решает подписчик
        /// </summary>
        /// <remarks>
        /// Из обработчика можно вызывать операции отряда; следующий обработчик увидит героя уже после них. Исключение
        /// обработчика выходит к вызвавшему эволюцию, замена остаётся.
        /// </remarks>
        public static event Action<SquadHero, ExampleCharacter, long> OnEvolved;

        /// <summary>Герои в порядке выдачи. Новая игра и загрузка создают новый список: ссылку не хранят</summary>
        public static IReadOnlyList<SquadHero> Heroes => List;

        private static List<SquadHero> List => GameController.Get<SquadData>().Heroes;

        /// <summary>
        /// Данные игры загружаются, герои ещё не восстановлены. Отличает начало игры от снятия паузы: в <c>Play</c> игра
        /// переходит в обоих случаях
        /// </summary>
        private static bool _isRestorePending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            OnEvolved = null;
            _isRestorePending = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            GameController.OnGameStateChanged -= OnGameStateChanged;
            GameController.OnGameStateChanged += OnGameStateChanged;
            BattleBus.RegisterParticipantAdapter(new SquadParticipantAdapter());
        }

        /// <summary>
        /// Игра начинается после загрузки данных — восстановить героев. Состояние — любое игровое, а не только
        /// <c>Play</c>: другой подписчик мог поставить паузу прямо на этом переходе
        /// </summary>
        private static void OnGameStateChanged()
        {
            switch (GameController.GetState())
            {
                case GameStates.Off:
                    _isRestorePending = false;
                    break;
                case GameStates.Loading:
                    _isRestorePending = true;
                    break;
                default:
                    if (!_isRestorePending)
                        return;
                    _isRestorePending = false;
                    Restore();
                    break;
            }
        }

        /// <summary>Выдать героя: первый уровень, без опыта, в конец отряда</summary>
        /// <param name="definitionGuid">Guid описания персонажа; в пресете обязана быть <see cref="HeroStage"/></param>
        /// <returns>false — герой уже в отряде на любой своей ступени, описания нет или в нём нет ступени: причина в
        /// логе, отряд не изменился</returns>
        /// <exception cref="InvalidOperationException">Ссылки ступеней замкнуты в круг</exception>
        public static bool AddHero(string definitionGuid)
        {
            var character = CreateCharacter(definitionGuid);
            if (character == null)
                return false;
            if (IsMember(definitionGuid))
            {
                SquadTools.Error($"Герой {character.Definition.Name} не выдан: он уже в отряде.");
                return false;
            }

            List.Add(new SquadHero(character));
            GameController.CallUpdateEvent();
            return true;
        }

        /// <summary>
        /// Начислить опыт. Уровень поднимается на столько, на сколько хватает всего накопленного, но не выше предела
        /// ступени; вниз не идёт
        /// </summary>
        /// <param name="hero">Герой из отряда</param>
        /// <param name="amount">Сколько опыта, не меньше 1</param>
        /// <returns>false — количество меньше 1: причина в логе, ничего не изменилось</returns>
        /// <exception cref="ArgumentException">Героя в отряде нет: у вызывающего устаревшая ссылка</exception>
        /// <exception cref="InvalidOperationException">Нет формулы опыта, нужный опыт не растёт с уровнем или из
        /// пресета героя убрали ступень</exception>
        /// <exception cref="OverflowException">Опыт больше <c>long</c></exception>
        public static bool AddExperience(SquadHero hero, long amount)
        {
            RequireMember(hero);
            if (amount < 1)
            {
                SquadTools.Error($"Опыт герою {hero.Character.Definition.Name} не начислен: количество {amount} " +
                                 "меньше 1.");
                return false;
            }

            var experience = checked(hero.Experience + amount);
            var level = CalculateLevel(hero.Character, experience);

            hero.Experience = experience;
            GameController.CallUpdateEvent();
            if (level != hero.Character.Level.Value)
                hero.Character.SetLevel(level);
            return true;
        }

        /// <summary>
        /// Доступна ли эволюция сейчас: есть следующая ступень, условия выполнены, цены хватает. Ничего не меняет
        /// </summary>
        /// <param name="hero">Герой из отряда</param>
        /// <exception cref="ArgumentException">Героя в отряде нет: у вызывающего устаревшая ссылка</exception>
        /// <exception cref="InvalidOperationException">Из пресета героя убрали ступень</exception>
        public static bool CanEvolve(SquadHero hero)
        {
            RequireMember(hero);
            return FindRefusal(GetStage(hero.Character)) == null;
        }

        /// <summary>
        /// Эволюционировать: списать цену и заменить персонажа следующей ступенью первого уровня без опыта
        /// </summary>
        /// <param name="hero">Герой из отряда</param>
        /// <returns>false — эволюция недоступна или следующую ступень не создать: причина в логе, цена не
        /// тронута</returns>
        /// <remarks>
        /// Инвентарь сообщает о списании сразу, посреди оплаты: герой ещё прежний. Из этих событий операции отряда не
        /// вызывают, а исключение их обработчика прервёт эволюцию с частично списанной ценой.
        /// </remarks>
        /// <exception cref="ArgumentException">Героя в отряде нет: у вызывающего устаревшая ссылка</exception>
        /// <exception cref="InvalidOperationException">Инвентарь отказал после проверки цены или из пресета героя
        /// убрали ступень</exception>
        public static bool Evolve(SquadHero hero)
        {
            RequireMember(hero);
            var previous = hero.Character;
            var stage = GetStage(previous);
            var refusal = FindRefusal(stage);
            if (refusal != null)
            {
                SquadTools.Error($"Эволюция героя {previous.Definition.Name} не состоялась: {refusal}.");
                return false;
            }

            var next = CreateCharacter(stage.NextStage);
            if (next == null)
                return false;

            StagePriceController.Pay(stage.Price);

            var experience = hero.Experience;
            hero.Character = next;
            hero.Experience = 0;
            GameController.CallUpdateEvent();
            OnEvolved?.Invoke(hero, previous, experience);
            return true;
        }

        /// <summary>Состоит ли в отряде этот герой — на этой, более низкой или более высокой ступени</summary>
        /// <param name="definitionGuid">Guid описания любой его ступени</param>
        internal static bool IsMember(string definitionGuid)
        {
            foreach (var hero in List)
                if (HeroLineController.IsSameHero(hero.Character.Definition.GuidPreset, definitionGuid))
                    return true;
            return false;
        }

        /// <summary>
        /// Есть ли в отряде герой на этой ступени или выше, уровнем не ниже заданного. Вне игры и во время загрузки —
        /// нет: в памяти прошлая игра или ещё не восстановленные персонажи
        /// </summary>
        /// <param name="stageGuid">Guid описания ступени</param>
        /// <param name="minLevel">Наименьший уровень на той ступени, где герой сейчас</param>
        /// <exception cref="InvalidOperationException">Ссылки ступеней замкнуты в круг</exception>
        internal static bool HasHero(string stageGuid, int minLevel)
        {
            if (GameController.GetState() is GameStates.Off or GameStates.Loading)
                return false;

            foreach (var hero in List)
                if (hero.Character.Level.Value >= minLevel &&
                    HeroLineController.Reaches(stageGuid, hero.Character.Definition.GuidPreset))
                    return true;
            return false;
        }

        /// <summary>Загруженные персонажи становятся пригодны; кого не восстановить, выпадает из отряда</summary>
        private static void Restore()
        {
            List.RemoveAll(hero =>
            {
                if (hero.Character.Restore())
                    return false;
                SquadTools.Error($"Герой {hero.Character.Id} выпал из отряда: описания больше нет. Накоплено опыта — " +
                                 $"{hero.Experience}.");
                return true;
            });
            GameController.CallUpdateEvent();
        }

        /// <summary>Персонаж первого уровня; <c>null</c> — описания или ступени в нём нет, причина в логе</summary>
        private static ExampleCharacter CreateCharacter(string definitionGuid)
        {
            var character = ExampleCharacterController.Create(definitionGuid, StartLevel);
            if (character == null)
                return null;
            if (character.Definition.GetExtension<HeroStage>() != null)
                return character;

            SquadTools.Error($"Персонаж {character.Definition.Name} не может быть героем: в его пресете нет " +
                             $"расширения {nameof(HeroStage)}.");
            return null;
        }

        /// <summary>Уровень, на который хватает опыта; не ниже текущего и не выше предела ступени</summary>
        private static int CalculateLevel(ExampleCharacter character, long experience)
        {
            var limit = GetStage(character).MaxLevel;
            var level = character.Level.Value;
            if (level >= limit)
                return level;

            var formula = SquadSettingsController.GetFormula();
            var reached = level > StartLevel ? formula.GetTotal(level) : 0;
            while (level < limit)
            {
                var needed = formula.GetTotal(level + 1);
                if (needed <= reached)
                    throw new InvalidOperationException(
                        $"Формула опыта {formula.GetType().Name} не растёт: для уровня {level + 1} нужно {needed}, " +
                        $"для предыдущего — {reached}.");
                if (experience < needed)
                    break;
                level++;
                reached = needed;
            }

            return level;
        }

        /// <summary>Почему эволюция недоступна; <c>null</c> — доступна</summary>
        private static string FindRefusal(HeroStage stage)
        {
            if (string.IsNullOrEmpty(stage.NextStage))
                return "ступень последняя";
            if (!stage.Conditions.Check())
                return "условия не выполнены";
            return StagePriceController.CanPay(stage.Price) ? null : "цены не хватает";
        }

        private static HeroStage GetStage(ExampleCharacter character) =>
            character.Definition.GetExtension<HeroStage>() ?? throw new InvalidOperationException(
                $"У героя {character.Definition.Name} нет ступени: из пресета убрали расширение {nameof(HeroStage)}.");

        private static void RequireMember(SquadHero hero)
        {
            if (!List.Contains(hero))
                throw new ArgumentException("Такого героя в отряде нет: ссылка устарела.", nameof(hero));
        }
    }
}
