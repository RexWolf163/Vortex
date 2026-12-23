using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Контекст одного принятого запуска способности — чтение запуска для плана: неизменные способность, выбранные цели,
    /// данные спрашивающего и вид расчёта; по ходу шагов — номер шага, первый корень и корень прошлого шага. Владелец — владелец
    /// способности. Записи и статуса запуска здесь нет: ход запуска ведёт исполнитель.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Создаёт и меняет контекст только пакет: конструктор и запись internal, пишет только контроллер сеттеров
    /// контекста по команде исполнителя. Контекст живёт в продолжениях корней шагов и в сохранение не попадает.</item>
    /// <item>План только читает: подписка на завершение корня (<see cref="RootView.OnCompleted"/>) и его действия
    /// (<see cref="BattleAction.OnCompleted"/>), команды пешек и хранение ссылки на контекст между вызовами запрещены —
    /// между шагами контекст меняется. Корни отдаются типом основы со всеми его членами: иного типа ссылки на корень у
    /// основы нет; запрет держится на контракте.</item>
    /// <item>Корень прошлого шага в момент вопроса к плану ещё не завершён (вопрос идёт в продолжении делегата шага,
    /// до рассылки «корень завершён»): статус корня (в том числе «предел превышен») план не видит — итог шага читать
    /// только из записей логик в журнале его корня.</item>
    /// <item>При запуске из логики действие корней — действие логики-инициатора: первый корень запуска —
    /// <see cref="FirstRoot"/>, а не первый корень действия.</item>
    /// </list>
    /// </remarks>
    public sealed class LaunchContext
    {
        /// <summary>Контекст принятого запуска: шаг 0, корней нет</summary>
        /// <param name="ability">Способность</param>
        /// <param name="selectedTargets">Выбранные цели; копируются</param>
        /// <param name="callerData">Данные спрашивающего; непрозрачны</param>
        /// <param name="kind">Вид расчёта запуска</param>
        /// <exception cref="ArgumentNullException">Нет способности или списка целей</exception>
        /// <exception cref="ArgumentException">Пустой элемент в выбранных целях</exception>
        internal LaunchContext(TraitInstance ability, IReadOnlyList<BasePawn> selectedTargets, object callerData,
            CalculationKind kind)
        {
            Kind = kind;
            Ability = ability ?? throw new ArgumentNullException(nameof(ability));
            SelectedTargets = PawnLists.CopyNonNull(selectedTargets, nameof(selectedTargets),
                "Пустой элемент в выбранных целях запуска.");
            CallerData = callerData;
        }

        /// <summary>Способность</summary>
        public TraitInstance Ability { get; }

        /// <summary>Пешка-владелец способности</summary>
        public BasePawn Owner => Ability.Owner;

        /// <summary>Выбранные цели запуска</summary>
        public IReadOnlyList<BasePawn> SelectedTargets { get; }

        /// <summary>Данные спрашивающего; непрозрачны</summary>
        public object CallerData { get; }

        /// <summary>
        /// Вид расчёта: бой или проба. Со второго вопроса план пробы читает поля в слотах превью; на шаге 0 — настоящие
        /// значения: слоты ещё не сброшены. У запуска, поставленного логикой изнутри пробы, — слоты и на шаге 0
        /// </summary>
        public CalculationKind Kind { get; }

        /// <summary>Номер шага: сколько шагов уже поставлено (с 0)</summary>
        public int StepIndex { get; internal set; }

        /// <summary>Корень первого шага; до постановки первого шага — null</summary>
        public RootView FirstRoot { get; internal set; }

        /// <summary>Корень прошлого шага; до постановки первого шага — null</summary>
        public RootView PreviousRoot { get; internal set; }
    }
}
