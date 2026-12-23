using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Броски боя — состояние случайности идущего боя: текущее зерно и журнал бросков. Создаёт и наполняет логика
    /// броска, бой только хранит. Снаружи открыт журнал: читать и подписываться.
    /// </summary>
    /// <remarks>
    /// Новый объект на каждый запуск боя — подписчик журнала берёт модель заново на каждый бой. Зерно и журнал логика
    /// броска отдаёт запертыми своим ключом: запись мимо неё отклоняется с ошибкой в лог.
    /// </remarks>
    public sealed class RollData
    {
        /// <summary>Броски боя</summary>
        /// <param name="seed">Живое зерно генератора под его замком</param>
        /// <param name="journal">Журнал под замком логики броска; при загрузке — с записями снимка</param>
        public RollData(IntData seed, ListData<RollRecord> journal)
        {
            Seed = seed;
            Journal = journal;
        }

        /// <summary>Текущее зерно; читает только снимок боя</summary>
        internal IntData Seed { get; }

        /// <summary>Журнал бросков боя по порядку; запись появляется после завершения броска</summary>
        public ListData<RollRecord> Journal { get; }
    }
}
