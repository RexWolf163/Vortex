using System;
using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Показанный экземпляр баффа для представления: свой экземпляр (не общий с нейтральной копией), владелец пакета
    /// записи, глубина пакета, признак «изменено» и событие обновления. Только состояние: операции пакета (владелец,
    /// открытие, заливка, закрытие) — итерация 5 (отклонение О-31). Не сохраняется.
    /// </summary>
    /// <remarks>
    /// Своих свойств с сеттером нет, конструктора без параметров нет (отклонение О-32): держатель хранит обёртку
    /// свойством только с геттером или с <c>[NotPOCO]</c> — иначе «десериализация + <c>CopyFrom</c>» подменит живую
    /// обёртку пустой.
    /// </remarks>
    public sealed class BuffInstanceView : IReactiveData
    {
        /// <summary>Ключ владельца пакета записи; до назначения — null</summary>
        internal object Owner;

        /// <summary>Глубина открытых пакетов записи</summary>
        internal int Depth;

        /// <summary>В открытом пакете были изменения</summary>
        internal bool Changed;

        /// <summary>
        /// Обёртка над своим экземпляром
        /// </summary>
        /// <param name="instance">Экземпляр — свой, не общий с нейтральной копией</param>
        /// <exception cref="ArgumentNullException">Экземпляр null</exception>
        public BuffInstanceView(BuffInstance instance) =>
            Instance = instance ?? throw new ArgumentNullException(nameof(instance));

        /// <summary>Показанный экземпляр</summary>
        public BuffInstance Instance { get; }

        /// <summary>Показанное состояние изменилось — по закрытии внешнего пакета записи</summary>
        public event Action OnUpdateData;

        /// <summary>Оповестить подписчиков</summary>
        internal void CallOnUpdateData() => OnUpdateData?.Invoke();
    }
}
