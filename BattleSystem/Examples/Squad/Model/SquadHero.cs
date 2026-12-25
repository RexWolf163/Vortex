using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.Squad.Model
{
    /// <summary>
    /// Герой отряда: персонаж и накопленный опыт. Сохраняется вместе с отрядом.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Запись переживает эволюцию: меняются персонаж и опыт, а запись остаётся той же. Хранят её, а не
    /// персонажа.</item>
    /// <item>Имя типа, пространство имён, сборка и имена свойств — формат сохранения: не переименовывать и не
    /// переносить.</item>
    /// </list>
    /// </remarks>
    [POCO]
    public sealed class SquadHero
    {
        /// <summary>Пустая запись — только для сериализатора</summary>
        public SquadHero()
        {
        }

        /// <summary>Новый герой без опыта</summary>
        /// <param name="character">Персонаж</param>
        internal SquadHero(ExampleCharacter character) => Character = character;

        /// <summary>
        /// Персонаж. После загрузки пригоден с <c>GameController.OnLoadGame</c>. Уровень ему меняет только начисление
        /// опыта
        /// </summary>
        public ExampleCharacter Character { get; internal set; }

        /// <summary>Сколько опыта накоплено всего на этой ступени; верхней границы нет</summary>
        public long Experience { get; internal set; }
    }
}
