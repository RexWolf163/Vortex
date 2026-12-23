using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Ассет настроек боя проекта: максимум пешек на стороне, стартовые доли HP и маны, время сторожа простоя и слот
    /// расширений — данных пакетов выше, которые бой отдаёт по типу. Правит разработчик; в игре не меняется.
    /// </summary>
    /// <remarks>
    /// Загружает бой по <see cref="ResourcePath"/>; редактор создаёт ассет сам. Имя типа заморожено: по нему создаётся
    /// и ищется ассет. Правила допустимости полей — статические предикаты, общие для загрузки и самопроверки.
    /// Пересчёт долей в данные рождения — у боя, с округлением вниз. Подсистемы выше дописывают к ассету свои
    /// partial-части с полями и правилами; их проверка подключена к загрузке и самопроверке точками частей.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(BattleSystemBattleSettings), menuName = "Vortex/Settings/Battle Example")]
    public sealed partial class BattleSystemBattleSettings : ScriptableObject, ICoreAsset
    {
        /// <summary>Путь ассета в Resources</summary>
        public const string ResourcePath = "Settings/" + nameof(BattleSystemBattleSettings);

        /// <summary>Максимум пешек на стороне по умолчанию</summary>
        public const int DefaultMaxPawnsPerSide = 3;

        /// <summary>Стартовая доля HP по умолчанию — полный запас</summary>
        public const float DefaultHpShare = 1f;

        /// <summary>Стартовая доля маны по умолчанию — полный запас</summary>
        public const float DefaultManaShare = 1f;

        /// <summary>Время сторожа простоя по умолчанию, с</summary>
        public const float DefaultWatchdogSeconds = 20f;

        [SerializeField, Tooltip("Максимум пешек на стороне; не меньше 1.")]
        private int maxPawnsPerSide = DefaultMaxPawnsPerSide;

        [SerializeField, Range(0f, 1f), Tooltip("Стартовая доля HP от максимума; больше 0 и не больше 1.")]
        private float hpShare = DefaultHpShare;

        [SerializeField, Range(0f, 1f), Tooltip("Стартовая доля маны от максимума; от 0 до 1.")]
        private float manaShare = DefaultManaShare;

        [SerializeField,
         Tooltip("Сколько секунд ImpactWave может быть занят без простоя, прежде чем бой уйдёт в «Отказ».")]
        private float watchdogSeconds = DefaultWatchdogSeconds;

        [SerializeReference]
        private List<BattleConfigExtension> extensions = new();

        /// <summary>Максимум пешек на стороне</summary>
        public int MaxPawnsPerSide => maxPawnsPerSide;

        /// <summary>Стартовая доля HP от максимума</summary>
        public float HpShare => hpShare;

        /// <summary>Стартовая доля маны от максимума</summary>
        public float ManaShare => manaShare;

        /// <summary>Время сторожа простоя, с</summary>
        public float WatchdogSeconds => watchdogSeconds;

        /// <summary>
        /// Расширение по точному типу: пустые элементы пропускаются. T — конкретный тип расширения: наследник отдаётся
        /// только по своему типу, по абстрактному типу ответ всегда null
        /// </summary>
        /// <typeparam name="T">Тип расширения</typeparam>
        /// <returns>Первое расширение этого типа; null — расширения нет, штатно</returns>
        public T GetExtension<T>() where T : BattleConfigExtension
        {
            foreach (var extension in extensions)
                if (IsOfType(extension, typeof(T)))
                    return (T)extension;
            return null;
        }

        /// <summary>
        /// Слот расширений допустим: нет пустых элементов (в том числе потерянного типа) и повторов точного типа —
        /// общее правило загрузки и самопроверки
        /// </summary>
        internal bool HasValidExtensions() => HasValidTypes(extensions);

        /// <summary>Максимум пешек допустим: не меньше 1 — общее правило загрузки и самопроверки</summary>
        /// <param name="value">Максимум</param>
        internal static bool IsValidMaxPawnsPerSide(int value) => value >= 1;

        /// <summary>Доля HP допустима: больше 0 и не больше 1 — общее правило загрузки и самопроверки</summary>
        /// <param name="value">Доля</param>
        internal static bool IsValidHpShare(float value) => value > 0f && value <= 1f;

        /// <summary>Доля маны допустима: от 0 до 1 — общее правило загрузки и самопроверки</summary>
        /// <param name="value">Доля</param>
        internal static bool IsValidManaShare(float value) => value >= 0f && value <= 1f;

        /// <summary>Время сторожа допустимо: больше 0 и конечно — общее правило загрузки и самопроверки</summary>
        /// <param name="value">Время, с</param>
        internal static bool IsValidWatchdogSeconds(float value) => value > 0f && float.IsFinite(value);

        /// <summary>
        /// Проблемы частей подсистем, дописанных к ассету (partial-части из пакетов выше), — общее правило загрузки; у
        /// каждой проблемы — текст для лога
        /// </summary>
        /// <param name="problems">Проблемы — дописывать в конец</param>
        internal void CollectPartProblems(List<string> problems) => ValidateParts(problems);

        /// <summary>
        /// Точка подключения частей подсистем к проверке загрузки: часть дописывает свои проблемы. Реализует ровно
        /// одна часть (состав частей фиксирован); второй части — своя точка запросом на изменение. Без части вызов
        /// убирает компилятор
        /// </summary>
        /// <param name="problems">Проблемы — дописывать в конец</param>
        partial void ValidateParts(List<string> problems);

        /// <summary>
        /// Список моделей по типам допустим: нет пустых элементов (не заданы или тип не найден: класс перенесён без
        /// <c>[MovedFrom]</c>, выключена сборка) и повторов точного типа
        /// </summary>
        /// <param name="items">Список из поля <c>[SerializeReference]</c></param>
        private static bool HasValidTypes<T>(IReadOnlyList<T> items) where T : class
        {
            for (var i = 0; i < items.Count; i++)
                if (items[i] == null || IsRepeatedType(items, i))
                    return false;
            return true;
        }

        /// <summary>Непустой элемент повторяет точный тип одного из предыдущих</summary>
        /// <param name="items">Список из поля <c>[SerializeReference]</c></param>
        /// <param name="index">Номер непустого элемента</param>
        private static bool IsRepeatedType<T>(IReadOnlyList<T> items, int index) where T : class
        {
            var type = items[index].GetType();
            for (var i = 0; i < index; i++)
                if (IsOfType(items[i], type))
                    return true;
            return false;
        }

        private static bool IsOfType(object item, Type type) => item != null && item.GetType() == type;
    }
}
