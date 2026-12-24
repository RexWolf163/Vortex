using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Character.Controllers;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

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
            return new CharacterParticipant(character, null, $"#{number}");
        }

        /// <summary>
        /// Данные рождения пешки по текущему уровню персонажа; каждый вызов собирает их заново. Уровень, поднятый позже,
        /// на рождённую пешку не влияет
        /// </summary>
        /// <returns>
        /// Вместо имени пешки — guid описания персонажа, у моба с номером: «guid#номер». По guid до знака «#» можно
        /// найти описание в Database; в журналах боя вместо имени будет эта строка. Способности — в порядке персонажа: первая —
        /// обычная атака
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
            return new PawnBirthData(definition.GuidPreset + _nameSuffix, definition.ClassKey, values,
                _character.GetOpenAbilities());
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
