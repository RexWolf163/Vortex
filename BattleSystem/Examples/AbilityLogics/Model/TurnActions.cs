namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Действия пешки за её прошлый ход — данные кадра «восстановление маны». Снимок счётчиков
    /// <see cref="TurnActionCounters"/>: к этому кадру сами счётчики уже обнулены.
    /// </summary>
    internal sealed class TurnActions
    {
        /// <summary>Снимок</summary>
        /// <param name="attacks">Применений обычной атаки</param>
        /// <param name="skills">Применений прочих способностей</param>
        internal TurnActions(int attacks, int skills)
        {
            Attacks = attacks;
            Skills = skills;
        }

        /// <summary>Применений обычной атаки</summary>
        internal int Attacks { get; }

        /// <summary>Применений прочих способностей</summary>
        internal int Skills { get; }

        /// <summary>Числа — для журнала боя</summary>
        public override string ToString() => $"за прошлый ход: атак — {Attacks}, умений — {Skills}";
    }
}
