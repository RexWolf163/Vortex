using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Unity.UI.TweenerSystem
{
    /// <summary>
    /// Логика изменения параметра
    /// </summary>
    [Serializable, HideReferenceObjectPicker, ClassLabel("@ClassName")]
    public abstract class TweenLogic
    {
        /// <summary>
        /// Задержка анимации в секундах
        /// </summary>
        [InfoBox("Задержка анимации в секундах для Forward")] [SerializeField]
        protected float offset;

        /// <summary>
        /// Задержка анимации в секундах для Back
        /// </summary>
        [InfoBox("Задержка анимации в секундах для Back")] [SerializeField]
        protected float offsetBack;

        [SerializeField] protected TweenPreset preset;

        private UniTask _tweenTask;
        private bool _isForward;
        private float _progress;
        private DateTime _startTween;
        private Action _onComplete;
        private bool _isDead = false;

        private CancellationTokenSource _cts;
        private CancellationToken Token => (_cts ??= new CancellationTokenSource()).Token;

        protected internal virtual void Init()
        {
            _isDead = false;
            _isForward = false;
            _progress = 0f;
            var eased = preset.curve.Evaluate(0f);
            SetValue(eased);
            if (preset.offOnStartPoint)
                SwitchOff();
        }

        protected internal virtual void DeInit()
        {
            _isDead = true;
            if (_cts == null) return;
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
            _tweenTask = default;
            _onComplete = null;
        }

        protected internal virtual void Forward(bool skip = false)
        {
            if (_isDead)
                return;

            if (!skip)
            {
                if (preset.offOnStartPoint)
                    SwitchOn();
                if (_isForward)
                    return;
                _isForward = true;
                if (_tweenTask.Status == UniTaskStatus.Pending)
                    // Реверс на лету: продолжаем от текущего _progress до конца. Старт сдвигаем так, чтобы
                    // «прошедшая» часть равнялась _progress*duration — остаток доигрывается с той же скоростью
                    // и без скачка (раньше зеркалилось вокруг старта → возврат шёл за duration−2·elapsed).
                    _startTween = DateTime.UtcNow.AddSeconds(-_progress * preset.duration + offset);
                else
                {
                    _startTween = DateTime.UtcNow.AddSeconds(offset);
                    _tweenTask = Tween(Token);
                }
            }
            else
            {
                if (_cts != null)
                {
                    _cts.Cancel();
                    _cts.Dispose();
                    _cts = null;
                }

                _tweenTask = default;
                _isForward = true;
                _progress = 1f;
                var eased = preset.curve.Evaluate(1f);
                SetValue(eased);
                OnEnd();
                if (preset.offOnEndPoint)
                    SwitchOff();
                else if (preset.offOnStartPoint)
                    SwitchOn();
            }
        }


        protected internal virtual void Back(bool skip = false)
        {
            if (_isDead)
                return;

            if (!skip)
            {
                if (preset.offOnEndPoint)
                    SwitchOn();
                if (!_isForward)
                    return;
                _isForward = false;
                if (_tweenTask.Status == UniTaskStatus.Pending)
                    // Реверс на лету: продолжаем от текущего _progress до нуля. «Прошедшая» часть в обратном
                    // направлении = (1 − _progress)*duration, поэтому остаток (_progress) доигрывается с той же
                    // скоростью и без скачка (раньше возврат шёл за duration−2·elapsed — быстрее «остатка»).
                    _startTween = DateTime.UtcNow.AddSeconds(-(1 - _progress) * preset.duration + offsetBack);
                else
                {
                    _startTween = DateTime.UtcNow.AddSeconds(offsetBack);
                    _tweenTask = Tween(Token);
                }
            }
            else
            {
                if (_cts != null)
                {
                    _cts.Cancel();
                    _cts.Dispose();
                    _cts = null;
                }

                _tweenTask = default;
                _isForward = false;
                _progress = 0f;
                var eased = preset.curve.Evaluate(0f);
                SetValue(eased);
                OnStart();
                if (preset.offOnStartPoint)
                    SwitchOff();
                else if (preset.offOnEndPoint)
                    SwitchOn();
            }
        }

        protected internal virtual void Pulse()
        {
            if (_isDead)
                return;

            if (preset.offOnStartPoint)
                SwitchOn();
            if (_isForward)
            {
                if (_tweenTask.Status == UniTaskStatus.Pending)
                {
                    _onComplete = () => Back();
                    return;
                }

                Back();
                return;
            }

            Forward();
            _onComplete = () => Back();
        }

        /// <summary>
        /// Мгновенно ставит логику в точку <paramref name="progress"/> (0…1) без времени: гасит идущий твин,
        /// выставляет значение по кривой пресета. На концах работают флаги выключения пресета.
        /// Задержки и длительность пресета не учитываются; <c>OnStart</c>/<c>OnEnd</c> и отложенное продолжение
        /// <see cref="Pulse"/> не вызываются.
        /// </summary>
        /// <remarks>
        /// Для логик, которыми управляют по значению (<c>FloatDataTweener</c>). Поведение
        /// <see cref="Forward"/>/<see cref="Back"/> после постановки в промежуточную точку вне контракта: анимация
        /// идёт от конца, а не от точки. Отменённое продолжение прошлого твина сдвигает внутренний прогресс к концу,
        /// но значение не пишет — следующий вызов ставит точку заново.
        /// </remarks>
        internal void SetProgress(float progress)
        {
            if (_isDead)
                return;

            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }

            _tweenTask = default;
            _onComplete = null;

            progress = Mathf.Clamp01(progress);
            _progress = progress;
            _isForward = progress >= 1f;
            SetValue(preset.curve.Evaluate(progress));

            if (progress <= 0f && preset.offOnStartPoint || progress >= 1f && preset.offOnEndPoint)
                SwitchOff();
            else if (preset.offOnStartPoint || preset.offOnEndPoint)
                SwitchOn();
        }

        protected string ClassName => GetType().Name;

        protected abstract void SetValue(float value);

        protected abstract void SwitchOn();
        protected abstract void SwitchOff();

        private async UniTask Tween(CancellationToken token)
        {
            try
            {
                while (_progress > 0 && !_isForward || _progress < 1 && _isForward)
                {
                    if (_isDead)
                        return;

                    if (token.IsCancellationRequested)
                    {
                        _progress = _isForward ? 1 : 0;
                        return;
                    }

                    if (preset.duration > 0)
                    {
                        var progress =
                            Mathf.Clamp01((float)(DateTime.UtcNow - _startTween).TotalSeconds / preset.duration);
                        _progress = _isForward ? progress : 1 - progress;
                    }
                    else
                    {
                        _progress = _isForward ? 1 : 0;
                    }

                    var eased = preset.curve.Evaluate(_progress);
                    SetValue(eased);

                    await UniTask.Yield();
                }

                // Токен проверяется в теле цикла, но выход по условию while его минует: skip-Back/Forward отменяет
                // токен и сам выставляет _progress в конец → на возобновлении условие сразу ложно, и цикл
                // выходит ШТАТНО. Без проверки здесь осиротевшее продолжение финализировало бы повторно
                // (второй OnStart/OnEnd, SwitchOff, _onComplete) — в т.ч. на уже разрушенном носителе после
                // завершения миниигры. Отменённый токен = финализацию уже сделал вызвавший skip, нам — выйти.
                if (_isDead || token.IsCancellationRequested)
                    return;

                _tweenTask = default;

                // Финализируем ТОЛЬКО ЧТО доигранное направление ДО _onComplete: продолжение (напр. Back в
                // Pulse) внутри _onComplete меняет _isForward и запускает следующий твин. Если делать это после
                // — на конце Forward сработал бы OnStart и SwitchOff по offOnStartPoint (гасил бы объект в точке
                // Forward-конца), и обратный твин шёл бы на выключенном объекте (резко, offsetBack невидим).
                if (_isForward)
                    OnEnd();
                else
                    OnStart();
                if (!_isForward && preset.offOnStartPoint || _isForward && preset.offOnEndPoint)
                    SwitchOff();

                var action = _onComplete;
                _onComplete = null;
                action?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>
        /// Болванка под заполнение в наследнике для специфической логике в точке начала
        /// </summary>
        protected virtual void OnStart()
        {
        }

        /// <summary>
        /// Болванка под заполнение в наследнике для специфической логике в точке конца
        /// </summary>
        protected virtual void OnEnd()
        {
        }

#if UNITY_EDITOR
        [Button("Back", ButtonSizes.Large), HorizontalGroup("testButtons")]
        private void BackTest()
        {
            if (Application.isPlaying)
                Back();
            else
                Back(true);
        }

        [Button("Forward", ButtonSizes.Large), HorizontalGroup("testButtons")]
        private void ForwardTest()
        {
            if (Application.isPlaying)
                Forward();
            else
                Forward(true);
        }

        [Button("Pulse", ButtonSizes.Large), HorizontalGroup("testButtons"), HideInEditorMode]
        private void PulseTest() => Pulse();
#endif
    }
}