using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Character.Controllers;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.Core.DatabaseSystem.Bus;

namespace Vortex.BattleSystem.Examples.CharacterBattle
{
    /// <summary>
    /// Участник боя из персонажа основной игры: описывает персонажа на языке боя. Своих данных не хранит, значений не
    /// пересчитывает, персонажа не меняет.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Участника создаёт тот, кто собирает бой, на каждый бой заново. Герой он или моб, решает создающий: описание
    /// персонажа этого не знает.</item>
    /// <item>Своих и врагов бой различает по номеру стороны в составе, а не по этому выбору. Выбор решает другое: герою
    /// бой отдаёт результат и ищет его по guid при загрузке из сохранения, мобу — нет.</item>
    /// <item>Одного героя ставят в состав один раз: участника с повторным guid бой пропустит. Мобов из одного персонажа
    /// может быть несколько.</item>
    /// <item>Героя по guid при загрузке боя из сохранения ищет владелец персонажей; здесь такого поиска нет.</item>
    /// </list>
    /// </remarks>
    public sealed class CharacterParticipant : IBattleParticipant
    {
        /// <summary>
        /// Характеристики, которые бой берёт у персонажа. Здоровье, ману и отсчёт хода бой пишет сам; без любого другого
        /// ключа карты параметров пешка не родится
        /// </summary>
        private static readonly string[] CharacteristicKeys =
        {
            ExampleParameterKeys.HpMax,
            ExampleParameterKeys.ManaMax,
            ExampleParameterKeys.Attack,
            ExampleParameterKeys.Ability,
            ExampleParameterKeys.Luck,
            ExampleParameterKeys.Speed
        };

        /// <summary>Знак между guid описания и номером моба в имени пешки</summary>
        private const char NumberMark = '#';

        private readonly ExampleCharacter _character;

        /// <summary>Окончание имени пешки: у моба — «#номер», у героя пусто</summary>
        private readonly string _nameSuffix;

        private CharacterParticipant(ExampleCharacter character, string guid, string nameSuffix)
        {
            _character = character;
            Guid = guid;
            _nameSuffix = nameSuffix;
        }

        /// <summary>Id персонажа; у моба — null</summary>
        public string Guid { get; }

        /// <summary>Участник-герой: бой узнаёт его по Id персонажа и отдаёт ему результат</summary>
        /// <param name="character">Персонаж; загруженный — после восстановления</param>
        /// <returns>Участник</returns>
        /// <exception cref="ArgumentNullException">Персонаж не задан</exception>
        /// <exception cref="ArgumentException">У персонажа нет Id — данные ещё не загружены: без него бой молча принял бы
        /// героя за моба</exception>
        public static CharacterParticipant CreateHero(ExampleCharacter character)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            if (string.IsNullOrEmpty(character.Id))
                throw new ArgumentException("У персонажа нет Id: участника создают после загрузки персонажа.",
                    nameof(character));
            return new CharacterParticipant(character, character.Id, string.Empty);
        }

        /// <summary>Участник-моб: guid участника пустой, результат боя ему не отдают</summary>
        /// <param name="character">Персонаж; загруженный — после восстановления</param>
        /// <param name="number">
        /// Номер моба: отличает в бою мобов с одним описанием. Разные номера таким мобам на обеих сторонах даёт
        /// создающий; повтор здесь не проверяется
        /// </param>
        /// <returns>Участник</returns>
        /// <exception cref="ArgumentNullException">Персонаж не задан</exception>
        public static CharacterParticipant CreateMob(ExampleCharacter character, int number)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            return new CharacterParticipant(character, null, $"{NumberMark}{number}");
        }

        /// <summary>Описание персонажа, из которого родилась пешка: и у героя, и у моба, и после загрузки боя</summary>
        /// <param name="pawn">Пешка, данные рождения которой собрал такой участник</param>
        /// <returns>Описание из Database</returns>
        /// <exception cref="ArgumentNullException">Пешка не задана</exception>
        /// <exception cref="InvalidOperationException">Описания в Database нет: запись удалена или пешка рождена не из
        /// персонажа</exception>
        public static ExampleCharacterDefinition GetDefinition(ExamplePawn pawn)
        {
            if (pawn == null)
                throw new ArgumentNullException(nameof(pawn));
            return FindDefinition(pawn.Id);
        }

        /// <summary>Описание персонажа, из которого пешка только родится, — для проверок до старта боя</summary>
        /// <param name="birth">Данные рождения, которые собрал такой участник</param>
        /// <returns>Описание из Database</returns>
        /// <exception cref="ArgumentNullException">Данные не заданы</exception>
        /// <exception cref="InvalidOperationException">Описания в Database нет</exception>
        public static ExampleCharacterDefinition GetDefinition(PawnBirthData birth)
        {
            if (birth == null)
                throw new ArgumentNullException(nameof(birth));
            return FindDefinition(birth.Core.Id);
        }

        private static ExampleCharacterDefinition FindDefinition(string pawnId)
        {
            var mark = pawnId.IndexOf(NumberMark);
            return Database.GetRecord<ExampleCharacterDefinition>(mark < 0 ? pawnId : pawnId.Substring(0, mark)) ??
                   throw new InvalidOperationException($"Описания персонажа для пешки {pawnId} в Database нет.");
        }

        /// <summary>
        /// Данные рождения пешки по текущему уровню персонажа; каждый вызов собирает их заново. Уровень, поднятый позже,
        /// на рождённую пешку не влияет
        /// </summary>
        /// <returns>
        /// Вместо имени пешки — guid описания персонажа, у моба с номером: «guid#номер». Описание по пешке находит
        /// <see cref="GetDefinition(ExamplePawn)"/>; в журналах боя вместо имени будет эта строка. Черты — сначала
        /// способности в порядке персонажа (первая — обычная атака), за ними врождённые черты и стартовые баффы
        /// </returns>
        /// <exception cref="InvalidOperationException">Персонаж не восстановлен после загрузки; нет настроек персонажей
        /// или формулы роста; ответ формулы меньше допустимого</exception>
        /// <exception cref="OverflowException">Характеристика не уместилась в число</exception>
        public PawnBirthData CreateBirthData()
        {
            var definition = _character.Definition;
            var values = new Dictionary<string, long>(CharacteristicKeys.Length, StringComparer.Ordinal);
            foreach (var key in CharacteristicKeys)
                values.Add(key, _character.GetCharacteristic(key));
            var traits = new List<string>(_character.GetOpenAbilities());
            traits.AddRange(ExampleCharacterController.GetInnateTraits());
            traits.AddRange(ExampleCharacterController.GetStartBuffs());
            return new PawnBirthData(definition.GuidPreset + _nameSuffix, definition.ClassKey, _character.Level.Value,
                values, traits);
        }

        /// <summary>
        /// Намеренно пусто: здоровье между боями не переносится, опыта у персонажа нет — записывать нечего
        /// </summary>
        /// <param name="state">Состояние пешки из итогового снимка боя</param>
        /// <param name="sideWon">Сторона участника победила</param>
        public void AcceptTransfer(PawnSaveData state, bool sideWon)
        {
        }
    }
}
