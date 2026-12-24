using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Регистрация списка доступных пешек. Список регистрирует владелец расчёта (бой, сцена вне боя); слот один.
    /// Содержимое списка проверяется по снимку при постановке каждого корня, не здесь.
    /// </summary>
    public static class PawnRosterController
    {
        /// <summary>Зарегистрировать список доступных пешек</summary>
        /// <param name="roster">Список доступных пешек</param>
        /// <returns>Зарегистрирован; нет — пустой список или слот занят (ошибка в лог)</returns>
        /// <exception cref="System.InvalidOperationException">
        /// Настройки основы не загружены (нет ассета или предел недопустим): они грузятся здесь, вне кадра
        /// </exception>
        public static bool Register(IPawnRoster roster)
        {
            if (roster == null)
            {
                BattleBaseTools.Error("Регистрация пустого списка доступных пешек.");
                return false;
            }

            if (BaseState.Roster != null)
            {
                BattleBaseTools.Error("Список доступных пешек уже зарегистрирован другим владельцем.");
                return false;
            }

            BattleBaseSettingsController.Get();
            BaseState.Roster = roster;
            return true;
        }

        /// <summary>
        /// Снять регистрацию списка доступных пешек. Признак превью не опускается — это дело владельца расчёта: пока он
        /// поднят, следующие корни превью будут отклонены как команды без списка
        /// </summary>
        /// <param name="roster">Тот же список, что был зарегистрирован</param>
        /// <returns>Снят; нет — зарегистрирован другой список или никакой (ошибка в лог)</returns>
        public static bool Unregister(IPawnRoster roster)
        {
            if (roster == null || !ReferenceEquals(BaseState.Roster, roster))
            {
                BattleBaseTools.Error("Снятие регистрации чужого или незарегистрированного списка доступных пешек.");
                return false;
            }

            BaseState.Roster = null;
            return true;
        }
    }
}
