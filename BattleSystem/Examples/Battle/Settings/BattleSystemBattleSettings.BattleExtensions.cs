using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Model;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Расширения модели боя в настройках боя: какие модели механик есть у каждого боя.
    /// </summary>
    /// <remarks>
    /// Список задаёт только состав. Значения приходят в составе боя, а без них — из конструктора модели. Новый элемент
    /// делает прежние сохранения с боем незагружаемыми: его модели в них нет.
    /// </remarks>
    public sealed partial class BattleSystemBattleSettings
    {
        [SerializeReference,
         Tooltip("Модели механик, которые есть у каждого боя; без повторов типа. Значения передаёт тот, кто запускает " +
                 "бой, иначе они из класса модели. После добавления элемента прежние сохранения с боем не загрузятся.")]
        private List<IBattleExtension> battleExtensions = new();

        /// <summary>
        /// Список расширений модели боя; задаёт состав. Элементы — образцы типов, не модели боя; пустой элемент — ошибка
        /// настройки
        /// </summary>
        public IReadOnlyList<IBattleExtension> BattleExtensions => battleExtensions;

        /// <summary>
        /// Список расширений модели боя допустим: нет пустых элементов (в том числе потерянного типа) и повторов точного
        /// типа — общее правило загрузки и самопроверки
        /// </summary>
        internal bool HasValidBattleExtensions() => HasValidTypes(battleExtensions);
    }
}
