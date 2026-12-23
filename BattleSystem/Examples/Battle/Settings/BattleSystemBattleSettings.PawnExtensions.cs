using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Расширения пешки в настройках боя: какие модели механик получает каждая пешка.
    /// </summary>
    /// <remarks>
    /// Список задаёт только состав: значения моделей — из их конструкторов. Бой передаёт список в Pawn и содержимое не
    /// толкует. Новый элемент делает прежние сохранения с боем незагружаемыми: его модели в них нет.
    /// </remarks>
    public sealed partial class BattleSystemBattleSettings
    {
        [SerializeReference,
         Tooltip("Модели механик, которые получает каждая пешка боя; без повторов типа. Стартовые значения — в классе " +
                 "модели. После добавления элемента прежние сохранения с боем не загрузятся.")]
        private List<IPawnExtension> pawnExtensions = new();

        /// <summary>
        /// Список расширений пешки — вход создания пешек; задаёт состав. Элементы — образцы типов, не модели пешек;
        /// пустой элемент — ошибка настройки. Модель самой пешки — у пешки
        /// </summary>
        public IReadOnlyList<IPawnExtension> PawnExtensions => pawnExtensions;

        /// <summary>
        /// Список расширений пешки допустим: нет пустых элементов (в том числе потерянного типа) и повторов точного
        /// типа — общее правило загрузки и самопроверки
        /// </summary>
        internal bool HasValidPawnExtensions() => HasValidTypes(pawnExtensions);
    }
}
