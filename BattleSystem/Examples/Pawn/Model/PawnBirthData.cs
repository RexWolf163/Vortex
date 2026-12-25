using System;
using System.Collections.Generic;

namespace Vortex.BattleSystem.Examples.Pawn.Model
{
    /// <summary>
    /// Вход рождения боевой пешки в свежем бою: ядро состояния и список описаний черт (GUID) в порядке наложения.
    /// Заполняет вызывающий (адаптер персонажа); создаётся на время рождения и не хранится.
    /// </summary>
    /// <remarks>
    /// Конструктор только копирует данные: пустые и отсутствующие значения сохраняются как есть, отказ на битом входе
    /// решают правила значений при рождении. GUID здесь не разрешаются.
    /// <para>Порядок черт значим: первую способность в списке правила боя образца считают обычной атакой пешки, поэтому
    /// базовую атаку ставят раньше остальных способностей. Пешка этого не проверяет — при другом порядке обычной атакой
    /// молча станет другая способность.</para>
    /// </remarks>
    public sealed class PawnBirthData
    {
        /// <summary>Вход рождения</summary>
        /// <param name="id">Имя пешки</param>
        /// <param name="classKey">Ключ класса; пустой допустим</param>
        /// <param name="level">Уровень, не меньше 1; на значения не влияет — они уже посчитаны</param>
        /// <param name="values">
        /// Значения по ключам карты ×100: у обычных параметров и ограничителей — чистая база, у ресурсов — текущее
        /// </param>
        /// <param name="traits">GUID описаний черт в порядке наложения</param>
        public PawnBirthData(string id, string classKey, int level, IReadOnlyDictionary<string, long> values,
            IReadOnlyList<string> traits)
        {
            Core = new PawnCore(id, classKey, level, values);
            if (traits == null)
                return;

            var copy = new string[traits.Count];
            for (var i = 0; i < copy.Length; i++)
                copy[i] = traits[i];
            Traits = Array.AsReadOnly(copy);
        }

        /// <summary>Ядро состояния</summary>
        public PawnCore Core { get; }

        /// <summary>GUID описаний черт в порядке наложения; не задан — null</summary>
        public IReadOnlyList<string> Traits { get; }
    }
}
