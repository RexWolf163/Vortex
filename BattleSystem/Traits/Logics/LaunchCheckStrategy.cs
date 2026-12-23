using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Logics
{
    /// <summary>
    /// Стратегия проверки запуска способности: по чтению способности, кандидатам в цели и данным спрашивающего — ответ
    /// «нет» с причиной или «да» с допустимыми целями. Выбор целей и отклонение запуска — у исполнителя.
    /// </summary>
    /// <remarks>
    /// Держатель — пресет способности; исполнитель — исполнитель пакета, синхронно: при запросе проверки и при приёме
    /// запуска. Ответ зависит только от входа. Стратегия только читает: команды пешек, запись в их параметры и в поля
    /// черты запрещены. Запрос проверки другой способности из стратегии разрешён; запрос проверки этой же способности —
    /// прямо или взаимно через другие способности — исключение: иначе была бы бесконечная рекурсия.
    /// </remarks>
    [Serializable]
    public abstract class LaunchCheckStrategy : AbilityStrategy
    {
        /// <summary>Проверить запуск</summary>
        /// <param name="ability">Способность (только чтение); владелец — <see cref="TraitInstance.Owner"/></param>
        /// <param name="candidates">Кандидаты в цели от спрашивающего</param>
        /// <param name="callerData">Данные спрашивающего; непрозрачны</param>
        /// <returns>Ответ; допустимые цели — подмножество кандидатов. Незаданный ответ — ошибка контракта</returns>
        protected internal abstract LaunchCheckAnswer Check(TraitInstance ability, IReadOnlyList<BasePawn> candidates,
            object callerData);
    }
}
