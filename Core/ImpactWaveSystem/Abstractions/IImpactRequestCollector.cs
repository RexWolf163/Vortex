using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.Core.ImpactWaveSystem.Abstractions
{
    /// <summary>Приём запросов на новые кадры от реакции на время её действия.</summary>
    public interface IImpactRequestCollector
    {
        /// <summary>Добавляет запрос на новый кадр.</summary>
        /// <param name="request">Запрос.</param>
        /// <remarks>
        /// <list type="number">
        /// <item>Источник и цели запроса должны быть участниками корня, цели — не пусты; иначе ошибка в лог, запрос отклоняется.</item>
        /// <item>Список целей копируется при добавлении: реакция может переиспользовать свой список.</item>
        /// <item>Вызов после возврата из реакции — ошибка в лог, запрос отклоняется.</item>
        /// </list>
        /// </remarks>
        void Add(ImpactRequest request);
    }
}
