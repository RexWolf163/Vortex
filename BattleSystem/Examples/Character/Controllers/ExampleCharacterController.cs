using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Character.Settings;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.BattleSystem.Examples.Character.Controllers
{
    /// <summary>
    /// Операции над персонажем: создать, сменить уровень, восстановить после загрузки, узнать значение характеристики и
    /// открытые способности. Уровень персонажа пишут только они — под ключом владельца.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Неверный вход (уровень, guid описания) — ошибка в лог и отказ. Нарушение контракта (персонаж не
    /// восстановлен, неизвестный ключ, негодные настройки или ответ формулы) — исключение.</item>
    /// <item>Создание и восстановление ищут описание в Database: база должна быть загружена. Поиск перебирает записи —
    /// не для вызова каждый кадр.</item>
    /// </list>
    /// </remarks>
    public static class ExampleCharacterController
    {
        /// <summary>Наименьший уровень персонажа</summary>
        internal const int MinLevel = ExampleCharacterDefinition.FirstLevel;

        /// <summary>Ключ замка уровня; наружу не отдаётся</summary>
        private static readonly object Key = new();

        /// <summary>Новый персонаж со своим Id</summary>
        /// <param name="definitionGuid">Guid описания персонажа в Database</param>
        /// <param name="level">Уровень, не меньше 1</param>
        /// <returns><c>null</c> — уровень меньше 1 или описания нет; причина в логе</returns>
        public static ExampleCharacter Create(string definitionGuid, int level)
        {
            if (level < MinLevel)
            {
                CharacterTools.Error(
                    $"Персонаж с описанием «{definitionGuid}» не создан: уровень {level} меньше {MinLevel}.");
                return null;
            }

            var definition = FindDefinition(definitionGuid);
            if (definition == null)
            {
                CharacterTools.Error($"Персонаж не создан: описания «{definitionGuid}» в Database нет.");
                return null;
            }

            return new ExampleCharacter(Crypto.GetNewGuid(), definition, new IntData(level, Key));
        }

        /// <summary>Задать уровень; понизить можно, верхнего предела нет</summary>
        /// <param name="character">Персонаж</param>
        /// <param name="level">Новый уровень, не меньше 1</param>
        /// <returns>false — уровень меньше 1: причина в логе, прежний уровень остался. Тот же уровень — true без
        /// оповещения</returns>
        /// <remarks>
        /// Подписчики уровня вызываются до возврата, уже после записи. Уровень можно сменить и из подписчика, но
        /// остальные подписчики после этого получат аргументом и прежнее число: текущий уровень читают у персонажа, а
        /// не из аргумента. Два подписчика, которые ставят разные уровни, зациклят вызов до падения игры. Исключение
        /// подписчика выходит отсюда; уровень остаётся новым.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Персонаж загружен, но не восстановлен</exception>
        public static bool SetLevel(this ExampleCharacter character, int level)
        {
            // Обращение к описанию — первым: до восстановления уровень не заперт
            var definition = character.Definition;
            if (level < MinLevel)
            {
                CharacterTools.Error($"Персонаж {definition.Name} ({character.Id}): уровень {level} меньше " +
                                     $"{MinLevel}, остаётся {character.Level.Value}.");
                return false;
            }

            character.Level.Set(level, Key);
            return true;
        }

        /// <summary>Сделать загруженного персонажа пригодным: найти описание и запереть уровень</summary>
        /// <param name="character">Загруженный персонаж</param>
        /// <returns>false — описания в Database нет: причина в логе, персонаж остался непригодным</returns>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Уровень из сохранения не проверяется, подписчиков уровня восстановление не оповещает: после загрузки
        /// уровень перечитывают.</item>
        /// <item>Загружать лучше в новый объект. У персонажа, обновлённого загрузкой на месте, и при повторном вызове
        /// уровень уже заперт: восстановление пройдёт, но реактивное значение напишет в лог ошибку о занятом
        /// владельце.</item>
        /// </list>
        /// </remarks>
        public static bool Restore(this ExampleCharacter character)
        {
            var definition = FindDefinition(character.DefinitionGuid);
            if (definition == null)
            {
                CharacterTools.Error($"Персонаж {character.Id} не восстановлен: описания " +
                                     $"«{character.DefinitionGuid}» в Database нет.");
                return false;
            }

            // Описание — последним: с ним персонаж становится пригодным
            character.Level.SetOwner(Key);
            character.Definition = definition;
            return true;
        }

        /// <summary>Значение характеристики на текущем уровне; считается при каждом вызове</summary>
        /// <param name="character">Персонаж</param>
        /// <param name="key">Ключ Vocabulary: максимумы здоровья и маны, атака, сила способностей, удача,
        /// скорость</param>
        /// <returns>Значение ×100; у здоровья — уже с коэффициентом здоровья из настроек</returns>
        /// <exception cref="ArgumentException">Ключ не из шести характеристик</exception>
        /// <exception cref="InvalidOperationException">Персонаж не восстановлен; нет ассета настроек или он негоден;
        /// ответ формулы меньше допустимого</exception>
        /// <exception cref="OverflowException">Значение не уместилось в число</exception>
        public static long GetCharacteristic(this ExampleCharacter character, string key)
        {
            var definition = character.Definition;
            return GetCharacteristic(definition, key, character.Level.Value, CharacterSettingsController.Get());
        }

        /// <summary>
        /// Значение характеристики описания на уровне — общее правило для игры и показа в редакторе; исключения — как у
        /// операции персонажа
        /// </summary>
        /// <param name="definition">Описание персонажа</param>
        /// <param name="key">Ключ характеристики</param>
        /// <param name="level">Уровень, не меньше 1</param>
        /// <param name="settings">Настройки с формулой роста и коэффициентом здоровья</param>
        /// <returns>Значение ×100</returns>
        internal static long GetCharacteristic(ExampleCharacterDefinition definition, string key, int level,
            BattleSystemCharacterSettings settings) =>
            CharacterGrowthController.Calculate(GetGrowth(definition, key), key, level, settings.GrowthFormula,
                key == ExampleParameterKeys.HpMax ? settings.HealthCoefficient : 1, definition.Name);

        /// <summary>Способности, открытые на текущем уровне</summary>
        /// <param name="character">Персонаж</param>
        /// <returns>Guid описаний способностей в порядке описания: первая — обычная атака; указанная дважды стоит
        /// дважды. Каждый вызов собирает новый список: его держат у себя и перечитывают при смене уровня</returns>
        /// <exception cref="InvalidOperationException">Персонаж не восстановлен</exception>
        public static IReadOnlyList<string> GetOpenAbilities(this ExampleCharacter character) =>
            GetOpenAbilities(character.Definition, character.Level.Value);

        /// <summary>Способности описания, открытые на уровне, — общее правило для игры и показа в редакторе</summary>
        /// <param name="definition">Описание персонажа</param>
        /// <param name="level">Уровень</param>
        internal static IReadOnlyList<string> GetOpenAbilities(ExampleCharacterDefinition definition, int level)
        {
            var open = new List<string>();
            foreach (var ability in definition.Abilities)
                if (ability.OpenLevel <= level)
                    open.Add(ability.AbilityGuid);
            return open.AsReadOnly();
        }

        /// <summary>Врождённые черты: одни на всех персонажей, от уровня не зависят</summary>
        /// <returns>Guid описаний врождённых черт в порядке настройки; черт нет — пусто</returns>
        /// <exception cref="InvalidOperationException">Нет ассета настроек или формулы роста</exception>
        public static IReadOnlyList<string> GetInnateTraits() => CharacterSettingsController.Get().InnateTraits;

        /// <summary>Баффы, с которыми персонаж начинает бой: одни на всех, от уровня не зависят</summary>
        /// <returns>Guid описаний баффов в порядке настройки; баффов нет — пусто</returns>
        /// <exception cref="InvalidOperationException">Нет ассета настроек или формулы роста</exception>
        public static IReadOnlyList<string> GetStartBuffs() => CharacterSettingsController.Get().StartBuffs;

        /// <summary>
        /// Рост характеристики по её ключу; список характеристик для инспектора — в редакторной части пресета, менять
        /// вместе
        /// </summary>
        /// <param name="definition">Описание персонажа</param>
        /// <param name="key">Ключ характеристики</param>
        /// <exception cref="ArgumentException">Ключ не из шести характеристик</exception>
        internal static CharacterGrowth GetGrowth(ExampleCharacterDefinition definition, string key)
        {
            var composition = definition.Composition;
            return key switch
            {
                ExampleParameterKeys.HpMax => composition.Health,
                ExampleParameterKeys.ManaMax => composition.Mana,
                ExampleParameterKeys.Attack => composition.Attack,
                ExampleParameterKeys.Ability => composition.AbilityPower,
                ExampleParameterKeys.Luck => composition.Luck,
                ExampleParameterKeys.Speed => composition.Speed,
                _ => throw new ArgumentException(
                    $"Персонаж {definition.Name}: «{key}» — не характеристика персонажа.", nameof(key))
            };
        }

        /// <summary>Описание по guid; <c>null</c> — нет, в лог не пишет</summary>
        private static ExampleCharacterDefinition FindDefinition(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return null;
            foreach (var definition in Database.GetRecords<ExampleCharacterDefinition>())
                if (definition.GuidPreset == guid)
                    return definition;
            return null;
        }
    }
}
