using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.ImpactRules.Logics
{
    /// <summary>
    /// Вход логики в фазе капсул: источник кадра, цель, метаданные и готовая подпись записи (исполнитель + вид) для
    /// записи в накопители. Создаёт капсула пешки на один вызов; не хранится.
    /// </summary>
    public readonly struct CapsuleContext
    {
        internal CapsuleContext(BasePawn source, BasePawn target, CallMetadata metadata, object signature)
        {
            Source = source;
            Target = target;
            Metadata = metadata;
            Signature = signature;
        }

        /// <summary>Источник кадра</summary>
        public BasePawn Source { get; }

        /// <summary>Цель</summary>
        public BasePawn Target { get; }

        /// <summary>Метаданные запроса</summary>
        public CallMetadata Metadata { get; }

        /// <summary>Подпись записи в накопители (упакованная <see cref="Model.Signature"/>)</summary>
        public object Signature { get; }

        /// <summary>Ссылка на корень кадра: метаданные корня, статус, событие завершения</summary>
        public RootView Root => Metadata.Root;
    }
}
