#if UNITY_EDITOR
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Sdk.Choreography.Model
{
    /// <summary>
    /// Редакторная часть цепочки: ссылка на схему-владельца (проставляет схема перед отрисовкой цепочек),
    /// выпадашка точек по словарю без нулевой точки (повторы допустимы), подсветка негодных индексов
    /// и применение карты индексов при правке словаря.
    /// </summary>
    public sealed partial class ChoreographyChain
    {
        private static readonly Color InvalidPointColor = new(1f, 0.35f, 0.35f, 1f);

        /// <summary>Схема-владелец — источник имён точек</summary>
        private ChoreographyScheme _owner;

        /// <summary>Привязка к схеме-владельцу</summary>
        internal void EditorBind(ChoreographyScheme owner) => _owner = owner;

        /// <summary>Пункты выпадашки: «индекс: имя» для точек словаря, кроме нулевой</summary>
        private ValueDropdownList<int> GetPointItems()
        {
            var items = new ValueDropdownList<int>();
            var names = _owner.Points;
            for (var i = ChoreographyScheme.DefaultPointIndex + 1; i < names.Count; i++)
                items.Add($"{i}: {names[i]}", i);
            return items;
        }

        /// <summary>Негодный индекс шага (нулевая точка, −1, за краем словаря) — красным</summary>
        private Color GetPointColor(int index, Color defaultColor) =>
            ChoreographyScheme.IsValidChainPointIndex(points[index], _owner.Points.Count)
                ? defaultColor
                : InvalidPointColor;

        /// <summary>
        /// Применяет карту «старый индекс → новый»: индексы вне области карты (0 и негодные) не меняются
        /// </summary>
        internal void EditorRemap(int[] map)
        {
            for (var i = 0; i < points.Length; i++)
                if (points[i] >= 0 && points[i] < map.Length)
                    points[i] = map[points[i]];
        }
    }
}
#endif
