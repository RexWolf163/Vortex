using System.Collections.Generic;

namespace Vortex.Core.ImpactWaveSystem.Abstractions
{
    /// <summary>
    /// Ответ участника на кадр: правка уже накопленного (ненулевых накопителей) и/или запросы новых кадров.
    /// </summary>
    /// <remarks>
    /// <list type="number">
    /// <item>Реакции всех участников кадра вызываются одним списком по приоритету: больше — раньше; отрицательные значения допустимы, 0 — нейтральное. При равенстве — сначала реакции источника, затем целей в порядке списка кадра, затем порядок в списке участника.</item>
    /// <item><see cref="Priority"/> и <see cref="Signature"/> неизменны в пределах кадра.</item>
    /// <item>Реакция работает только с моделями, которые передал кадр; приведение своей модели к интерфейсу участника ради создания запроса допустимо, обращение к его полям и реакциям — нет.</item>
    /// <item>Исключение внутри реакции оркестратор не перехватывает.</item>
    /// </list>
    /// </remarks>
    public interface IImpactReaction
    {
        /// <summary>Приоритет: больше — раньше.</summary>
        int Priority { get; }

        /// <summary>
        /// Подпись автора: запрос реакции, подпись которой уже есть в цепочке ветки, не исполняется.
        /// Сравнивается через <see cref="object.Equals(object, object)"/>.
        /// </summary>
        object Signature { get; }

        /// <summary>Выполняет реакцию.</summary>
        /// <param name="source">Источник кадра — модель потребителя.</param>
        /// <param name="targets">Цели кадра — модели потребителя.</param>
        /// <param name="metadata">Метаданные кадра, непрозрачные для оркестратора.</param>
        /// <param name="requests">Сборщик запросов на новые кадры; действителен только во время вызова.</param>
        void Invoke(object source, IReadOnlyList<object> targets, object metadata, IImpactRequestCollector requests);
    }
}
