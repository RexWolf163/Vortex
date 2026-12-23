using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Model;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Слоты поставщика состояния хода и адаптера участника: регистрация один раз за сессию, чтение. Снятия
    /// регистрации нет — оба живут всю сессию; выключение боя слоты не освобождает, только старт следующей сессии.
    /// </summary>
    internal static class BattleSlotsController
    {
        /// <summary>Поставщик состояния хода; null — не зарегистрирован</summary>
        internal static ITurnStateProvider Provider { get; private set; }

        /// <summary>Адаптер участника; null — не зарегистрирован</summary>
        internal static IBattleParticipantAdapter Adapter { get; private set; }

        /// <summary>Регистрация поставщика состояния хода</summary>
        /// <param name="provider">Поставщик</param>
        /// <returns>Зарегистрирован; нет — пустой поставщик или слот уже занят (ошибка в лог)</returns>
        internal static bool RegisterProvider(ITurnStateProvider provider)
        {
            if (provider == null)
                return Refuse("Регистрация пустого поставщика состояния хода.");
            if (Provider != null)
                return Refuse("Поставщик состояния хода уже зарегистрирован в этой сессии.");
            Provider = provider;
            return true;
        }

        /// <summary>Регистрация адаптера участника</summary>
        /// <param name="adapter">Адаптер</param>
        /// <returns>Зарегистрирован; нет — пустой адаптер или слот уже занят (ошибка в лог)</returns>
        internal static bool RegisterAdapter(IBattleParticipantAdapter adapter)
        {
            if (adapter == null)
                return Refuse("Регистрация пустого адаптера участника.");
            if (Adapter != null)
                return Refuse("Адаптер участника уже зарегистрирован в этой сессии.");
            Adapter = adapter;
            return true;
        }

        /// <summary>
        /// Готовы ли слоты к загрузке снимка: в снимке есть состояние хода — нужен поставщик; есть участники (непустой
        /// guid) — нужен адаптер (его отсутствие — ошибка конфигурации)
        /// </summary>
        /// <param name="snapshot">Проверенный снимок</param>
        /// <returns>Текст нарушения; null — слоты готовы</returns>
        internal static string FindLoadProblem(BattleSnapshot snapshot)
        {
            if (snapshot.TurnState != null && Provider == null)
                return "в снимке есть состояние хода, а поставщик хода не зарегистрирован";
            if (Adapter != null)
                return null;
            var entries = snapshot.Entries;
            for (var i = 0; i < entries.Count; i++)
                if (!string.IsNullOrEmpty(entries[i].Guid))
                    return "в снимке есть участники, а адаптер участника не зарегистрирован (ошибка конфигурации)";
            return null;
        }

        private static bool Refuse(string message)
        {
            BattleTools.Error(message);
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            Provider = null;
            Adapter = null;
        }
    }
}
