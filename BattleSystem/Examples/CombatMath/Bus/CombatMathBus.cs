using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.CombatMath.Controllers;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.CombatMath.Bus
{
    /// <summary>
    /// Математика боя для способностей, баффов, ИИ и показа: характеристика и их перечень, урон, готовый урон по цели,
    /// доля урона, тип урона в настройках — наличие, номер и тип по номеру, лечение, шансы уклонения и крита, проверка
    /// шанса и запись события с шансом. Каждая операция — один вызов контроллера; данных, событий C# и состояния у шины
    /// нет.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Бросает кость только <see cref="RollChance"/>, и только в бою. В журнал кадра пишут она и
    /// <see cref="WriteChanceEvent"/>, и только в пробе. Остальные операции случайности не тратят и ничего не
    /// записывают: ими пользуются и удар, и прогноз.</item>
    /// <item>Единицы: <c>long</c> — фиксированная точка ×100 (25 единиц = 2500); <c>int</c> — целые проценты и
    /// процентные пункты (20 % = 20). Величина модификатора — по-прежнему ×100, и у процентов тоже (20 % = 2000);
    /// дробный процент модификатора — исключение.</item>
    /// <item>Ответ округлён вниз. Пешка — подготовленная: до подготовки не наложены её черты, и ответ без ошибки
    /// выйдет без их вклада.</item>
    /// <item>Значения параметров читаются с накопителем текущего кадра: внутри расчёта волны ответ учитывает уже
    /// записанное в этом кадре.</item>
    /// <item>Модификаторы — только от действующих носителей. Наложение, снятие, отключение и включение меняют этот
    /// состав после завершения своего корня: внутри корня ответ — ещё по прежнему составу, без ошибки.</item>
    /// <item>Урон и шансы уклонения и крита берут силу и удачу вместе со значением в моменте (<see cref="ExamplePawn.GetMoment"/>):
    /// второй раз его не прибавлять. Прогноз до того, как способность записала это значение, его не содержит.</item>
    /// <item>Силу и удачу эти операции читают из пешки, а не пересчитывают: модификаторы самих характеристик войдут в
    /// урон и шансы только после того, как значение из <see cref="GetCharacteristic"/> записано пешке. Записывает его тот,
    /// кто сменил состав эффектов; не записал — расчёт молча идёт по прежнему значению.</item>
    /// <item>Отказ — исключение, а не ответ: пустой аргумент, неподходящий вход, сорванный сбор модификаторов,
    /// переполнение; при первом расчёте сессии — ещё и недопустимые настройки «Математика боя». Из расчёта волны
    /// исключение уводит бой в «Отказ».</item>
    /// <item>Ключи модификаторов — в <see cref="DamageModifierKeys"/>, <see cref="HealingModifierKeys"/> и
    /// <see cref="ChanceModifierKeys"/>; ключ характеристики — ключ самого параметра.</item>
    /// </list>
    /// </remarks>
    public static class CombatMathBus
    {
        /// <summary>
        /// Пересчитать характеристику: чистая база с прибавками и процентами действующих модификаторов. Это расчёт
        /// нового значения, а не чтение текущего; записывает его пешке тот, кто спросил. Значение в моменте не входит
        /// </summary>
        /// <remarks>
        /// После смены состава эффектов спрашивать следующим корнем, когда корень наложения, снятия, отключения или
        /// включения завершён. Внутри него накладываемый эффект ещё не учтён, а снимаемый ещё учтён: записанное значение
        /// останется неверным до следующего пересчёта.
        /// </remarks>
        /// <param name="pawn">Пешка</param>
        /// <param name="parameterKey">Ключ параметра, кроме ресурсов и отсчёта хода: для них — исключение</param>
        /// <returns>Значение ×100, не меньше 0; целый параметр — вниз до целых единиц, прочие — до 0,01</returns>
        public static long GetCharacteristic(ExamplePawn pawn, string parameterKey) =>
            CharacteristicController.GetCharacteristic(pawn, parameterKey);

        /// <summary>
        /// Перечень характеристик пешки — ключи параметров, для которых отвечает <see cref="GetCharacteristic"/>: все,
        /// кроме ресурсов и отсчёта хода
        /// </summary>
        /// <param name="pawn">Пешка; пустая — исключение</param>
        /// <returns>Новый список ключей в порядке карты параметров пешки</returns>
        public static IReadOnlyList<string> GetCharacteristicKeys(ExamplePawn pawn) =>
            CharacteristicController.GetCharacteristicKeys(pawn);

        /// <summary>
        /// Урон атакующего по цели: с усилениями атакующего и сопротивлениями цели. Жива ли цель и увернулась ли она,
        /// не проверяется
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Атакующий и цель одного типа, множитель и доля — тоже: перестановку компилятор не заметит, надёжнее
        /// именованные аргументы.</item>
        /// <item>Был ли крит, решает вызывающий: шанс даёт <see cref="GetCritChance"/>, бросок — <see
        /// cref="RollChance"/>.</item>
        /// <item>Прибавки к множителю крита читаются только при крите: недопустимый модификатор даст исключение лишь в
        /// таком расчёте.</item>
        /// </list>
        /// </remarks>
        /// <param name="attacker">Атакующий</param>
        /// <param name="target">
        /// Цель; может быть самим атакующим. Пустая — исключение: для урона без цели есть отдельный вариант
        /// </param>
        /// <param name="powerKey">Ключ параметра силы — обычно сила атаки или сила способностей</param>
        /// <param name="multiplierPercent">
        /// Множитель способности, целые проценты: ×1,5 = 150; меньше 0 — исключение
        /// </param>
        /// <param name="sharePercent">
        /// Доля обычной атаки, которую наносит удар, целые проценты: вся атака = 100, больше — можно; меньше 0 —
        /// исключение
        /// </param>
        /// <param name="isCritical">Крит: урон умножается на множитель крита настроек с прибавками атакующего</param>
        /// <param name="type">Тип урона; «Не определён» или тип не из списка настроек — исключение</param>
        /// <returns>Урон ×100, всегда целые единицы (25 единиц = 2500), не меньше 0</returns>
        public static long GetDamage(ExamplePawn attacker, ExamplePawn target, string powerKey, int multiplierPercent,
            int sharePercent, bool isCritical, DamageType type) =>
            DamageController.GetDamage(attacker, target, powerKey, multiplierPercent, sharePercent, isCritical, type);

        /// <summary>Урон атакующего без цели: сопротивления не учитываются — для описаний и оценки способности</summary>
        /// <param name="attacker">Атакующий</param>
        /// <param name="powerKey">Ключ параметра силы — обычно сила атаки или сила способностей</param>
        /// <param name="multiplierPercent">
        /// Множитель способности, целые проценты: ×1,5 = 150; меньше 0 — исключение
        /// </param>
        /// <param name="sharePercent">
        /// Доля обычной атаки, которую наносит удар, целые проценты: вся атака = 100, больше — можно; меньше 0 —
        /// исключение
        /// </param>
        /// <param name="isCritical">Крит: урон умножается на множитель крита настроек с прибавками атакующего</param>
        /// <param name="type">Тип урона; «Не определён» или тип не из списка настроек — исключение</param>
        /// <returns>Урон ×100, всегда целые единицы (25 единиц = 2500), не меньше 0</returns>
        public static long GetDamage(ExamplePawn attacker, string powerKey, int multiplierPercent, int sharePercent,
            bool isCritical, DamageType type) =>
            DamageController.GetDamage(attacker, powerKey, multiplierPercent, sharePercent, isCritical, type);

        /// <summary>
        /// Готовый урон по цели: сколько останется от уже посчитанного урона после её сопротивлений — для урона, который
        /// запомнили и наносят позже. Считает та же формула настроек, что и урон атакующего
        /// </summary>
        /// <remarks>
        /// Урон на входе — посчитанный без цели: иначе её сопротивления учтутся дважды. Усиления атакующего здесь не
        /// применяются. Жива ли цель, не проверяется.
        /// </remarks>
        /// <param name="target">Цель; пустая — исключение</param>
        /// <param name="damage">Урон ×100: 25 единиц = 2500; меньше 0 — исключение</param>
        /// <param name="type">Тип урона; «Не определён» или тип не из списка настроек — исключение</param>
        /// <returns>Урон ×100, вниз до целых единиц, не меньше 0; при уязвимости цели бывает больше входа</returns>
        public static long GetResistedDamage(ExamplePawn target, long damage, DamageType type) =>
            DamageController.GetResistedDamage(target, damage, type);

        /// <summary>
        /// Номер типа урона — его место в списке настроек, от 1. Для хранения типа числом: в поле черты. Обратно —
        /// <see cref="GetDamageType"/>
        /// </summary>
        /// <param name="type">Тип урона; пустая ссылка, «Не определён» или тип не из списка настроек — исключение</param>
        /// <returns>Номер, от 1; не ×100. После перестановки строк списка прежний номер укажет на другой тип</returns>
        public static int GetDamageTypeNumber(DamageType type) => DamageController.GetDamageTypeNumber(type);

        /// <summary>Тип урона по номеру, который дала <see cref="GetDamageTypeNumber"/></summary>
        /// <param name="number">Номер, от 1; номера нет в списке настроек, в том числе 0 — исключение</param>
        /// <returns>Тип из списка настроек, всегда определённый</returns>
        public static DamageType GetDamageType(int number) => DamageController.GetDamageType(number);

        /// <summary>
        /// Тип урона есть в списке настроек, и расчёт урона его примет. Спрашивают в бою до расчёта урона; в редакторе
        /// тип проверяет его самопроверка
        /// </summary>
        /// <param name="type">Тип урона; пустая ссылка — исключение</param>
        /// <returns><c>false</c> — типа в списке нет или он «Не определён»</returns>
        public static bool HasDamageType(DamageType type) => DamageController.HasDamageType(type);

        /// <summary>
        /// Сопротивление пешки урону одного типа либо урону любого типа — сумма модификаторов только этого ключа. В уроне
        /// эти два сопротивления не складываются: их сводит формула настроек
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="type">
        /// Тип урона; «Не определён» — сопротивление урону любого типа. Есть ли тип в списке настроек, не проверяется
        /// </param>
        /// <returns>Целые проценты (20 % = 20); меньше 0 — уязвимость, модификаторов нет — 0</returns>
        public static int GetResistance(ExamplePawn pawn, DamageType type) =>
            DamageController.GetResistance(pawn, type);

        /// <summary>
        /// Доля урона. Для лечения от урона (вампиризм) не нужна: долю берёт сам <see cref="GetHealing"/>, иначе
        /// округление вниз выйдет двойным
        /// </summary>
        /// <param name="damage">Урон ×100: 25 единиц = 2500; меньше 0 — исключение</param>
        /// <param name="sharePercent">Доля, целые проценты: 20 % = 20; меньше 0 — исключение</param>
        /// <returns>Доля ×100, вниз до целых единиц: 20 % от 9 единиц — 1 единица, 100</returns>
        public static long GetDamageShare(long damage, int sharePercent) =>
            DamageController.GetDamageShare(damage, sharePercent);

        /// <summary>
        /// Лечение пешки: доля величины с модификаторами <see cref="HealingModifierKeys.Received"/>. Величину выбирает
        /// вызывающий: для лечения — максимум здоровья пешки, для вампиризма — снятое ударом здоровье
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Жива ли пешка, не проверяется. Недостающее здоровье ответ не ограничивает: он может быть больше того,
        /// что восстановится.</item>
        /// <item>Для воскрешения и восстановления маны не вызывать: снижение лечения на них не действует.</item>
        /// </list>
        /// </remarks>
        /// <param name="recipient">Пешка, которую лечат; у вампиризма — атакующий, а не цель удара</param>
        /// <param name="amount">Величина ×100, от которой берётся доля: 25 единиц = 2500; меньше 0 — исключение</param>
        /// <param name="sharePercent">
        /// Доля, целые проценты: 20 % = 20, вся величина = 100, больше — можно; меньше 0 — исключение
        /// </param>
        /// <returns>
        /// Лечение ×100, вниз до целых единиц, не меньше 0: 40 % от 9 единиц при снижении на 40 % — 2 единицы, 200
        /// </returns>
        public static long GetHealing(ExamplePawn recipient, long amount, int sharePercent) =>
            HealingController.GetHealing(recipient, amount, sharePercent);

        /// <summary>
        /// Шанс уклонения цели по её удаче, прибавкам к уклонению и поправке — без броска; ответ передаётся в
        /// <see cref="RollChance"/>
        /// </summary>
        /// <param name="target">Цель</param>
        /// <param name="adjustment">Поправка способности, целые процентные пункты: −10 = −10; без поправки — 0</param>
        /// <returns>Шанс в целых процентах (20 % = 20); может быть меньше 0 и больше 100</returns>
        public static int GetDodgeChance(ExamplePawn target, int adjustment) =>
            ChanceController.GetDodgeChance(target, adjustment);

        /// <summary>
        /// Шанс крита атакующего по формуле настроек, прибавкам к криту и поправке — без броска; ответ передаётся в
        /// <see cref="RollChance"/>, а исход броска — в урон
        /// </summary>
        /// <param name="attacker">Атакующий</param>
        /// <param name="adjustment">Поправка способности, целые процентные пункты: +10 = 10; без поправки — 0</param>
        /// <returns>Шанс в целых процентах (5 % = 5); может быть меньше 0 и больше 100</returns>
        public static int GetCritChance(ExamplePawn attacker, int adjustment) =>
            ChanceController.GetCritChance(attacker, adjustment);

        /// <summary>
        /// Проверить шанс события. Шанс 0 и меньше — «нет», 100 и больше — «да», оба без броска и без записи. Между
        /// ними: в бою — ровно один бросок, в пробе — «нет» и запись <see cref="ChanceEvent"/> в журнал кадра
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Только из логики кадра и с метаданными этого кадра. Запрос предрасчёта, показ, источник модификаторов,
        /// проверка запуска и план не вызывают: лишний бросок сдвигает ряд, и бой перестаёт повторяться.</item>
        /// <item>Наложение и снятие баффа в пробе идут мимо этой проверки — своей веткой с
        /// <see cref="WriteChanceEvent"/>: здесь событие запишется без баффа, а «да» при 100 % приведёт к команде,
        /// которую основа в пробе отклонит.</item>
        /// </list>
        /// </remarks>
        /// <param name="metadata">Метаданные текущего кадра</param>
        /// <param name="target">Цель события; у крита — кого бьют, хотя шанс от атакующего</param>
        /// <param name="indicator">Показатель — ключ события у вызывающей логики</param>
        /// <param name="chance">Шанс в целых процентах: 20 % = 20</param>
        /// <param name="amount">
        /// Величина, если событие произойдёт; нужна только записи, её единицу описывает вызывающая логика. Передавать по
        /// имени: рядом — тоже число
        /// </param>
        /// <returns>Событие произошло</returns>
        /// <exception cref="ArgumentException">Нет метаданных, цели или показателя — в бою тоже</exception>
        /// <exception cref="InvalidOperationException">
        /// Настройки недопустимы — при любом шансе; правило шанса или бросок отказали; в пробе — основа отклонила запись
        /// </exception>
        public static bool RollChance(CallMetadata metadata, ExamplePawn target, string indicator, int chance,
            long? amount = null) => ChanceController.RollChance(metadata, target, indicator, chance, amount);

        /// <summary>
        /// Записать событие с шансом в журнал кадра пробы без проверки — для наложения и снятия баффа: проба баффы не
        /// меняет и при 100 %. Шанс 0 и меньше — записи нет
        /// </summary>
        /// <remarks>Ветку пробы выбирает сама логика; в бою она вызывает <see cref="RollChance"/>.</remarks>
        /// <param name="metadata">Метаданные текущего кадра</param>
        /// <param name="target">Цель события</param>
        /// <param name="indicator">Показатель — ключ события у вызывающей логики</param>
        /// <param name="chance">Шанс в целых процентах; больше 100 записывается как есть</param>
        /// <param name="buffId">Id записи баффа в Database; null — событие не об одном баффе</param>
        /// <param name="amount">Величина, если событие произойдёт, как у <see cref="RollChance"/>; null — нет</param>
        /// <exception cref="ArgumentException">
        /// Нет метаданных, цели или показателя; id баффа — пустая строка
        /// </exception>
        /// <exception cref="InvalidOperationException">Вызов не из пробы, или основа отклонила запись</exception>
        public static void WriteChanceEvent(CallMetadata metadata, ExamplePawn target, string indicator, int chance,
            string buffId, long? amount = null) =>
            ChanceController.WriteChanceEvent(metadata, target, indicator, chance, buffId, amount);
    }
}
