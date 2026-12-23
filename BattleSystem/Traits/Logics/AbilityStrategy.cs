using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Traits.Logics
{
    /// <summary>
    /// Общая база стратегий слота способности: ключ импорта и описание настройки для инспектора. Точки вызова — у
    /// наследников; вызывает их только исполнитель пакета, синхронно.
    /// </summary>
    /// <remarks>
    /// Требования к наследнику — как у логики слота основы: свой <c>[Serializable]</c> и конструктор без параметров;
    /// переименование и перенос — только с <c>[MovedFrom]</c>; без изменяемого состояния — стратегия общая для всех
    /// экземпляров пресета.
    /// </remarks>
    [Serializable, HideReferenceObjectPicker, ClassLabel("$StrategyTitle")]
    public abstract partial class AbilityStrategy
    {
        [SerializeField, Tooltip("Ключ стратегии для импорта баланса. Пусто — стратегия добавлена вручную.")]
        private string key;

        /// <summary>Конструктор наследника</summary>
        protected AbilityStrategy()
        {
        }

        /// <summary>Ключ импорта</summary>
        public string Key => key;

        /// <summary>Описание настройки стратегии для инспектора; читает только сериализуемые поля</summary>
        public abstract string Description { get; }
    }
}
