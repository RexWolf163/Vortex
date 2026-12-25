using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Хаб состояния UI боя: связывает представления из разных префабов (в т.ч. догружаемых), не ссылаясь друг на друга.
    /// <list type="bullet">
    /// <item>Только состояние представления (видимость, паузы, анимации); данные боя — в шине боя
    /// (<see cref="BattleBus"/>).</item>
    /// <item>Реактивы закрыты ключом хаба: меняются только его сеттерами, читатели лишь подписываются.</item>
    /// <item>Сброс: при старте (<c>SubsystemRegistration</c> — и без перезагрузки домена реактивы пересоздаются, подписки
    /// прошлого запуска не переживают его); писатель сбрасывает своё состояние при выключении и пересборке.</item>
    /// <item>Сбросить состояние может только его последний писатель: устаревшее представление (выключилось уже после
    /// того, как новое записало состояние) его не затрёт.</item>
    /// </list>
    /// </summary>
    public static class BattleUiHub
    {
        private static readonly object Key = new();

        /// <summary>
        /// Последний писатель <see cref="PlayerTurnUiActive"/>; сбросить состояние может только он
        /// </summary>
        private static object _playerTurnUiWriter;

        /// <summary>
        /// UI хода игрока активен: ходит боец игрока, его пешка стоит в Slot 1, паузы и скрытие прошли.
        /// Пишет сторона игрока на поле (<see cref="BattleFieldPlayerView"/>)
        /// </summary>
        public static BoolData PlayerTurnUiActive { get; private set; } = new(false, Key);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            PlayerTurnUiActive = new BoolData(false, Key);
            _playerTurnUiWriter = null;
        }

        /// <summary>
        /// Записать активность UI хода игрока; <paramref name="writer"/> становится её владельцем
        /// </summary>
        internal static void SetPlayerTurnUiActive(object writer, bool active)
        {
            _playerTurnUiWriter = writer;
            PlayerTurnUiActive.Set(active, Key);
        }

        /// <summary>
        /// Сбросить активность UI хода игрока — если <paramref name="writer"/> её последний писатель
        /// (выключение, пересборка). Иначе — ничего: состояние уже принадлежит другому представлению
        /// </summary>
        internal static void ReleasePlayerTurnUi(object writer)
        {
            if (writer != _playerTurnUiWriter)
                return;
            _playerTurnUiWriter = null;
            PlayerTurnUiActive.Set(false, Key);
        }
    }
}
