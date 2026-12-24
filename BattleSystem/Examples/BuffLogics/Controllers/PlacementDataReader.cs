using System;
using Vortex.BattleSystem.Examples.LogicBase.Model;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Controllers
{
    /// <summary>
    /// Чтение данных, с которыми поставлен кадр: у кадра наложения — данные баффа, у кадра «остаток баффа» — что сделать
    /// с остатком. Непригодные данные — исключение; как применить пригодные, решает вызывающий.
    /// </summary>
    internal static class PlacementDataReader
    {
        /// <summary>Данные баффа из кадра наложения — для логик, которым нужна сила из способности</summary>
        /// <param name="metadata">Метаданные кадра наложения</param>
        /// <param name="buff">Накладываемый бафф — для текста отказа</param>
        /// <returns>Данные с силой больше 0</returns>
        /// <exception cref="InvalidOperationException">Данных нет, они другого типа, или сила не больше 0</exception>
        internal static BuffData GetBuffData(CallMetadata metadata, TraitInstance buff)
        {
            var data = Get<BuffData>(metadata, buff);
            if (data.Strength <= 0)
                throw new InvalidOperationException(
                    $"{buff}: сила из способности — {data.Strength}, а нужна больше 0. Направление задаёт логика действия.");
            return data;
        }

        /// <summary>Данные, с которыми поставлен кадр</summary>
        /// <typeparam name="T">Тип данных</typeparam>
        /// <param name="metadata">Метаданные кадра</param>
        /// <param name="buff">Бафф, которому нужны данные, — для текста отказа</param>
        /// <exception cref="InvalidOperationException">Данных нет, или они другого типа</exception>
        internal static T Get<T>(CallMetadata metadata, TraitInstance buff) where T : class
        {
            var record = FindRecord(metadata) ?? throw new InvalidOperationException(
                $"{buff}: кадр «{metadata.CallKind}» поставлен без данных, а нужны {typeof(T).Name}.");
            return record.Content as T ?? throw new InvalidOperationException(
                $"{buff}: в данных кадра «{metadata.CallKind}» — {record.Content?.GetType().Name ?? "пусто"}, " +
                $"а нужны {typeof(T).Name}.");
        }

        private static JournalRecord FindRecord(CallMetadata metadata)
        {
            foreach (var record in metadata.Journal)
            foreach (var tag in record.Tags)
                if (string.Equals(tag, JournalTags.PlacementData, StringComparison.Ordinal))
                    return record;
            return null;
        }
    }
}
