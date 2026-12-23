using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.CombatMath.Model
{
    /// <summary>
    /// Событие с шансом, которое проба не исполнила: с кем, что именно, с каким шансом случилось бы и в каком размере.
    /// Содержимое метки <see cref="ExampleJournalTags.ChanceEvent"/>; создаёт его только <see cref="CombatMathBus"/>.
    /// Чья это логика — в авторе записи журнала.
    /// </summary>
    public sealed class ChanceEvent
    {
        /// <summary>Событие с шансом; вход уже проверен операцией, которая его пишет</summary>
        internal ChanceEvent(ExamplePawn target, string indicator, int chance, string buffId, long? amount)
        {
            Target = target;
            Indicator = indicator;
            Chance = chance;
            BuffId = buffId;
            Amount = amount;
        }

        /// <summary>Цель события</summary>
        public ExamplePawn Target { get; }

        /// <summary>Показатель: что за событие</summary>
        public string Indicator { get; }

        /// <summary>Шанс, целые проценты; больше 0, бывает больше 100 — для показа его ограничивает интерфейс</summary>
        public int Chance { get; }

        /// <summary>Id записи баффа в Database; null — событие не о баффе</summary>
        public string BuffId { get; }

        /// <summary>
        /// Величина, если событие произойдёт; null — величины нет. Единица — у того, кто пишет событие: шанс под тем же
        /// показателем — проценты, а величина может быть здоровьем ×100
        /// </summary>
        public long? Amount { get; }
    }
}
