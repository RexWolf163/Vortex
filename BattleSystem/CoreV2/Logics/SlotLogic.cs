using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.CoreV2.Model;

namespace Vortex.BattleSystem.CoreV2.Logics
{
    /// <summary>
    /// Шаг поведения в слоте пресета (баффа, способности): стабильный id слота и ключ импорта, объявленные виды
    /// обращения, понимаемые типы источника и целей, описание. Необобщённая база — для хранения слот-списка полем
    /// <c>[SerializeReference]</c>; исполнение — через <see cref="SlotLogic{TState}"/>. Состояния, метаданных и хука
    /// инициализации здесь нет.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Id слота выдаётся при добавлении слота (редактор, импорт) методом редакторной части <c>ResetSlotId</c>, в
    /// инспекторе только для чтения; пустой id ловит перечислитель нарушений пресета-владельца через
    /// <see cref="HasSlotId"/>, повторы — он же (отклонения О-16, О-74). Параметры логики — сериализуемые поля
    /// наследника.
    /// </para>
    /// <para>
    /// Самопроверка (редакторная часть <c>SlotLogic.SelfCheck.cs</c>) — шаблонный метод: невиртуальная проверка
    /// класса (свой <c>[Serializable]</c>, конструктор без параметров) и защищённый хук параметров наследника
    /// (отклонение О-75). Ключи метаданных и виды обращения проверяет пресет-владелец. Требование «без изменяемого
    /// состояния» автоматически не проверяется — только ревью.
    /// </para>
    /// <para>Требования к наследнику:</para>
    /// <list type="bullet">
    ///   <item>класс со своим атрибутом <c>[Serializable]</c> (атрибут не наследуется) и конструктором без параметров
    ///   любой видимости: слот-список хранится полем <c>[SerializeReference]</c>, экземпляр создают выбор в инспекторе
    ///   и сериализация Unity;</item>
    ///   <item>тип хранится в данных по сборке, пространству имён и имени класса: переименование и перенос — только с
    ///   <c>[MovedFrom]</c>;</item>
    ///   <item>пометка <c>[Preserve]</c> — страховка от вырезания кода при сборке под IL2CPP;</item>
    ///   <item>без изменяемого состояния экземпляра: логика общая для всех носителей описания; сериализуемые поля
    ///   настройки во время игры не меняются; хука инициализации (<c>Init</c>) нет;</item>
    ///   <item>наследник в другой сборке переопределяет защищённо-внутренние члены как <c>protected override</c>
    ///   (<c>protected internal override</c> там не компилируется).</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public abstract partial class SlotLogic
    {
        [SerializeField, DisplayAsString]
        private string slotId;

        [SerializeField,
         Tooltip("Ключ логики для импорта баланса: повторный импорт находит слот по нему. Пусто — логика добавлена вручную.")]
        private string key;

        /// <summary>Конструктор наследника</summary>
        protected SlotLogic()
        {
        }

        /// <summary>Стабильный id слота пресета</summary>
        public string SlotId => slotId;

        /// <summary>Id слота задан (непуст) — единое правило рантайма и самопроверки</summary>
        public bool HasSlotId => !string.IsNullOrEmpty(slotId);

        /// <summary>Ключ импорта</summary>
        public string Key => key;

        /// <summary>Виды обращения, на которые отвечает логика</summary>
        public abstract CallKindSet CallKinds { get; }

        /// <summary>
        /// Понимаемый тип источника; null — любой. Сверяется только у видов с внешним источником (применение, update,
        /// срабатывание — <see cref="Controllers.CapsuleMechanism.HasExternalSource"/>): у снятия, опросов, границы
        /// боя, такта и проходов пересчёта источник — носитель или участник
        /// </summary>
        public abstract Type SourceType { get; }

        /// <summary>Понимаемый тип целей; null — любой</summary>
        public abstract Type TargetType { get; }

        /// <summary>Описание настройки логики для инспектора; читает только сериализуемые поля</summary>
        public abstract string Description { get; }
    }
}
