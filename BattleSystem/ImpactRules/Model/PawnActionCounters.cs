using System;
using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Набор счётчиков пешки в действии — тематические события одной пешки за одно действие: обязательные счётчики основы
    /// и индивидуальные счётчики пешки, каждый — поле ImpactWave. Счётчик — целые события (1 = событие): накопитель —
    /// события текущего кадра, значение — события за действие. Новые поля нулевые (стартовое и текущее — 0, поле
    /// уравновешено); набор живёт, пока идёт действие.
    /// Принадлежность набора — ключ в наборах действия и вхождение в наборы пешки.
    /// </summary>
    internal sealed class PawnActionCounters
    {
        private readonly Dictionary<string, ImpactField> _byKey = new(StringComparer.Ordinal);

        /// <summary>Набор по ключам основы и индивидуальным ключам пешки</summary>
        /// <param name="pawn">Пешка — источник индивидуальных ключей</param>
        internal PawnActionCounters(BasePawn pawn)
        {
            var fields = new List<ImpactField>();
            foreach (var key in BaseCounterKeys.All)
                fields.Add(Add(key));
            foreach (var key in pawn.CounterKeys)
                fields.Add(Add(key));
            Fields = Array.AsReadOnly(fields.ToArray());
        }

        /// <summary>Поля счётчиков — для списка полей пешки</summary>
        internal IReadOnlyList<ImpactField> Fields { get; }

        /// <summary>Поле счётчика по ключу, если есть</summary>
        internal bool TryGet(string key, out ImpactField field) => _byKey.TryGetValue(key, out field);

        private ImpactField Add(string key)
        {
            var field = new ImpactField();
            _byKey.Add(key, field);
            return field;
        }
    }
}
