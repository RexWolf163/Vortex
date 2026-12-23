using System;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Данные корня снятия черты: ключ причины и данные вызывающего. Исполнитель передаёт их данными исполнителя корня
    /// снятия всегда, даже без причины, — поэтому в журнале корневого кадра снятия всегда есть запись «данные
    /// постановщика»; кадр эффектов снятия читает её через ссылку на корень. Смысл причин задаёт конкретика.
    /// </summary>
    public sealed class RemovalData
    {
        /// <summary>Данные корня снятия; создаёт только исполнитель</summary>
        /// <param name="reasonKey">Ключ причины — непрозрачный; null — без причины</param>
        /// <param name="callerData">Данные вызывающего; непрозрачны, могут отсутствовать</param>
        /// <exception cref="ArgumentException">Ключ причины — пустая строка</exception>
        internal RemovalData(string reasonKey, object callerData)
        {
            if (!IsValidReasonKey(reasonKey))
                throw new ArgumentException("Ключ причины снятия — пустая строка.", nameof(reasonKey));
            ReasonKey = reasonKey;
            CallerData = callerData;
        }

        /// <summary>Ключ причины снятия допустим: null (без причины) или непустая строка</summary>
        /// <param name="reasonKey">Ключ причины</param>
        internal static bool IsValidReasonKey(string reasonKey) => reasonKey is not { Length: 0 };

        /// <summary>Ключ причины снятия; null — без причины</summary>
        public string ReasonKey { get; }

        /// <summary>Данные вызывающего; непрозрачны</summary>
        public object CallerData { get; }
    }
}
