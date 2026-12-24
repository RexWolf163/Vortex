using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Состав боя — вход старта из данных: участники стороны 0 (игрока) и стороны 1 (противника) по порядку и
    /// заполненные расширения модели боя. Списки копируются: процесс загрузки читает состав несколько кадров. Проверок
    /// здесь нет: незаданные стороны и участников, предел их числа и расширения проверяет старт, а участника с
    /// повтором guid пропускает загрузка. Пустая сторона допустима: бой с ней сразу заканчивается. После старта состав
    /// не хранится.
    /// </summary>
    public sealed class BattleSetup
    {
        /// <summary>Состав боя; списки копируются, отсутствие стороны сохраняется как отсутствие</summary>
        /// <param name="side0">Участники стороны игрока по порядку</param>
        /// <param name="side1">Участники стороны противника по порядку</param>
        /// <param name="extensions">
        /// Заполненные расширения модели боя, тип каждого — из списка в настройках боя; непереданные бой создаст сам со
        /// значениями конструктора
        /// </param>
        public BattleSetup(IReadOnlyList<IBattleParticipant> side0, IReadOnlyList<IBattleParticipant> side1,
            IReadOnlyList<IBattleExtension> extensions = null)
        {
            Side0 = Copy(side0);
            Side1 = Copy(side1);
            Extensions = Copy(extensions) ?? new IBattleExtension[0];
        }

        /// <summary>Заполненные расширения модели боя — копия списка только для чтения; не переданы — пусто</summary>
        public IReadOnlyList<IBattleExtension> Extensions { get; }

        /// <summary>Участники стороны игрока по порядку — копия только для чтения; null — список не передан</summary>
        public IReadOnlyList<IBattleParticipant> Side0 { get; }

        /// <summary>
        /// Участники стороны противника по порядку — копия только для чтения; null — список не передан
        /// </summary>
        public IReadOnlyList<IBattleParticipant> Side1 { get; }

        private static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> source)
        {
            if (source == null)
                return null;
            var copy = new T[source.Count];
            for (var i = 0; i < copy.Length; i++)
                copy[i] = source[i];
            return Array.AsReadOnly(copy);
        }
    }
}
