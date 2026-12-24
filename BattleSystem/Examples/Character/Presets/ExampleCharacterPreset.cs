using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.Unity.DatabaseSystem.Presets;

namespace Vortex.BattleSystem.Examples.Character.Presets
{
    /// <summary>
    /// Ассет описания персонажа в Database: данные записи базы, ключ класса и состав. Рабочую копию
    /// (<see cref="ExampleCharacterDefinition"/>) база строит переносом одноимённых публичных свойств.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Контракт переноса: имена и типы <see cref="ClassKey"/> и <see cref="Composition"/> совпадают со свойствами
    /// описания и меняются только вместе с ними. Других публичных свойств у пресета нет.</item>
    /// <item>Имена сериализуемых полей — формат данных пресетов: не переименовывать.</item>
    /// <item>Запись — только одиночная (Singleton): описание одно на всех персонажей этого вида, а уровень хранит сам
    /// персонаж.</item>
    /// <item>В игре пресет не используется: персонаж читает описание.</item>
    /// </list>
    /// </remarks>
    public sealed partial class ExampleCharacterPreset : RecordPreset<ExampleCharacterDefinition>
    {
        // Источник списка — в редакторной части: в сборке игры его нет, поэтому имя задано строкой
        [SerializeField, ValueDropdown("@ClassOptions()"),
         Tooltip("Класс персонажа — ключ из списка классов в настройках пакета.")]
        private string classKey;

        [SerializeField, Tooltip("Характеристики, способности и расширения персонажа.")]
        private CharacterComposition composition = new();

        /// <summary>Ключ класса из списка настроек пакета</summary>
        public string ClassKey => classKey;

        /// <summary>Состав: характеристики, способности и расширения; содержимое закрыто</summary>
        public CharacterComposition Composition => composition;
    }
}
