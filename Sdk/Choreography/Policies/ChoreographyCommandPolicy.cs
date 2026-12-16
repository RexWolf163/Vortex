using System;
using Sirenix.OdinInspector;
using Vortex.Sdk.Choreography.Abstractions;

namespace Vortex.Sdk.Choreography.Policies
{
    /// <summary>
    /// Абстрактная политика команд: принимает сигналы «пришла команда» и «цепочка закончилась»,
    /// описывает свою настройку для подсказки в инспекторе и подписывает себя в инспекторе (по умолчанию — имя типа).
    /// Слот — только поле компонента (<c>[SerializeReference]</c>), не общий ассет: политика хранит состояние прогона.
    /// Наследник из другой сборки переопределяет члены как <c>protected override</c>
    /// (<c>protected internal override</c> там не компилируется) и ставит свой <c>[Serializable]</c>.
    /// </summary>
    /// <remarks>
    /// Хореограф вызывает <see cref="Init"/> один раз в своём <c>Awake</c>; сигналы приходят только после него.
    /// <see cref="Description"/> инспектор читает на каждой перерисовке, в том числе до <see cref="Init"/> и вне
    /// Play Mode, — в нём читать только сериализуемые поля, не <see cref="Start"/> и не <see cref="View"/>.
    /// Политика модель только читает (<see cref="View"/>); запуск — только через <see cref="Start"/>.
    /// </remarks>
    [Serializable]
    public abstract class ChoreographyCommandPolicy
    {
        [ShowInInspector, DisplayAsString, PropertyOrder(-100), HideLabel, InfoBox("$Description")]
        private string Label => GetLabel();

        /// <summary>
        /// Запуск цепочки по индексу в схеме: запуск ставится в волну <c>TimeController.Accumulate</c>
        /// (ключ «команда»), не выполняется в момент вызова. На выключенном хореографе запуск отбрасывается с ошибкой
        /// в лог — сигнала «цепочка закончилась» у отброшенного нет. Задан после <see cref="Init"/>.
        /// </summary>
        protected Action<int> Start { get; private set; }

        /// <summary>Прогон хореографа на чтение. Задан после <see cref="Init"/>.</summary>
        protected IChoreographyStateView View { get; private set; }

        /// <summary>
        /// Подключение к хореографу: делегат запуска и вид прогона на чтение.
        /// </summary>
        /// <param name="start">Запуск цепочки по индексу в схеме.</param>
        /// <param name="view">Прогон хореографа на чтение.</param>
        internal void Init(Action<int> start, IChoreographyStateView view)
        {
            Start = start;
            View = view;
        }

        /// <summary>Подпись политики в инспекторе. По умолчанию — имя типа</summary>
        protected virtual string GetLabel() => GetType().Name;

        /// <summary>
        /// Пришла команда.
        /// </summary>
        /// <param name="chainIndex">Индекс цепочки команды в схеме.</param>
        protected internal abstract void OnCommand(int chainIndex);

        /// <summary>
        /// Цепочка закончилась. Приходит до события <c>OnChainEnded</c> хореографа; при останове или выключении
        /// со снятым, ещё не начатым запуском и при запуске цепочки без точек — тоже (<c>true</c>), без события
        /// хореографа. Исключение политики при закрытии цепочки хореограф пишет в лог и продолжает переход; при
        /// останове со снятым запуском и при цепочке без точек оно уходит вызывающему (состояние хореографа уже чистое).
        /// </summary>
        /// <param name="interrupted">true — прервана (новой командой, остановом, выключением); false — дошла до конца.</param>
        protected internal abstract void OnChainEnded(bool interrupted);

        /// <summary>
        /// Описание текущей настройки политики для подсказки в инспекторе. Читается до <see cref="Init"/> —
        /// только сериализуемые поля.
        /// </summary>
        protected internal abstract string Description { get; }
    }
}
