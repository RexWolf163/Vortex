using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Состав боя — вход старта из данных: участники стороны 0 (игрока) и стороны 1 (противника) по порядку. Списки
    /// копируются: процесс загрузки читает состав несколько кадров. Проверок здесь нет — непустоту, предел числа
    /// участников и повторы guid проверяет старт; после старта состав не хранится.
    /// </summary>
    public sealed class BattleSetup
    {
        /// <summary>Состав боя; списки копируются, отсутствие сохраняется как отсутствие</summary>
        /// <param name="side0">Участники стороны игрока по порядку</param>
        /// <param name="side1">Участники стороны противника по порядку</param>
        public BattleSetup(IReadOnlyList<IBattleParticipant> side0, IReadOnlyList<IBattleParticipant> side1)
        {
            Side0 = Copy(side0);
            Side1 = Copy(side1);
        }

        /// <summary>Участники стороны игрока по порядку — копия только для чтения; null — список не передан</summary>
        public IReadOnlyList<IBattleParticipant> Side0 { get; }

        /// <summary>
        /// Участники стороны противника по порядку — копия только для чтения; null — список не передан
        /// </summary>
        public IReadOnlyList<IBattleParticipant> Side1 { get; }

        private static IReadOnlyList<IBattleParticipant> Copy(IReadOnlyList<IBattleParticipant> source)
        {
            if (source == null)
                return null;
            var copy = new IBattleParticipant[source.Count];
            for (var i = 0; i < copy.Length; i++)
                copy[i] = source[i];
            return Array.AsReadOnly(copy);
        }
    }
}
