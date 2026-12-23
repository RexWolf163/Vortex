using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Logics
{
    /// <summary>
    /// Вход логики в фазе реакций: носитель-владелец реакции и его пешка, источник и цели кадра, метаданные и готовая
    /// подпись реакции (носитель + реакция). Сборщик запросов ImpactWave доступен только помощнику основы: дочерний кадр
    /// логика просит через него, с дописанной подписью. Создаёт обёртка реакции на один вызов; не хранится: дочерний
    /// кадр по сохранённому входу отклоняется.
    /// </summary>
    public readonly struct ReactionContext
    {
        internal ReactionContext(ILogicCarrier owner, BasePawn ownerPawn, BasePawn source, IReadOnlyList<object> targets,
            CallMetadata metadata, object signature, IImpactRequestCollector requests)
        {
            Owner = owner;
            OwnerPawn = ownerPawn;
            Source = source;
            Targets = targets;
            Metadata = metadata;
            Signature = signature;
            Requests = requests;
        }

        /// <summary>Носитель-владелец реакции</summary>
        public ILogicCarrier Owner { get; }

        /// <summary>Пешка носителя-владельца</summary>
        public BasePawn OwnerPawn { get; }

        /// <summary>Источник кадра</summary>
        public BasePawn Source { get; }

        /// <summary>Цели кадра — модели, как их передал оркестратор</summary>
        public IReadOnlyList<object> Targets { get; }

        /// <summary>Метаданные кадра</summary>
        public CallMetadata Metadata { get; }

        /// <summary>Подпись реакции (упакованная <see cref="Model.Signature"/>)</summary>
        public object Signature { get; }

        /// <summary>Ссылка на корень кадра: метаданные корня, статус, событие завершения</summary>
        public RootView Root => Metadata.Root;

        /// <summary>Сборщик запросов кадра — только для помощника основы</summary>
        internal IImpactRequestCollector Requests { get; }
    }
}
