using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Сохраняемое состояние одной черты пешки: id пресета, id экземпляра, статус («действует» или «отключён») и значения
    /// полей ключ → значение (×100). Владельца нет — снимок лежит в сейве своей пешки; порядок черт — порядок списка
    /// снимков. Где и как хранить список — решает владелец сохранения.
    /// </summary>
    /// <remarks>
    /// Имя типа, пространство имён и имена свойств — формат сейва: сериализатор пишет полное имя типа и ищет свойства по
    /// имени — не переименовывать и не переносить. Создаёт снимок хранитель; после создания он не меняется: сеттеры
    /// закрыты и нужны только сериализатору. Конструктор без параметров — для сериализатора. Загруженный снимок не
    /// проверен: значений может не быть, статус и id — любые; проверяет их хранитель при восстановлении, как и правила
    /// пропуска пресета, лишних и недостающих ключей.
    /// </remarks>
    [POCO]
    public sealed class TraitSnapshot
    {
        /// <summary>Пустой снимок — для сериализатора</summary>
        public TraitSnapshot()
        {
        }

        /// <summary>Статус, который сохраняется в снимок: «действует» или «отключён» (призрак — нет)</summary>
        /// <param name="status">Статус носителя</param>
        internal static bool IsSavable(CarrierStatus status) =>
            status is CarrierStatus.Active or CarrierStatus.Disabled;

        /// <summary>Снимок черты</summary>
        /// <param name="presetId">Id пресета черты</param>
        /// <param name="instanceId">Id экземпляра черты</param>
        /// <param name="status">Статус: «действует» или «отключён»</param>
        /// <param name="values">Значения полей ключ → значение ×100; копируются</param>
        /// <exception cref="ArgumentException">Статус не «действует» и не «отключён»</exception>
        /// <exception cref="ArgumentNullException">Нет значений</exception>
        internal TraitSnapshot(string presetId, string instanceId, CarrierStatus status,
            IReadOnlyDictionary<string, long> values)
        {
            if (!IsSavable(status))
                throw new ArgumentException($"Снимок черты в статусе «{status}»: только «действует» или «отключён».",
                    nameof(status));
            if (values == null)
                throw new ArgumentNullException(nameof(values));

            PresetId = presetId;
            InstanceId = instanceId;
            Status = status;
            ValuesData = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var pair in values)
                ValuesData.Add(pair.Key, pair.Value);
        }

        /// <summary>Id пресета черты в Database</summary>
        public string PresetId { get; private set; }

        /// <summary>Id экземпляра черты</summary>
        public string InstanceId { get; private set; }

        /// <summary>Статус черты в наборе пешки на момент снимка</summary>
        public CarrierStatus Status { get; private set; }

        /// <summary>
        /// Значения полей ключ → значение ×100 — обёртка только для чтения; у загруженного снимка без значений — null
        /// </summary>
        public IReadOnlyDictionary<string, long> Values =>
            ValuesData == null ? null : new ReadOnlyDictionary<string, long>(ValuesData);

        /// <summary>Значения полей — хранилище для сериализатора</summary>
        [IsPOCO]
        private Dictionary<string, long> ValuesData { get; set; }
    }
}
