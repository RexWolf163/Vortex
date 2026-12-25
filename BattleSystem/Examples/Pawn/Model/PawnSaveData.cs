using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.Pawn.Model
{
    /// <summary>
    /// Состояние боевой пешки для сохранения боя: ядро (имя, класс, уровень, значения для расчётов — игровые, у ресурса
    /// — текущие), чистые значения обычных параметров и ограничителей, снимки черт в порядке набора и копии расширений.
    /// Вход загрузки и выход снятия состояния. Значений в моменте, стадии и положения здесь нет.
    /// </summary>
    /// <remarks>
    /// Формат сохранения: имена типов, пространство имён, сборка и имена свойств (<c>Core</c>, <c>PureValuesData</c>,
    /// <c>TraitsData</c>, <c>ExtensionsData</c> и свойства ядра), а также типы и свойства самих расширений — не
    /// переименовывать и не переносить. Состояние без <c>ExtensionsData</c> — без расширений. Со значениями создаёт
    /// только снятие состояния Pawn; загруженное состояние не проверено — проверяют его правила Pawn при загрузке,
    /// снимки черт — <c>TraitsBus.Restore</c>.
    /// </remarks>
    [POCO]
    public sealed class PawnSaveData
    {
        /// <summary>Пустое состояние — для сериализатора</summary>
        public PawnSaveData()
        {
        }

        /// <summary>Состояние пешки; значения и снимки копируются, отсутствие сохраняется как отсутствие</summary>
        /// <param name="id">Имя пешки</param>
        /// <param name="classKey">Ключ класса</param>
        /// <param name="level">Уровень</param>
        /// <param name="values">Значения для расчётов по ключам карты ×100</param>
        /// <param name="pureValues">Чистые значения обычных параметров и ограничителей ×100</param>
        /// <param name="traits">Снимки черт в порядке набора</param>
        /// <param name="extensions">Копии расширений — массив переходит состоянию</param>
        internal PawnSaveData(string id, string classKey, int level, IReadOnlyDictionary<string, long> values,
            IReadOnlyDictionary<string, long> pureValues, IReadOnlyList<TraitSnapshot> traits,
            IPawnExtension[] extensions)
        {
            Core = new PawnCore(id, classKey, level, values);
            ExtensionsData = extensions;

            if (pureValues != null)
            {
                PureValuesData = new Dictionary<string, long>(pureValues.Count, StringComparer.Ordinal);
                foreach (var pair in pureValues)
                    PureValuesData.Add(pair.Key, pair.Value);
            }

            if (traits != null)
            {
                TraitsData = new TraitSnapshot[traits.Count];
                for (var i = 0; i < TraitsData.Length; i++)
                    TraitsData[i] = traits[i];
            }
        }

        /// <summary>Ядро состояния</summary>
        public PawnCore Core { get; private set; }

        /// <summary>
        /// Чистые значения обычных параметров и ограничителей ×100 — обёртка только для чтения над хранилищем, строится
        /// при каждом чтении; нет — null
        /// </summary>
        public IReadOnlyDictionary<string, long> PureValues =>
            PureValuesData == null ? null : new ReadOnlyDictionary<string, long>(PureValuesData);

        /// <summary>
        /// Снимки черт в порядке набора — обёртка только для чтения над хранилищем, строится при каждом чтении; нет —
        /// null
        /// </summary>
        public IReadOnlyList<TraitSnapshot> Traits => TraitsData == null ? null : Array.AsReadOnly(TraitsData);

        /// <summary>
        /// Копии расширений — для загрузки; в состоянии их нет — пустой список. Элемент null — тип модели не найден при
        /// чтении сохранения
        /// </summary>
        internal IReadOnlyList<IPawnExtension> Extensions => ExtensionsData ?? new IPawnExtension[0];

        /// <summary>Чистые значения — хранилище для сериализатора</summary>
        [IsPOCO]
        private Dictionary<string, long> PureValuesData { get; set; }

        /// <summary>Снимки черт — хранилище для сериализатора</summary>
        [IsPOCO]
        private TraitSnapshot[] TraitsData { get; set; }

        /// <summary>Копии расширений — хранилище для сериализатора</summary>
        [IsPOCO]
        private IPawnExtension[] ExtensionsData { get; set; }
    }
}
