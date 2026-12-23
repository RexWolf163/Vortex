using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Bus
{
    /// <summary>
    /// Шина пакета черт: события запуска способностей для наблюдателей и вход хранителя сохранения. Команды черт и
    /// запуск — у исполнителя <see cref="TraitCommandController"/>, не здесь.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>События — для наблюдателей (интерфейс, журнал боя, ИИ). Итог своего запуска вызывающий берёт с
    /// возвращённого <see cref="AbilityLaunch"/>: по событиям одновременные запуски одной способности не различить, а
    /// обрыв (<see cref="LaunchOutcome.Aborted"/>) событий шины не даёт. Проба событий шины не даёт ни при каком исходе:
    /// запуска не было.</item>
    /// <item>Событие приходит после конечного исхода и оповещения <see cref="AbilityLaunch.OnFinished"/>: подписка из
    /// обработчика на «окончен» этого запуска не принимается.</item>
    /// <item>Подписчики отвечают за свои исключения: рассылка их не перехватывает. Исключение подписчика события,
    /// разосланного до возврата из запуска (отклонение, «конец» сразу), уходит вызвавшему запуск вместо запуска (под
    /// логикой — сбой её корня); «запуск завершён» после действия — громкий отказ в рассылке завершения действия
    /// основы: рассылка остальным обрывается, и другие запуски того же действия остаются навсегда «идёт». Живучесть
    /// подписчиков — забота потребителя событий.</item>
    /// <item>Исходы запуска по порядку — в описании <see cref="TraitCommandController.LaunchAbility"/>.</item>
    /// <item>Подписчики сбрасываются при загрузке подсистем (<c>SubsystemRegistration</c>) — подписываться позже
    /// (<c>AfterAssembliesLoaded</c>, <c>BeforeSceneLoad</c> и далее); подписчик-<c>MonoBehaviour</c> отписывается сам:
    /// статическое событие держит его живым.</item>
    /// </list>
    /// </remarks>
    public static class TraitsBus
    {
        /// <summary>
        /// Запуск отклонён до постановки шагов (<see cref="LaunchOutcome.Rejected"/>, причина —
        /// <see cref="AbilityLaunch.ReasonKey"/>): способность не действует, проверка запуска ответила «нет» или нарушила
        /// контракт, выбранные цели не из допустимых. Рассылается синхронно из вызова запуска, до возврата — в том числе
        /// под логикой, если запуск просила логика. Отклонённый запуск даёт ровно одно такое событие и ни одного
        /// «запуск завершён» — если подписчик «окончен» этого запуска не бросил исключение (громкий отказ: событие тогда
        /// не рассылается).
        /// </summary>
        public static event Action<AbilityLaunch> OnLaunchRejected;

        /// <summary>
        /// Запуск завершён — обычно (<see cref="LaunchOutcome.Completed"/>: план ответил «конец») или прерван
        /// (<see cref="LaunchOutcome.Interrupted"/>: способность сняли или отключили посреди запуска): в обоих случаях
        /// после завершения действия первого шага (при запуске из логики — всего действия логики-инициатора). Если план
        /// ответил «конец» сразу, шагов нет — событие разослано до возврата из вызова запуска. Ровно одно на завершённый
        /// или прерванный запуск, если подписчик «окончен» этого запуска не бросил исключение (громкий отказ: событие
        /// тогда не рассылается); оборванный (в том числе когда предел волны оборвал корень его действия) и навсегда идущий
        /// (сбой корня его действия, план без «конца») запуск событий не даёт.
        /// </summary>
        public static event Action<AbilityLaunch> OnLaunchCompleted;

        /// <summary>
        /// Снимок черт пешки в порядке подключения — только при пустой очереди ImpactWave; призраков в нём нет
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <returns>Новый список снимков; null — отказ (ошибка в лог)</returns>
        public static IReadOnlyList<TraitSnapshot> TakeSnapshot(BasePawn pawn) =>
            TraitSaveController.TakeSnapshot(pawn);

        /// <summary>
        /// Восстановление черт на пешку без черт, вне расчёта и до подготовки пешки: по порядку снимков, сразу в
        /// сохранённом статусе. Пресета нет в Database — черта пропущена; ключа нет среди объявлений — значение
        /// отброшено; объявленного ключа нет в снимке — стартовое значение (предупреждения в лог). Исключение битого
        /// описания уходит вызывающему до любых изменений набора; исключение основы посреди заполнения — вызывающему, уже
        /// заполненные черты остаются — пешку восстановления выбросить
        /// </summary>
        /// <remarks>
        /// Вызывать, когда Database уже загружена: пакет её не ждёт и не проверяет. До загрузки в ней нет ни одного
        /// описания — пропущены будут все черты, а ответ останется true. О потере говорят только предупреждения в логе, и
        /// следующий снимок её закрепит
        /// </remarks>
        /// <param name="pawn">Пешка с пустым набором носителей</param>
        /// <param name="snapshots">Снимки</param>
        /// <returns>
        /// false — отказ до любых изменений набора пешки (ошибка в лог): расчёт идёт, набор не пуст, снимки битые
        /// (список или элемент null, статус не «действует» и не «отключён», пустой или повторный id, значения отсутствуют)
        /// — все снимки
        /// проверяются до первого заполнения
        /// </returns>
        public static bool Restore(BasePawn pawn, IReadOnlyList<TraitSnapshot> snapshots) =>
            TraitSaveController.Restore(pawn, snapshots);

        /// <summary>
        /// Разослать «запуск отклонён»; вызывает только исполнитель, последним шагом отказа — после
        /// <see cref="AbilityLaunch.CallOnFinished"/>
        /// </summary>
        /// <param name="launch">Отклонённый запуск</param>
        internal static void CallOnLaunchRejected(AbilityLaunch launch) => OnLaunchRejected?.Invoke(launch);

        /// <summary>
        /// Разослать «запуск завершён»; вызывает только исполнитель, последним шагом запуска — после
        /// <see cref="AbilityLaunch.CallOnFinished"/>
        /// </summary>
        /// <param name="launch">Завершённый или прерванный запуск</param>
        internal static void CallOnLaunchCompleted(AbilityLaunch launch) => OnLaunchCompleted?.Invoke(launch);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            OnLaunchRejected = null;
            OnLaunchCompleted = null;
        }
    }
}
