using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Создание экземпляров черт — новых и восстановленных из снимка. Подключение к пешке и правила
    /// восстановления (пропуск, лишние и недостающие ключи) — у исполнителя и хранителя.
    /// </summary>
    internal static class TraitInstanceController
    {
        /// <summary>Новый экземпляр: новый id, поля со значениями 0 — значения внесёт его корень наложения</summary>
        /// <param name="definition">Описание черты</param>
        /// <param name="owner">Пешка-владелец</param>
        /// <exception cref="ArgumentNullException">Нет описания или владельца</exception>
        internal static TraitInstance CreateNew(TraitDefinition definition, BasePawn owner) =>
            new(NewId(), definition, owner, null);

        /// <summary>Экземпляр из снимка: id из снимка, поля сразу со значениями, которые отобрал хранитель</summary>
        /// <param name="definition">Описание черты</param>
        /// <param name="owner">Пешка-владелец</param>
        /// <param name="id">Id экземпляра из снимка</param>
        /// <param name="values">Значения ×100 по всем ключам объявлений</param>
        /// <exception cref="ArgumentException">Пустой id</exception>
        /// <exception cref="ArgumentNullException">Нет описания или владельца</exception>
        internal static TraitInstance CreateRestored(TraitDefinition definition, BasePawn owner, string id,
            IReadOnlyDictionary<string, long> values) =>
            new(id, definition, owner, values);

        /// <summary>Новый id экземпляра — GUID без разделителей; генератор без состояния</summary>
        private static string NewId() => Guid.NewGuid().ToString("N");
    }
}
