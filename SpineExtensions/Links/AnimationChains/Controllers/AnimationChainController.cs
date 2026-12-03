using Spine;
using UnityEngine;
using Vortex.SpineExtensions.Links.AnimationChains.Model;
using Animation = Spine.Animation;
using AnimationState = Spine.AnimationState;

namespace Vortex.SpineExtensions.Links.AnimationChains.Controllers
{
    /// <summary>
    /// Однократный запуск перехода <see cref="AnimationChain"/> на канале её скелета. Проверяет готовность и при отказе
    /// пишет ошибку в лог, не трогая канал; выбирает вход по текущей записи канала; ставит вход и следом в очередь —
    /// целевую со стартом строго по окончании входа (смешивание — после, по настройкам скелета), либо сразу целевую.
    /// После постановки канал отпускается: состояния, подписок и отмены нет. Перехват канала до старта целевой
    /// (внешний <c>SetAnimation</c> / <c>SetEmptyAnimation</c> / <c>ClearTrack</c>) штатно убирает её из очереди Spine.
    ///
    /// <c>SetAnimation</c> входа синхронно рассылает события Spine — до постановки целевой. Если обработчик в этот момент
    /// меняет канал (в том числе <c>AddAnimation</c> или вложенный запуск), целевая не ставится: побеждает вложенный.
    /// Запуск из обработчика <c>Start</c> записи того же канала, который снова ставит ту же анимацию, не завершается —
    /// ошибка потребителя
    /// </summary>
    public static class AnimationChainController
    {
        private const string LogTag = "[AnimationChain]";

        /// <summary>
        /// Запуск с входом: вход выбирается по текущей анимации канала (первая строка с совпавшим условием, иначе вход
        /// по умолчанию); пустой вход — сразу целевая
        /// </summary>
        public static void Play(this AnimationChain chain)
        {
            if (!TryPrepare(chain, out var state, out var target))
                return;

            var channel = chain.Channel;
            var incomingName = SelectIncoming(chain, SpineCompat.GetTrack(state, channel));
            if (string.IsNullOrEmpty(incomingName))
            {
                SetTarget(state, chain, target);
                return;
            }

            var incoming = state.Data.SkeletonData.FindAnimation(incomingName);
            if (incoming == null)
            {
                LogError(chain, $"анимации входа «{incomingName}» нет в скелете");
                return;
            }

            var entry = state.SetAnimation(channel, incoming, false);
            // Рассылка событий внутри SetAnimation могла перехватить канал. Запись из пула может вернуться
            // под другую анимацию, поэтому сверяется и анимация, а не только ссылка
            if (SpineCompat.GetTrack(state, channel) != entry || entry.Next != null || entry.Animation != incoming)
                return;

            // Задержка > 0 берётся Spine как есть: целевая стартует по окончании входа, а не раньше на время смешивания
            state.AddAnimation(channel, target, chain.Loop, incoming.Duration);
        }

        /// <summary>
        /// Запуск сразу целевой (без входа; смешивание — по настройкам скелета)
        /// </summary>
        public static void PlayInstant(this AnimationChain chain)
        {
            if (TryPrepare(chain, out var state, out var target))
                SetTarget(state, chain, target);
        }

        /// <summary>
        /// Проверка готовности: скелет назначен и жив, есть состояние анимации, канал не отрицательный, целевая задана
        /// и есть в скелете. При отказе — ошибка в лог
        /// </summary>
        private static bool TryPrepare(AnimationChain chain, out AnimationState state, out Animation target)
        {
            state = null;
            target = null;

            if (chain.Skeleton == null)
            {
                LogError(chain, "скелет не назначен или уничтожен");
                return false;
            }

            state = SpineCompat.GetAnimationState(chain.Skeleton);
            if (state == null)
            {
                LogError(chain, "у скелета нет состояния анимации (компонент без анимации или данные не загружены)");
                return false;
            }

            if (chain.Channel < 0)
            {
                LogError(chain, "канал отрицательный");
                return false;
            }

            if (string.IsNullOrEmpty(chain.Target))
            {
                LogError(chain, "целевая анимация не задана");
                return false;
            }

            target = state.Data.SkeletonData.FindAnimation(chain.Target);
            if (target != null)
                return true;

            LogError(chain, "целевой анимации нет в скелете");
            return false;
        }

        /// <summary>
        /// Вход по текущей записи канала: пустой канал (нет записи или служебная пустая анимация) — вход по умолчанию
        /// без просмотра строк; иначе первая строка с непустым условием, равным имени текущей анимации; не нашлась —
        /// вход по умолчанию
        /// </summary>
        private static string SelectIncoming(AnimationChain chain, TrackEntry current)
        {
            if (current == null || current.IsEmptyAnimation)
                return chain.DefaultIncoming;

            var currentName = current.Animation.Name;
            var entries = chain.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var condition = entries[i].Condition;
                if (!string.IsNullOrEmpty(condition) && condition == currentName)
                    return entries[i].Incoming;
            }

            return chain.DefaultIncoming;
        }

        /// <summary>Целевая — сразу на канал, очередь канала сбрасывается</summary>
        private static void SetTarget(AnimationState state, AnimationChain chain, Animation target) =>
            state.SetAnimation(chain.Channel, target, chain.Loop);

        /// <summary>
        /// Ошибка конфигурации: причина, целевая, канал, скелет. Держатель цепочке неизвестен — его находят по стеку
        /// вызова и по подсветке скелета (контекст лога)
        /// </summary>
        private static void LogError(AnimationChain chain, string reason)
        {
            var skeleton = chain.Skeleton;
            var skeletonName = skeleton != null ? skeleton.name : "—";
            Debug.LogError(
                $"{LogTag} {reason}. Целевая «{chain.Target}», канал {chain.Channel}, скелет «{skeletonName}».",
                skeleton != null ? skeleton : null);
        }
    }
}
