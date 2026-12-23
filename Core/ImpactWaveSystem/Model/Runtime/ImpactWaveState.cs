using System;
using System.Collections.Generic;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.ImpactWaveSystem.Config;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.Core.ImpactWaveSystem.Model.Runtime
{
    /// <summary>
    /// Статическое состояние оркестратора: вид чтения, фаза кадра, занятость, очередь ожидающих корней, сбой, отметка начала среза, снимок лимитов. Только данные — пишет и сбрасывает их контроллер расчёта; вид чтения пишет
    /// область чтения, фазу кадра — расчёт кадра.
    /// </summary>
    internal static class ImpactWaveState
    {
        /// <summary>
        /// По какому виду расчёта сейчас читаются и пишутся поля и счётчики. Пишет только область чтения
        /// (<c>CalculationScope</c>), сбрасывает контроллер расчёта вместе с остальным состоянием. На паузе между кадрами
        /// приложения область закрыта — обычный вид.
        /// </summary>
        internal static CalculationKind ReadKind;

        /// <summary>
        /// Поля и счётчики читаются и пишутся через слоты превью — единственное место, где вид чтения превращается в это
        /// решение. Новый вид расчёта пересматривает его здесь.
        /// </summary>
        internal static bool IsPreviewRead => ReadKind == CalculationKind.Preview;

        /// <summary>
        /// Фаза идущего кадра. Пишет расчёт кадра (<c>ImpactFrameController</c>), сбрасывает контроллер расчёта вместе с
        /// остальным состоянием. Читают операции записи в накопитель поля
        /// (<c>ImpactFieldController</c>): отказ записи в нулевой накопитель в фазе реакций и фиксация правок
        /// только внутри кадра.
        /// </summary>
        internal static FramePhase Phase;

        /// <summary>
        /// Кадр идёт: исполняются его капсулы или реакции. Подготовка и закрытие кадра сюда не входят. Кадр, сорванный
        /// исключением, не идёт, хотя фаза после него остаётся поднятой до сброса состояния.
        /// </summary>
        internal static bool IsInFrame => FaultCause == null && Phase != FramePhase.OutsideFrame;

        /// <summary>
        /// Почему коду вне расчёта сейчас нельзя открыть область превью или сбросить слоты: система в сбое либо идёт кадр.
        /// <c>null</c> — можно.
        /// </summary>
        internal static string PreviewRefusal =>
            FaultCause != null ? "the system is faulted" : IsInFrame ? "a frame is being computed" : null;

        /// <summary>
        /// Занятость: идёт корень или очередь не пуста — в том числе в кадре ожидания первого асинхронного корня.
        /// Экземпляр один на домен; владелец назначается контроллером один раз, сброс — записью значения, без
        /// пересоздания.
        /// </summary>
        internal static readonly BoolData Busy = new BoolData(false);

        /// <summary>
        /// Идёт оповещение о простое: синхронный вызов отклоняется, чтобы расчёт не прошёл внутри рассылки.
        /// </summary>
        internal static bool NotifyingIdle;

        /// <summary>
        /// Причина сбоя: исключение капсулы или реакции, прервавшее разбор; <c>null</c> — сбоя нет. Состояние не
        /// восстановлено; до снятия сбоя или старта следующей сессии вызовы отклоняются громко, исключение отказа несёт
        /// эту причину.
        /// </summary>
        internal static Exception FaultCause;

        /// <summary>
        /// Идёт вход в сбой: ожидающие корни завершаются исключением, затем рассылается оповещение; разбор ещё не вернул
        /// исключение владельцу корня — снятие сбоя в это время отклоняется.
        /// </summary>
        internal static bool EnteringFault;

        /// <summary>Ожидающие корни в порядке поступления.</summary>
        internal static readonly LinkedList<ImpactRoot> Queue = new LinkedList<ImpactRoot>();

        /// <summary>Отметка начала текущего среза бюджета — непрозрачное значение драйвера.</summary>
        internal static long SliceStart;

        /// <summary>Снимок лимитов цепочки, полученный от драйвера при подключении.</summary>
        internal static ImpactLimits Limits;
    }
}
