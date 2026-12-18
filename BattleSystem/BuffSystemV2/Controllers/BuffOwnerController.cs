using System;
using System.Collections.Generic;
using Vortex.BattleSystem.BuffSystemV2.Abstractions;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Controllers;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Операции владельца над баффами (ТЗ 1.2, 2.4, 2.5; отклонения О-39, О-49, О-82, О-85, О-89…О-101): построенное
    /// описание по id пресета (прогрев), связывание набора после загрузки, наложение, снятие, отключение и включение
    /// экземпляра. Ведут процесс через правила и контроллеры баффов и операции хода расчёта ядра. Положение на стеке
    /// вызовов («стек пуст», проход пересчёта, между кадрами корневой операции) операции не выводят сами: наложение,
    /// снятие и отключение первыми после аргументов зовут ворота ядра
    /// <see cref="CalculationRunController.RequireOwnerOperation"/> — до поиска и записи (О-98 К2, порядок О-97 В12).
    /// </summary>
    /// <remarks>
    /// Сигналов нет: исход наложения, снятия и отключения владелец читает в дереве кадров и фактах после действия
    /// (И-О1). Отката через <c>try/finally</c> нет: исключение посреди операции с контекстом — контекст испорчен
    /// (<see cref="CalculationContext.IsCorrupted"/>, отклонение О-35); исключение построения или связывания оставляет
    /// описание непостроенным, экземпляр — несвязанным (сборка в локальные, О-60). Ядро однопоточно: операции не
    /// потокобезопасны (О-56).
    /// <para>Не входит: правила стэкинга, клапана, силы и «действует» (свои контроллеры баффов); тело капсулы описания
    /// (<see cref="BuffCapsuleBody"/>); механизм капсулы (<see cref="CapsuleMechanism"/>); стек вызовов (диспетчер
    /// ядра <see cref="CalculationRunController.Call"/>); операции логик баффа (метаданные, сила, запрос снятия);
    /// перенос в показанные модели и обёртки показа.</para>
    /// </remarks>
    public static class BuffOwnerController
    {
        /// <summary>
        /// Дать описание баффа по id пресета построенным: первое обращение строит его (проверки правил построения,
        /// таблица ключей, капсула описания) и присваивает целиком, повтор возвращает то же описание без работы
        /// </summary>
        /// <param name="presetId">Id пресета (одиночная запись базы данных)</param>
        /// <returns>Описание баффа; <see cref="BuffDefinition.IsBuilt"/> — истина</returns>
        /// <remarks>
        /// Зовут владелец (прогрев в Загрузке) и связывание набора (<see cref="BindLoaded"/>). Описание берётся только
        /// одиночной записью (<c>Database.GetRecord</c>). Прогрев всех описаний, которые могут быть наложены, — в
        /// Загрузке обязателен: наложение в расчёте на непостроенном описании — исключение (О-56, О-94); ленивое
        /// построение — только для прогрева и связывания. Вызов из логики или тела капсулы — вне контракта (технически
        /// не запрещён). Контекста не требует, режим не проверяет. Повторный вход — без эффекта (идемпотентно);
        /// исключение построения оставляет описание непостроенным, повтор строит заново.
        /// </remarks>
        /// <exception cref="ArgumentException">Пустой id пресета</exception>
        /// <exception cref="InvalidOperationException">Записи пресета нет или она не описание баффа (О-49); нарушены
        /// правила построения (текст — по первому нарушению)</exception>
        public static BuffDefinition GetBuilt(string presetId)
        {
            if (!BuffInstanceController.HasPresetId(presetId))
                throw new ArgumentException("Id пресета не задан.", nameof(presetId));
            var def = FindDefinition(presetId);
            if (!def.IsBuilt)
                BuffDefinitionBuildRules.Build(def, BuffCapsuleBody.Create(def));
            return def;
        }

        /// <summary>
        /// Связать набор после загрузки: каждому экземпляру — построенное описание его пресета
        /// (<see cref="GetBuilt"/>) и метаданные по сырью сохранения (необъявленные ключи отбрасываются с
        /// предупреждением в лог, недостающие — «не задано»); после связывания всех экземпляров — «действует» групп
        /// пресетов по правилу стэкинга (по первому вхождению пресета)
        /// </summary>
        /// <param name="set">Набор носителя, восстановленный из сохранения</param>
        /// <remarks>
        /// Зовёт владелец модели носителя (Fighter v2) в Загрузке, до пересчёта участников
        /// (<see cref="CalculationRunController.Recalculate"/>). Контекста не требует: фактов и отметок пересчёта нет;
        /// вызов из логики — вне контракта (контекста у операции нет — не ловится). После возврата владелец находит:
        /// все экземпляры набора связаны, «действует» записан. Повторный вызов на связанном наборе — без эффекта.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Набор — null</exception>
        /// <exception cref="InvalidOperationException">Описание пресета не найдено или не строится (О-49); битое
        /// сохранение экземпляра (id пресета не задан, id экземпляра повторяется в наборе); метаданные связаны с другим
        /// описанием или не разбираются</exception>
        public static void BindLoaded(this BuffSet set)
        {
            if (set == null)
                throw new ArgumentNullException(nameof(set));
            for (var i = 0; i < set.Count; i++)
            {
                var instance = set.Get(i);
                if (!BuffInstanceController.HasPresetId(instance.PresetId))
                    throw new InvalidOperationException(
                        $"Битое сохранение экземпляра баффа «{instance.Id}»: id пресета не задан.");
                if (set.IndexOf(instance.Id) != i)
                    throw new InvalidOperationException(
                        $"Битое сохранение экземпляра баффа «{instance.Id}»: id экземпляра повторяется в наборе.");
                instance.Bind(GetBuilt(instance.PresetId).Built);
            }

            for (var i = 0; i < set.Count; i++)
            {
                var presetId = set.Get(i).PresetId;
                if (IsFirstOfPreset(set, i, presetId))
                    set.RefreshGroup(presetId, GetBuilt(presetId).StackBehavior);
            }
        }

        /// <summary>
        /// Наложить бафф пресета на цели (ТЗ 2.4): один вызов капсулы описания с видом <see cref="CallKind.Apply"/> на
        /// все цели (один кадр, О-90), источник — накладывающий; для каждой цели — обработка одноимённых по правилу
        /// стэкинга (при потере баффа — факт, новый не ложится; вытесняемые снимаются правилами до создания нового),
        /// создание экземпляра (метаданные пусты), логики применения; вне боя индицированный бафф — экземпляр и стэкинг
        /// без логик применения (О-62)
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия</param>
        /// <param name="presetId">Id пресета баффа</param>
        /// <param name="source">Накладывающий; не null</param>
        /// <param name="targets">Носители, на которых ложится бафф; каждая цель — носитель; обход <c>for</c>, не
        /// хранятся (из владельца копируются один раз, во вложенном вызове не копируются)</param>
        /// <param name="power">Сила ×100, не меньше 0; 0 — правила открывают клапан снятия, экземпляр снимается в конце
        /// того же вызова (И-Б5)</param>
        /// <param name="innate">Врождённый: заменой не снимается (О-53)</param>
        /// <remarks>
        /// Порядок: аргументы → ворота стека (<see cref="CalculationRunController.RequireOwnerOperation"/>) → описание
        /// построено → вызов. Единственный путь создания экземпляра: капсула описания на <see cref="CallKind.Apply"/> на
        /// новом экземпляре ждёт заявку этой операции (сила проверена здесь), иной носитель входа — исключение. Apply на существующем экземпляре (логики
        /// применения индицированного баффа на входе в бой, О-62) — из тела капсулы через
        /// <see cref="CalculationRunController.Call"/> (ветка от правил). Канал силы и признака «врождённый» — непрозрачная
        /// заявка наложения в носителе ссылки на капсулу (О-89; без статического состояния, И-Р5), одно выделение на
        /// наложение. Зовёт диспетчер ядра <see cref="CalculationRunController.Call"/>: владелец расчёта вне вызова —
        /// корневой кадр; логики внутри своего вызова (наложение другого баффа) — вложенный вызов; тело капсулы
        /// (правила носителя, например капсула способности) — вложенный вызов от правил. Режимы — Бой и Idle
        /// (таблица «режим × вид»); в Загрузке наложение запрещено — врождённые баффы при создании бойца накладываются только в Idle или Бою
        /// (шов Fighter v2). Описание должно быть построено прогревом (О-94). После возврата вызывающий находит исход в
        /// дереве кадров и фактах (<see cref="FactKind.BuffApplied"/>, <see cref="FactKind.BuffLost"/>,
        /// <see cref="FactKind.BuffReplaced"/>, <see cref="FactKind.BuffRefreshed"/>; один факт на событие, О-97 В6);
        /// носители отмечены для пересчёта (И-Б4). Повторный вход — из логик наложенного баффа (вложенный вызов) до
        /// предела глубины вызовов; цикл наложений обрывает проверка цепочки механизма капсулы — цепочка кадра и авторы
        /// на стеке вызовов: авторы логик и автор клапана, от имени которого идёт снятие по клапану (О-61, О-109; цикл
        /// «логика применения открывает клапан → логика снятия накладывает тот же пресет» — тоже). Вложенное наложение
        /// того же пресета из логик снятия вытесняемого экземпляра — исключение ядра до факта и до создания: его
        /// вытеснение снимает экземпляр, чьё снятие уже исполняется на стеке (повторное снятие во время снятия, О-99). На
        /// испорченном контексте с остатком записи логики после исключения ворота пройдут — такой контекст выбрасывают
        /// (О-35).
        /// </remarks>
        /// <exception cref="ArgumentException">Пустой id пресета</exception>
        /// <exception cref="ArgumentNullException">Источник, список целей или элемент целей — null</exception>
        /// <exception cref="ArgumentOutOfRangeException">Сила меньше 0</exception>
        /// <exception cref="InvalidOperationException">Стек пуст и контекст испорчен (О-35); на стеке только запись
        /// вызова владельца (не логика и не тело капсулы); на стеке проход пересчёта (И-Р4); применение недопустимо в
        /// режиме действия (И-Р8); описание пресета не найдено или не построено (О-49, О-94); цель — не носитель баффов;
        /// вложенное наложение того же пресета из логик снятия вытесняемого — повторное снятие во время снятия (О-99);
        /// предел глубины вызовов достигнут (О-67)</exception>
        public static void ApplyBuff(this CalculationContext ctx, string presetId, object source,
            IReadOnlyList<IBuffCarrier> targets, int power, bool innate)
        {
            if (!BuffInstanceController.HasPresetId(presetId))
                throw new ArgumentException("Id пресета не задан.", nameof(presetId));
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (targets == null)
                throw new ArgumentNullException(nameof(targets));
            if (!BuffInstanceController.IsValidPower(power))
                throw new ArgumentOutOfRangeException(nameof(power), power, "Сила баффа не может быть меньше 0.");
            ctx.RequireOwnerOperation("Наложение баффа");
            var def = FindDefinition(presetId);
            if (!def.IsBuilt)
                throw new InvalidOperationException(
                    $"Наложение баффа «{presetId}»: описание не построено — прогрейте его в Загрузке (О-94).");
            ctx.Call(CallKind.Apply, new CapsuleRef(def.Built.Capsule, new BuffApplyRequest(power, innate), null),
                source, targets);
        }

        /// <summary>
        /// Снять экземпляр с носителя: поиск экземпляра в наборе; не найден — ранний выход с ошибкой в лог и фактом
        /// <see cref="FactKind.EarlyExit"/> (ТЗ 1.1, 6б); найден — вызов капсулы экземпляра с видом
        /// <see cref="CallKind.Remove"/>, которая проводит полное снятие по правилам баффов (ТЗ 2.5): логики снятия →
        /// экземпляр убирается → «действует» группы пресета (Ignore — следующий сильнейший становится действующим) →
        /// носитель отмечен для пересчёта; после возврата и повторного поиска (экземпляр убран) — факт
        /// <see cref="FactKind.BuffRemoved"/>
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия</param>
        /// <param name="carrier">Носитель баффов</param>
        /// <param name="instanceId">Id экземпляра в наборе носителя</param>
        /// <remarks>
        /// Зовёт диспетчер ядра <see cref="CalculationRunController.Call"/>: владелец (потребитель: снятие вручную) —
        /// корневой кадр; логики внутри своего вызова — вложенный вызов; тело капсулы (правила носителя) — вложенный
        /// вызов от правил. Источник снятия — носитель, целей нет (О-97 В3). Порядок: носитель → ворота стека
        /// (<see cref="CalculationRunController.RequireOwnerOperation"/>) → режим (Бой и Idle, таблица «режим × вид») →
        /// поиск: из прохода пересчёта и на испорченном контексте вне вызова — исключение и при ненайденном id, не ранний
        /// выход (О-98 К2). Отключённый экземпляр снимается без логик снятия («действует» группы
        /// пересчитывается, носитель отмечен, О-93); индицированный вне боя — тоже без логик снятия (эффектов применения
        /// не было, О-97 В7). Логика не может снять экземпляр, чей вызов исполняется на стеке (в том числе свой), —
        /// исключение; путь — запрос снятия (клапан, О-97 В1). Факт снятия из владельца пишется после закрытия
        /// корневого кадра — вне кадра. После возврата вызывающий находит: экземпляра нет в наборе
        /// (<see cref="BuffSetController.IndexOf"/> — −1), факт <see cref="FactKind.BuffRemoved"/> — в отчёте, кадр
        /// снятия — в дереве. Повторный вход: логики снятия могут снимать и накладывать другие баффы (вложенный вызов) до
        /// предела глубины вызовов. Повторное снятие того же экземпляра после его снятия — ранний выход «не найден»; во
        /// время его снятия (экземпляр ещё в наборе, запись его снятия на стеке) — исключение: из логики — снятие
        /// экземпляра, чей вызов исполняется на стеке (О-97 В1), из тела капсулы — повторное снятие во время снятия
        /// (О-99).
        /// </remarks>
        /// <exception cref="ArgumentNullException">Носитель — null</exception>
        /// <exception cref="InvalidOperationException">Стек пуст и контекст испорчен (О-35); на стеке только запись
        /// вызова владельца (не логика и не тело капсулы); на стеке проход пересчёта (И-Р4); снятие недопустимо в режиме
        /// действия (И-Р8); экземпляр не связан (О-49); снятие из логики экземпляра, чей вызов исполняется на стеке
        /// (О-97 В1); снятие из тела капсулы экземпляра, чьё снятие уже исполняется на стеке (О-99); предел глубины
        /// вызовов достигнут (О-67)</exception>
        public static void RemoveBuff(this CalculationContext ctx, IBuffCarrier carrier, string instanceId)
        {
            if (carrier == null)
                throw new ArgumentNullException(nameof(carrier));
            ctx.RequireOwnerOperation("Снятие баффа");
            CallModeRules.Require(ctx.Mode, ctx.Paused, CallKind.Remove);
            var instance = FindOrEarlyExit(ctx, carrier, instanceId, "Снятие");
            if (instance == null)
                return;
            var built = BuffInstanceController.RequireBound(instance);
            var presetId = instance.PresetId;
            ctx.Call(CallKind.Remove, new CapsuleRef(built.Capsule, carrier, instanceId), carrier,
                Array.Empty<object>());
            if (carrier.Buffs.IndexOf(instanceId) < 0)
                ctx.AddRulesFact(FactKind.BuffRemoved, carrier, carrier, instanceId, presetId);
        }

        /// <summary>
        /// Отключить или включить экземпляр по запросу потребителя: запись «отключён», «действует» группы пресета по
        /// правилу стэкинга, запрос пересчёта носителя (<see cref="CalculationRunController.RequestRecalc"/>; когда
        /// пересчитывать — решает она). Отключённый не действует и не опрашивается. Экземпляр не найден — ранний выход с
        /// ошибкой в лог и фактом <see cref="FactKind.EarlyExit"/> (ТЗ 1.1, 6б)
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия</param>
        /// <param name="carrier">Носитель баффов</param>
        /// <param name="instanceId">Id экземпляра в наборе носителя</param>
        /// <param name="disabled">Отключён</param>
        /// <remarks>
        /// Зовут владелец (потребитель) вне вызова и логики внутри своего вызова. Режимы — Бой и Idle (О-96 Б8-8); в
        /// Загрузке — исключение. Сначала все проверки без изменений (носитель; ворота стека
        /// <see cref="CalculationRunController.RequireOwnerOperation"/> — контекст чист при пустом стеке, не проход
        /// пересчёта, не только запись владельца; режим; поиск; связан; то же значение — выход), затем запись (О-97 В12,
        /// О-98 К2). Включение отключённого
        /// индицированного баффа в бою эффектов применения не даёт (О-93). После возврата вызывающий находит: признак
        /// «отключён» экземпляра равен
        /// <paramref name="disabled"/>, «действует» группы пресета записан; пересчёт носителя — по исходу
        /// <see cref="CalculationRunController.RequestRecalc"/> (из логики — отметка, вне вызова — немедленный
        /// пересчёт). Повторный вход: логик экземпляра не вызывает (проходы
        /// пересчёта — исключение); повтор с тем же значением оставляет признак прежним.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Носитель — null</exception>
        /// <exception cref="InvalidOperationException">Стек пуст и контекст испорчен (О-35); на стеке проход пересчёта
        /// (И-Р4); на стеке только запись вызова владельца; режим действия — не Бой и не Idle; экземпляр не связан (О-49); описание пресета не найдено (О-49);
        /// исключения пересчёта (<see cref="CalculationRunController.RequestRecalc"/>): ветка немедленного пересчёта —
        /// поле участника не настроено или собрано дважды</exception>
        /// <exception cref="OverflowException">Ветка немедленного пересчёта: переполнение при сведении проходов
        /// (<see cref="CalculationRunController.RequestRecalc"/>)</exception>
        public static void SetBuffDisabled(this CalculationContext ctx, IBuffCarrier carrier, string instanceId,
            bool disabled)
        {
            if (carrier == null)
                throw new ArgumentNullException(nameof(carrier));
            ctx.RequireOwnerOperation("Отключение баффа");
            var mode = ctx.Mode;
            if (!CallModeRules.IsOwnerSetChangeAllowed(mode))
                throw new InvalidOperationException(
                    $"Отключение баффа недопустимо в режиме «{mode}» — только Бой и Idle (О-96 Б8-8).");

            var instance = FindOrEarlyExit(ctx, carrier, instanceId, "Отключение");
            if (instance == null)
                return;
            BuffInstanceController.RequireBound(instance);
            if (instance.Disabled == disabled)
                return;
            var behavior = FindDefinition(instance.PresetId).StackBehavior;

            instance.SetDisabled(disabled);
            carrier.Buffs.RefreshGroup(instance.PresetId, behavior);
            ctx.RequestRecalc(carrier);
        }

        /// <summary>
        /// Найти экземпляр для прямого вызова владельца; не найден — ранний выход: ошибка в лог и факт правил
        /// <see cref="FactKind.EarlyExit"/> (ТЗ 6б). Ворота стека (<see cref="CalculationRunController.RequireOwnerOperation"/>)
        /// операция прошла до поиска
        /// </summary>
        private static BuffInstance FindOrEarlyExit(CalculationContext ctx, IBuffCarrier carrier, string instanceId,
            string operation)
        {
            var set = carrier.Buffs;
            var index = set.IndexOf(instanceId);
            if (index >= 0)
                return set.Get(index);
            Log.Print(LogLevel.Error,
                $"{operation} баффа: экземпляр «{instanceId}» не найден у носителя «{carrier}» — ранний выход.", null);
            ctx.AddRulesFact(FactKind.EarlyExit, null, carrier, instanceId, null);
            return null;
        }

        /// <summary>Первое вхождение пресета в набор на позиции <paramref name="index"/></summary>
        private static bool IsFirstOfPreset(BuffSet set, int index, string presetId)
        {
            for (var j = 0; j < index; j++)
                if (string.Equals(set.Get(j).PresetId, presetId, StringComparison.Ordinal))
                    return false;
            return true;
        }

        /// <summary>Описание баффа — одиночная запись базы данных по id пресета (О-49)</summary>
        /// <exception cref="InvalidOperationException">Записи нет или она не описание баффа</exception>
        private static BuffDefinition FindDefinition(string presetId) =>
            Database.GetRecord<BuffDefinition>(presetId) ?? throw new InvalidOperationException(
                $"Описание баффа «{presetId}» не найдено или запись — не описание баффа (О-49).");
    }
}
