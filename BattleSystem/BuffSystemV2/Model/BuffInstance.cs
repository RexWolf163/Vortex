using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Наложенный бафф: сохраняемые id, id пресета, сила ×100, «врождённый», «отключён», метаданные; несохраняемые
    /// «действует», клапан снятия и привязка к построенному описанию (капсула, карты ключей, признак «модификаторы вне
    /// боя»). Записи описания экземпляр не называет — только id пресета и внутренний результат построения (отклонение
    /// О-30). Только состояние: листовые правила — итерация 5, исполнение наложения и снятия — итерация 8.
    /// </summary>
    /// <remarks>
    /// Несохраняемые свойства — только геттер над закрытым полем (отклонение О-27). Смена id пресета сбрасывает
    /// привязку к построенному — её заново ставит связывание.
    /// <para>
    /// «Связан» (<see cref="IsBound"/>) — привязка к построенному есть и метаданные связаны с его таблицей имён ключей.
    /// Полусостояния: сеттер сохранения метаданных (<c>Saved</c>) или замена <see cref="Metadata"/> сбрасывают
    /// связывание метаданных при живой привязке; смена <see cref="PresetId"/> сбрасывает привязку при связанных
    /// метаданных. В обоих случаях экземпляр не связан, а связывание правилами баффов достраивает недостающее
    /// (метаданные — по сырью) или падает (метаданные связаны с другой таблицей, привязка к другому описанию).
    /// </para>
    /// </remarks>
    [POCO]
    public sealed class BuffInstance
    {
        private string _presetId;
        private bool _active;
        private RemovalValve _valve;
        private BuiltBuffDefinition _built;

        /// <summary>Пустой экземпляр</summary>
        public BuffInstance()
        {
        }

        /// <summary>Id экземпляра. Сохраняется.</summary>
        public string Id { get; internal set; }

        /// <summary>Id пресета баффа; запись сбрасывает привязку к построенному описанию. Сохраняется.</summary>
        public string PresetId
        {
            get => _presetId;
            internal set
            {
                _presetId = value;
                _built = null;
            }
        }

        /// <summary>Сила ×100. Сохраняется.</summary>
        public int Power { get; internal set; }

        /// <summary>Врождённый бафф. Сохраняется.</summary>
        public bool Innate { get; internal set; }

        /// <summary>Отключён. Сохраняется.</summary>
        public bool Disabled { get; internal set; }

        /// <summary>Метаданные экземпляра. Сохраняются.</summary>
        public BuffMetadata Metadata { get; internal set; } = new BuffMetadata();

        /// <summary>Действует. Не сохраняется.</summary>
        public bool IsActive => _active;

        /// <summary>Клапан снятия. Не сохраняется (отклонение О-13).</summary>
        public RemovalValve Valve => _valve;

        /// <summary>Построенное описание (капсула, карты ключей); до связывания — null. Не сохраняется.</summary>
        internal BuiltBuffDefinition Built => _built;

        /// <summary>
        /// Экземпляр связан: привязан к построенному описанию, и метаданные связаны с его таблицей имён ключей
        /// </summary>
        public bool IsBound => _built != null && Metadata != null && Metadata.IsBound &&
                               ReferenceEquals(Metadata.KeyNames, _built.KeyNames);

        /// <summary>Записать признак «действует»</summary>
        /// <param name="active">Действует</param>
        internal void SetActive(bool active) => _active = active;

        /// <summary>Записать состояние клапана снятия</summary>
        /// <param name="valve">Клапан</param>
        internal void SetValve(RemovalValve valve) => _valve = valve;

        /// <summary>Привязать построенное описание</summary>
        /// <param name="built">Построенное описание</param>
        internal void BindBuilt(BuiltBuffDefinition built) => _built = built;
    }
}
