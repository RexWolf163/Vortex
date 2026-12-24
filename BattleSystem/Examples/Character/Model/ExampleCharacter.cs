using System;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.BattleSystem.Examples.Character.Model
{
    /// <summary>
    /// Персонаж: свой Id, guid описания и текущий уровень — это всё, что сохраняется. Ссылка на само описание живёт
    /// только в памяти. Характеристики и открытые способности персонаж не хранит: их считают от текущего уровня.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Имя типа, пространство имён, сборка и имена <see cref="Id"/>, <see cref="DefinitionGuid"/>,
    /// <see cref="Level"/> — формат сохранения: не переименовывать и не переносить.</item>
    /// <item>Загруженный персонаж пригоден только после восстановления. До него <see cref="Definition"/> отказывает
    /// исключением, а уровень ещё не закрыт от чужой записи.</item>
    /// <item>Пишут в персонажа только контроллер пакета и загрузка: она заполняет сохраняемые поля сама, без проверок и
    /// оповещения.</item>
    /// </list>
    /// </remarks>
    [POCO]
    public sealed class ExampleCharacter
    {
        private string _definitionGuid;

        private ExampleCharacterDefinition _definition;

        /// <summary>Пустой персонаж — только для сериализатора; уровня у него нет до загрузки данных</summary>
        public ExampleCharacter()
        {
        }

        /// <summary>Новый персонаж</summary>
        /// <param name="id">Свой Id, непустой</param>
        /// <param name="definition">Описание; его guid персонаж запоминает для сохранения</param>
        /// <param name="level">Уровень, уже закрытый ключом контроллера</param>
        internal ExampleCharacter(string id, ExampleCharacterDefinition definition, IntData level)
        {
            Id = id;
            Level = level;
            // Ссылка — после guid: его запись её сбрасывает
            DefinitionGuid = definition.GuidPreset;
            _definition = definition;
        }

        /// <summary>Какой это персонаж; не меняется</summary>
        public string Id { get; private set; }

        /// <summary>
        /// Guid описания — для сохранения и поиска описания при восстановлении. Запись сбрасывает ссылку на описание:
        /// загрузка может обновить живого персонажа на месте, и прежнее описание стало бы чужим
        /// </summary>
        [IsPOCO]
        internal string DefinitionGuid
        {
            get => _definitionGuid;
            private set
            {
                _definitionGuid = value;
                _definition = null;
            }
        }

        /// <summary>
        /// Текущий уровень. Операции пакета держат его не меньше 1 и оповещают после записи; загрузка пишет его без
        /// проверки и без оповещения
        /// </summary>
        public IntData Level { get; private set; }

        /// <summary>Описание: имя, класс, способности. Не сохраняется</summary>
        /// <exception cref="InvalidOperationException">Персонаж загружен, но не восстановлен</exception>
        [NotPOCO]
        public ExampleCharacterDefinition Definition
        {
            get => _definition ?? throw new InvalidOperationException(
                $"Персонаж {Id} (описание {DefinitionGuid}) не восстановлен после загрузки: восстановите его до " +
                "первого обращения.");
            internal set => _definition = value;
        }
    }
}
