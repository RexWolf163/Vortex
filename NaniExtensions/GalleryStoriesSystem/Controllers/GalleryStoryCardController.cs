using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.NaniExtensions.Core;
using Vortex.NaniExtensions.GalleryStoriesSystem.Models;

namespace Vortex.NaniExtensions.GalleryStoriesSystem.Controllers
{
    /// <summary>
    /// Контроллер воспроизведения сюжетных карточек: единственный исполнитель показа и скрытия сюжета карточки пакета.
    /// Текущая карточка одна на всю игру — Naninovel играет один сценарий.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Вызывается только моделью карточки; сам <c>card.Hide()</c> не вызывает. Вход синхронный, асинхронный запуск
    /// сценария идёт внутри — как стандартный запуск: если Naninovel занят (<see cref="NaniWrapper.NaniIsPlaying"/>),
    /// дождаться подтверждённого останова (<see cref="NaniWrapper.OnNaniStop"/>, по событию, не опросом), затем шлюз
    /// <see cref="NaniWrapper.PlayScript"/>. Чужой играющий сценарий (сюжет игры) показ не прерывает; показ другой
    /// карточки пакета закрывается, как по «Скрыть».
    /// </para>
    /// <para>
    /// «Сброс сцены» — <see cref="NaniWrapper.ResetNani"/> (звук, фоны, персонажи, принтеры, выбор), затем
    /// <c>ScriptPlayer.ResetService()</c> (останов и сброс плеера) и очистка стека возвратов <c>@gosub</c>. Перед
    /// запуском он идёт внутри шлюза, когда плеер уже свободен; при скрытии своего и при закрытии прежнего показа
    /// новым — сразу.
    /// </para>
    /// <para>
    /// «Свой» сценарий карточки: пока идёт запуск (в том числе ожидание плеера) — карточка текущая; после старта —
    /// карточка текущая, корень цепочки (<see cref="NaniWrapper.ChainRootScript"/>) равен пути её запуска и Naninovel
    /// играет (в том числе ждёт выбора).
    /// Переходы <c>@goto</c>/<c>@gosub</c> внутри сценария — свои. Не отличим от своего сценарий, запущенный в обход
    /// шлюза, и сценарий с тем же путём, запущенный через шлюз другим кодом.
    /// </para>
    /// <para>
    /// Границы: ожидание плеера не ограничено временем и сменой сессии — сюжет, ждущий ввода или выбора, держит показ;
    /// показ, дождавшийся плеера после новой игры, загрузки сейва или выхода в меню, стартует уже там. Ожидание держится
    /// на <see cref="NaniWrapper.OnNaniStop"/>: пока <c>NaniWrapper</c> не подписан на плеер (до первого
    /// <see cref="NaniWrapper.ResetNani"/>), останов не оповещается — показ ждёт до первого оповещённого останова.
    /// Загрузка сейва или новая игра в окне «загрузка → старт» своего запуска отбирает шлюз запуска: сценарий карточки
    /// не запускается (граница сессии), показ закрывается.
    /// </para>
    /// </remarks>
    internal static class GalleryStoryCardController
    {
        private const string LogTag = "[GalleryStoryCardController]";

        private enum Phase
        {
            None,
            Waiting,
            Starting,
            Playing
        }

        /// <summary>Текущая карточка (слот показа).</summary>
        private static GalleryStoryCard _card;

        /// <summary>Путь, с которым запущен сценарий текущей карточки.</summary>
        private static string _path;

        private static Phase _phase;

        /// <summary>Отмена ожидания шлюза; ссылка служит поколением запуска. Есть только в фазе запуска.</summary>
        private static CancellationTokenSource _cts;

        /// <summary>
        /// Показать сюжет карточки: закрыть прежний показ другой карточки, как по «Скрыть» (ожидание и запуск
        /// отменяются, играющий её сценарий останавливается), дождаться свободного Naninovel и запустить сценарий
        /// карточки со сбросом сцены. Своя карточка уже ждёт, запускается или играет — ничего. Пустой (или из пробелов)
        /// путь и неготовый Naninovel — ошибка в лог, ничего не меняется.
        /// </summary>
        /// <param name="card">Карточка, вызвавшая показ.</param>
        internal static void Show(GalleryStoryCard card)
        {
            var path = card.ScriptPath;
            if (string.IsNullOrWhiteSpace(path))
            {
                Debug.LogError($"{LogTag} Карточка «{card.Name}»: путь сценария не задан — сюжет не запущен.");
                return;
            }

            if (!Naninovel.Engine.Initialized)
            {
                Debug.LogError($"{LogTag} Карточка «{card.Name}»: Naninovel не готов — сюжет «{path}» не запущен.");
                return;
            }

            if (ReferenceEquals(_card, card))
            {
                // Своя ждёт: останов мог не прийти (смена сессии при видимом выборе) — перепроверить плеер.
                if (_phase == Phase.Waiting)
                {
                    if (!NaniWrapper.NaniIsPlaying())
                        Start();
                    return;
                }

                // Своя запускается или играет: перезапуск прервал бы её сценарий.
                if (_phase == Phase.Starting || IsOwnPlaying())
                    return;
            }

            // Прежний показ закрывается, как по «Скрыть»: ожидание и запуск отменяются (вошедший в шлюз запуск остановит
            // своё продолжение, его останов освободит плеер для нового); играющий свой сценарий останавливается сбросом
            // сцены — плеер свободен, новый стартует сразу.
            var stopPrevious = _phase == Phase.Playing && IsOwnPlaying();
            Clear();
            if (stopPrevious)
                StopScene();

            // Всё состояние — до запуска: подготовка внутри шлюза может синхронно поднять чужие события.
            _card = card;
            _path = path;
            _phase = Phase.Waiting;
            NaniWrapper.OnNaniStop -= OnNaniStop;
            NaniWrapper.OnNaniStop += OnNaniStop;

            // Стандартный запуск: играющий сценарий не прерывается — ждать подтверждённого останова (OnNaniStop).
            if (!NaniWrapper.NaniIsPlaying())
                Start();
        }

        /// <summary>
        /// Скрыть сюжет карточки: прервать её запуск или остановить свой сценарий со сбросом сцены. Карточка не текущая —
        /// ничего не меняется, к Naninovel обращения нет.
        /// </summary>
        /// <param name="card">Карточка, вызвавшая скрытие.</param>
        internal static void Hide(GalleryStoryCard card)
        {
            if (!ReferenceEquals(_card, card))
                return;

            var own = _phase == Phase.Playing && IsOwnPlaying();
            // Ожидание плеера — снимается; запуск — отмена ожидания шлюза, вошедший в шлюз запуск остановит продолжение
            // после загрузки.
            Clear();
            if (own)
                StopScene();
        }

        private static async UniTaskVoid RunAsync(GalleryStoryCard card, string path, CancellationTokenSource cts)
        {
            var entered = false;
            try
            {
                await NaniWrapper.PlayScript(path, () =>
                {
                    // Отменённый запуск может войти в шлюз — он не трогает плеер.
                    ThrowIfStale(cts);
                    entered = true;
                    StopScene();
                    // Подготовка могла синхронно поднять чужие события, а их подписчик — вытеснить этот запуск.
                    ThrowIfStale(cts);
                }, cts.Token);
            }
            catch (OperationCanceledException) when (!ReferenceEquals(_cts, cts))
            {
                return;
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogTag} Карточка «{card.Name}»: сбой запуска сюжета «{path}».");
                Debug.LogException(e);
            }

            if (!ReferenceEquals(_cts, cts))
            {
                // Скрыта или вытеснена во время загрузки: вошедший запуск останавливается, если стартовал.
                if (entered && Naninovel.Engine.Initialized && IsRoot(path))
                    StopScene();
                return;
            }

            _cts = null;
            cts.Dispose();
            if (!entered)
            {
                Clear();
                return;
            }

            _phase = Phase.Playing;
            // Обрыв запуска загрузкой или выходом из сессии мог не дать OnNaniStop.
            if (!IsOwnPlaying())
                Clear();
        }

        private static void ThrowIfStale(CancellationTokenSource cts)
        {
            if (!ReferenceEquals(_cts, cts))
                throw new OperationCanceledException();
        }

        /// <summary>
        /// Запуск на свободном плеере. Вызывать сразу после проверки <see cref="NaniWrapper.NaniIsPlaying"/> без
        /// <c>await</c> между ними: тогда шлюз захватывается синхронно и чужой запуск не встанет между проверкой и
        /// сбросом сцены.
        /// </summary>
        private static void Start()
        {
            var cts = new CancellationTokenSource();
            _phase = Phase.Starting;
            _cts = cts;
            RunAsync(_card, _path, cts).Forget();
        }

        private static void OnNaniStop()
        {
            switch (_phase)
            {
                case Phase.Waiting:
                    // Подтверждённый останов — плеер освободился (как ждёт WaitStopNaniScript: по событию, не опросом).
                    if (Naninovel.Engine.Initialized && !NaniWrapper.NaniIsPlaying())
                        Start();
                    return;
                case Phase.Playing:
                    if (!IsOwnPlaying())
                        Clear();
                    return;
                default:
                    // До старта посторонний останов показ не снимает.
                    return;
            }
        }

        private static bool IsOwnPlaying() =>
            Naninovel.Engine.Initialized && _path != null && IsRoot(_path) && NaniWrapper.NaniIsPlaying();

        private static bool IsRoot(string path) =>
            string.Equals(NaniWrapper.ChainRootScript, path, StringComparison.OrdinalIgnoreCase);

        private static void StopScene()
        {
            // Сначала сцена: при видимом выборе останов плеера иначе не засчитается и OnNaniStop не придёт.
            NaniWrapper.ResetNani();
            NaniWrapper.ScriptPlayer.ResetService();
            // Возвраты прошлых @gosub увели бы @return сценария карточки в чужой сценарий.
            NaniWrapper.ScriptPlayer.GosubReturnSpots.Clear();
        }

        private static void Clear()
        {
            NaniWrapper.OnNaniStop -= OnNaniStop;
            var cts = _cts;
            _cts = null;
            _card = null;
            _path = null;
            _phase = Phase.None;
            if (cts == null)
                return;
            cts.Cancel();
            cts.Dispose();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => Clear();
    }
}
