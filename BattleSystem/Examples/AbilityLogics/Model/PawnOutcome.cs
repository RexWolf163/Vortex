using System;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Итог пешки в пробе: насколько изменятся её здоровье и мана и погибнет ли она</summary>
    /// <remarks>
    /// Величины — ×100, как их хранит пешка; меньше 0 — потеря. Строка есть, только если изменилось хотя бы одно: нет
    /// строки — здоровье и мана прежние, но цель проба могла и задеть (удар в щит). Кого выбрали — в целях пробы.
    /// </remarks>
    public sealed class PawnOutcome
    {
        /// <summary>Итог пешки</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="healthChange">Изменение здоровья, ×100</param>
        /// <param name="manaChange">Изменение маны, ×100</param>
        /// <param name="isKilled">Сейчас жива, а в пробе мертва</param>
        /// <exception cref="ArgumentNullException">Нет пешки</exception>
        /// <exception cref="ArgumentException">Ничего не изменилось</exception>
        internal PawnOutcome(ExamplePawn pawn, long healthChange, long manaChange, bool isKilled)
        {
            Pawn = pawn ?? throw new ArgumentNullException(nameof(pawn));
            if (healthChange == 0 && manaChange == 0 && !isKilled)
                throw new ArgumentException($"Итог пробы: у пешки {pawn} ничего не изменилось.", nameof(pawn));
            HealthChange = healthChange;
            ManaChange = manaChange;
            IsKilled = isKilled;
        }

        /// <summary>Пешка</summary>
        public ExamplePawn Pawn { get; }

        /// <summary>
        /// Изменение здоровья, ×100: ровно то, что станет в бою. Удар сверх остатка уводит здоровье ниже 0, поэтому у
        /// погибшей потеря бывает больше, чем здоровья было
        /// </summary>
        public long HealthChange { get; }

        /// <summary>Изменение маны, ×100</summary>
        public long ManaChange { get; }

        /// <summary>Погибнет: сейчас жива, в пробе мертва. У пешки, павшей раньше, — «нет»</summary>
        public bool IsKilled { get; }
    }
}
