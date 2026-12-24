using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Character.Abstractions;
using Vortex.Core.DatabaseSystem.Model;

namespace Vortex.BattleSystem.Examples.Character.Model
{
    /// <summary>
    /// Описание персонажа — рабочая копия пресета в Database (одиночная запись): кто он, его класс, состав и полный
    /// список способностей. Одно на всех персонажей этого вида, герой это или моб; в игре только читается.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Описание берут только одиночной записью: новая копия записи (<c>GetNewRecord</c>) не нужна. Глубоко
    /// копировать само описание нельзя — готовый список способностей в копии потеряется.</item>
    /// <item>Свойства заполняет только перенос из пресета по одноимённым свойствам: имена и типы <see cref="ClassKey"/> и
    /// <see cref="Composition"/> здесь и в пресете меняются только вместе.</item>
    /// <item>Текущего уровня описание не знает: что открыто сейчас и чему равны характеристики, отвечает персонаж.</item>
    /// <item>Не сохраняется.</item>
    /// </list>
    /// </remarks>
    public sealed class ExampleCharacterDefinition : Record
    {
        /// <summary>Первый уровень персонажа — наименьший возможный; с него открыта обычная атака</summary>
        internal const int FirstLevel = 1;

        private IReadOnlyList<CharacterAbility> _abilities;

        /// <summary>Ключ класса из списка настроек пакета</summary>
        public string ClassKey { get; private set; }

        /// <summary>Состав — служебное свойство для переноса из пресета; содержимое закрыто</summary>
        public CharacterComposition Composition { get; private set; }

        /// <summary>
        /// Все способности персонажа и уровни, с которых они открыты: первая — обычная атака с уровнем 1, дальше
        /// способности пресета в их порядке. Способность, указанная дважды, стоит в списке дважды
        /// </summary>
        public IReadOnlyList<CharacterAbility> Abilities => _abilities ??= CollectAbilities();

        /// <summary>
        /// Расширение по точному типу: наследник отдаётся только по своему типу, пустые элементы пропускаются
        /// </summary>
        /// <typeparam name="T">Тип расширения</typeparam>
        /// <returns>Расширение этого типа; null — его нет, штатно</returns>
        public T GetExtension<T>() where T : CharacterPresetExtension
        {
            foreach (var extension in Composition.Extensions)
                if (extension != null && extension.GetType() == typeof(T))
                    return (T)extension;
            return null;
        }

        /// <summary>Описание не сохраняется</summary>
        public override string GetDataForSave() => null;

        /// <summary>Описание не загружается из сохранения</summary>
        public override void LoadFromSaveData(string data)
        {
        }

        /// <summary>Полный список способностей: обычная атака, затем остальные</summary>
        private IReadOnlyList<CharacterAbility> CollectAbilities()
        {
            var abilities = new List<CharacterAbility>(Composition.ExtraAbilities.Count + 1)
            {
                new(Composition.BasicAttack, FirstLevel)
            };
            abilities.AddRange(Composition.ExtraAbilities);
            return abilities.AsReadOnly();
        }
    }
}
