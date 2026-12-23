using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Bus;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Исполнитель — открытый контроллер команд черт: наложение, снятие, отключение, включение, запрос проверки запуска
    /// и запуск способности. Логики и внешние системы вызывают его одинаково, как команды пешки основы: команда из
    /// логики — поддействие текущего действия, вне логик — новое действие (различает основа). Черты накладывают,
    /// снимают, отключают, включают и запускают только через него — основу и ImpactWave мимо него не вызывают.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Черта входит как <see cref="TraitInstance"/>; пешка команды — её владелец. Стратегиям
    /// проверки и плана и логикам-модификаторам команды запрещены (только чтение). Пока исполнитель ждёт ответа
    /// стратегии проверки или плана, изменяющие команды отказывают: наложение, снятие, отключение, включение — ошибка в
    /// лог, пустой результат; запуск — ошибка в лог и запуск, оборванный до возврата; событий нет. Запрос проверки
    /// запуска разрешён — он только читает. Признак ожидания снимается и при исключении стратегии; вложенный запрос
    /// проверки из стратегии возвращает его в прежнее значение. Прямые команды пешки основы из стратегии этот отказ не
    /// ловит — их запрет остаётся контрактом.</item>
    /// <item>Отказ ImpactWave в самой команде (не готов или в сбое) — исключение вызывающему, не пустой результат. Для
    /// второго и следующих шагов запуска вызывающего уже нет: исключение в продолжении шага из него не выходит — запуск
    /// оборван, исключение передаётся в общий обработчик необработанных исключений, действие завершается штатно.</item>
    /// <item>Отклонения призрака нет: отказ новичку — запись «запрещаю переход» в журнал кадра наложения.</item>
    /// </list>
    /// </remarks>
    public static class TraitCommandController
    {
        /// <summary>
        /// Наложить черту: новый экземпляр (поля по нулям) входит призраком всегда новым корнем наложения; стартовые
        /// значения вносит этот корень
        /// </summary>
        /// <param name="pawn">Пешка; null — ошибка в лог, отказ</param>
        /// <param name="definition">Описание черты — запись из Database (её id попадает в снимок); null — ошибка в лог, отказ</param>
        /// <param name="executorData">Данные исполнителя корня наложения — запись «данные постановщика» журнала кадра</param>
        /// <returns>Корень наложения; null — отказ (ошибка в лог)</returns>
        public static RootView AttachTrait(this BasePawn pawn, TraitDefinition definition, object executorData = null)
        {
            if (RefusedWhileAwaiting("Наложение черты"))
                return null;
            if (pawn == null || definition == null)
            {
                TraitsTools.Error($"Наложение черты: пустая пешка ({pawn}) или описание ({definition}).");
                return null;
            }

            return pawn.AttachCarrier(TraitInstanceController.CreateNew(definition, pawn), executorData);
        }

        /// <summary>
        /// Снять черту в статусе «действует» или «отключён»: ключ причины и данные вызывающего — данные корня снятия
        /// (запись «данные постановщика» журнала корневого кадра снятия)
        /// </summary>
        /// <param name="trait">Черта; null — ошибка в лог, отказ</param>
        /// <param name="reasonKey">Ключ причины; null — без причины; пустая строка — ошибка в лог, отказ</param>
        /// <param name="callerData">Данные вызывающего</param>
        /// <returns>Корень снятия; null — отказ (ошибка в лог)</returns>
        public static RootView DetachTrait(this TraitInstance trait, string reasonKey = null, object callerData = null)
        {
            if (RefusedWhileAwaiting("Снятие черты") || IsMissing(trait, "Снятие"))
                return null;
            if (!RemovalData.IsValidReasonKey(reasonKey))
            {
                TraitsTools.Error($"Снятие черты {trait}: ключ причины — пустая строка.");
                return null;
            }

            return trait.Owner.DetachCarrier(trait, new RemovalData(reasonKey, callerData));
        }

        /// <summary>Отключить черту: отключённая черта не даёт реакций и модификаторов</summary>
        /// <param name="trait">Черта; null — ошибка в лог, отказ</param>
        /// <returns>Корень отключения; null — отказ (ошибка в лог)</returns>
        public static RootView DisableTrait(this TraitInstance trait) =>
            RefusedWhileAwaiting("Отключение черты") || IsMissing(trait, "Отключение")
                ? null
                : trait.Owner.DisableCarrier(trait);

        /// <summary>Включить отключённую черту</summary>
        /// <param name="trait">Черта; null — ошибка в лог, отказ</param>
        /// <returns>Корень включения; null — отказ (ошибка в лог)</returns>
        public static RootView EnableTrait(this TraitInstance trait) =>
            RefusedWhileAwaiting("Включение черты") || IsMissing(trait, "Включение")
                ? null
                : trait.Owner.EnableCarrier(trait);

        /// <summary>
        /// Запрос проверки запуска способности: синхронно, в волну не входит и ничего не меняет. Сначала — то же
        /// условие, что у запуска: способности нет в наборе своей пешки или она не действует — «нет» с ключом
        /// <see cref="LaunchRejectReasons.Inactive"/> без вопроса к стратегии. Иначе — ответ стратегии; незаданный ответ
        /// или «нет» с пустым ключом, допустимые цели вне кандидатов — ошибка в лог и «нет» с ключом
        /// <see cref="LaunchRejectReasons.CheckContractViolation"/>; исключение стратегии выходит к вызывающему. Ответ
        /// «нет» и «не действует» ошибкой в лог не считаются
        /// </summary>
        /// <remarks>
        /// Ответ совещательный: состояние между запросом и запуском может измениться — тогда запуск после «да» возможно
        /// отклонить; ошибка в логе отклонения показывает это расхождение. Запрос проверки этой же способности из её
        /// стратегии проверки — прямо или взаимно через другие способности — исключение <see
        /// cref="InvalidOperationException"/> с цепочкой запросов: иначе была бы бесконечная рекурсия
        /// </remarks>
        /// <param name="ability">Способность; null или не способность — <see cref="ArgumentException"/></param>
        /// <param name="candidates">Кандидаты в цели от спрашивающего: логика — из целей своего кадра, внешний — из списка
        /// владельца расчёта; null — <see cref="ArgumentNullException"/></param>
        /// <param name="callerData">Данные спрашивающего (непрозрачны)</param>
        /// <returns>Ответ: «нет» с ключом причины или «да» с допустимыми целями</returns>
        public static LaunchCheckAnswer CheckLaunch(this TraitInstance ability, IReadOnlyList<BasePawn> candidates,
            object callerData = null)
        {
            var instance = AbilityLaunchController.AsAbility(ability, nameof(ability));
            if (candidates == null)
                throw new ArgumentNullException(nameof(candidates));
            return LaunchCheckController.Check(instance, candidates, callerData);
        }

        /// <summary>
        /// Запустить способность: способность действует, проверка запуска ответила «да», выбранные цели — из допустимых;
        /// затем шаги по плану — первый корень, следующие со всей общей частью первого (одно действие). Итог — на
        /// возвращённом запуске
        /// </summary>
        /// <remarks>
        /// Порядок на каждом конечном исходе: исход → <see cref="AbilityLaunch.OnFinished"/> → событие шины (у
        /// <see cref="LaunchOutcome.Aborted"/> и у пробы события шины нет). Исходы:
        /// <list type="bullet">
        /// <item>Окончен до возврата — <see cref="LaunchOutcome.Rejected"/> (ошибка в лог,
        /// <see cref="TraitsBus.OnLaunchRejected"/>): способность не действует (<see cref="LaunchRejectReasons.Inactive"/>),
        /// проверка ответила «нет» (ключ стратегии), не задала ответ, ответила «нет» с пустым ключом или вернула
        /// допустимые цели вне кандидатов (<see cref="LaunchRejectReasons.CheckContractViolation"/>), выбранные цели не
        /// из допустимых, в том числе пустой элемент (<see cref="LaunchRejectReasons.InvalidTargets"/>).</item>
        /// <item>Окончен до возврата — <see cref="LaunchOutcome.Completed"/>: план сразу ответил «конец»
        /// (<see cref="TraitsBus.OnLaunchCompleted"/>).</item>
        /// <item>Окончен до возврата — <see cref="LaunchOutcome.Aborted"/> (ошибка в лог, событий шины нет): основа
        /// отказала в первом шаге, план не задал ответ на шаге 0, вызов пришёл, пока исполнитель ждёт ответа стратегии
        /// проверки или плана.</item>
        /// <item>Иначе запуск возвращается «идёт». <see cref="LaunchOutcome.Completed"/> («конец») и
        /// <see cref="LaunchOutcome.Interrupted"/> (перед вопросом к плану способности нет в наборе или она не
        /// действует — обнаружено в продолжении шага, а исход ставится только после действия) — после завершения действия
        /// первого шага (при запуске из логики — всего действия логики-инициатора), затем
        /// <see cref="TraitsBus.OnLaunchCompleted"/>.</item>
        /// <item><see cref="LaunchOutcome.Aborted"/> на втором и следующих шагах — сразу, как обнаружен: основа
        /// отказала в постановке шага (вид из резерва, недопустимые цели — ошибка вёрстки плана), план не задал ответ или
        /// превысил предел шагов из <see cref="Settings.BattleSystemTraitsSettings.MaxLaunchSteps"/> — ошибка в лог. Исключение в продолжении шага (стратегия плана, команда шага, подписчик «окончен» при
        /// обрыве) из продолжения не выходит: запуск, если ещё идёт, — оборван, затем исключение передаётся в общий
        /// обработчик необработанных исключений; продолжение возвращается штатно —
        /// корень и действие завершаются, в том числе объемлющее действие запуска из логики.</item>
        /// <item>Предел волны оборвал корень действия — любой, не только корень шага: план больше не спрашивают, а после
        /// завершения действия исход — <see cref="LaunchOutcome.Aborted"/>, даже если план уже ответил «конец» или
        /// способность перестала действовать. Ошибку в лог пишет ImpactWave.</item>
        /// <item>Сбой корня шага (исключение логики) — запуск навсегда «идёт», без оповещения и событий; вместе с ним —
        /// всё действие и другие запуски в нём (правило основы). Так же навсегда «идёт» запуск, если исключение
        /// подписчика другого запуска того же действия оборвало рассылку завершения действия: живучесть подписчиков —
        /// забота потребителя событий. План без «конца» при пределе шагов 0 — запуск и действие навсегда «идут», очередь
        /// ImpactWave не затихает, ошибки в логе нет (контракт плана); при пределе больше 0 — «оборван» (выше).</item>
        /// <item>Проба — тот же план и те же проверки, событий шины нет. После первого шага любой её исход, в том числе
        /// обрыв, ставится по завершении действия. Отменена — <see cref="LaunchOutcome.Cancelled"/> без ошибки в лог;
        /// испорчена (<see cref="BattleAction.IsBroken"/>) — <see cref="LaunchOutcome.Aborted"/>, даже если потом отменена;
        /// в обоих случаях план больше не спрашивают. Начать пробу нельзя (<see cref="PreviewController.CanStart"/>) —
        /// отказ основы в первом шаге.</item>
        /// </list>
        /// Вызывающему: после возврата прочитать <see cref="AbilityLaunch.Outcome"/>; если запуск ещё идёт — подписаться
        /// на <see cref="AbilityLaunch.OnFinished"/> (на оконченный подписка не принимается).
        /// </remarks>
        /// <param name="ability">Способность</param>
        /// <param name="candidates">Кандидаты в цели для проверки запуска</param>
        /// <param name="selectedTargets">Выбранные цели — подмножество допустимых</param>
        /// <param name="callerData">Данные спрашивающего (непрозрачны): передаются проверке запуска и плану
        /// (<see cref="LaunchContext.CallerData"/>); в запуске и событиях не возвращаются</param>
        /// <param name="kind">Вид расчёта: бой или проба; изнутри пробы — всегда проба</param>
        /// <returns>Запуск — на каждый вызов, не null; вместо него — только исключение</returns>
        /// <exception cref="ArgumentException">Способность null или не способность; кандидаты или
        /// выбранные цели — null (<see cref="ArgumentNullException"/>) — запуска и событий нет</exception>
        /// <exception cref="InvalidOperationException">Нет ассета настроек пакета черт или предел шагов меньше 0 — при
        /// постановке первого шага; запуск не возвращается</exception>
        /// <exception cref="Exception">Исключение стратегии проверки или плана на шаге 0, отказ ImpactWave в первом шаге,
        /// исключение подписчика события шины, разосланного до возврата, — выходит к вызывающему, запуск не
        /// возвращается</exception>
        public static AbilityLaunch LaunchAbility(this TraitInstance ability, IReadOnlyList<BasePawn> candidates,
            IReadOnlyList<BasePawn> selectedTargets, object callerData = null,
            CalculationKind kind = CalculationKind.Live)
        {
            var instance = AbilityLaunchController.AsAbility(ability, nameof(ability));
            if (candidates == null)
                throw new ArgumentNullException(nameof(candidates));
            if (selectedTargets == null)
                throw new ArgumentNullException(nameof(selectedTargets));
            return AbilityLaunchController.Launch(instance, candidates, selectedTargets, callerData, kind);
        }

        /// <summary>Изменяющая команда во время ответа стратегии — ошибка в лог, отказ</summary>
        private static bool RefusedWhileAwaiting(string command)
        {
            if (!StrategyCallController.IsAwaiting)
                return false;

            TraitsTools.Error($"{command} во время ответа стратегии проверки или плана: стратегии только читают.");
            return true;
        }

        /// <summary>Черты нет — ошибка в лог</summary>
        private static bool IsMissing(TraitInstance trait, string command)
        {
            if (trait != null)
                return false;

            TraitsTools.Error($"{command} черты: черта не задана.");
            return true;
        }
    }
}
