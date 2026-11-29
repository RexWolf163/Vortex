#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Diagnostics;
using System.IO;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Config;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Model;
using Debug = UnityEngine.Debug;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock
{
    /// <summary>
    /// Одна попытка мока: состояние, план, секундомер, прогресс, результат — и её ход: проверка файлов
    /// тела при запуске, отсчёт задержки и передачи при опросе, результат по плану с проверкой лимита ответа,
    /// прерывание, сохранение файла ответа, освобождение.
    /// </summary>
    /// <remarks>
    /// Своего тика нет: попытку опрашивает ядро, и переход в «готова» происходит в опросе
    /// <see cref="IsDone"/>. Отсутствующий файл тела сильнее плана — даже офлайна и «не отвечать».
    /// Тело ответа держится в памяти: на путь приёмника оно пишется только сохранением файла ответа.
    /// Таймаут ведёт ядро.
    /// </remarks>
    internal sealed class MockAttempt : INetworkAttempt
    {
        private const string LogTag = nameof(MockAttempt);

        private readonly PreparedAttempt _attempt;
        private readonly MockAttemptPlan _plan;
        private readonly Stopwatch _clock = new();

        private AttemptState _state = AttemptState.Created;
        private AttemptResult _result;
        private float _progress;

        /// <summary>Создать попытку по плану. Ничего не запускает.</summary>
        internal MockAttempt(PreparedAttempt attempt, MockAttemptPlan plan)
        {
            _attempt = attempt;
            _plan = plan;
        }

        /// <inheritdoc/>
        public float UploadProgress => _progress;

        /// <inheritdoc/>
        public float DownloadProgress => _progress;

        /// <inheritdoc/>
        public bool IsDone
        {
            get
            {
                Advance();
                return _result != null;
            }
        }

        /// <inheritdoc/>
        public AttemptResult Result => _result;

        /// <inheritdoc/>
        public void Run()
        {
            if (_state != AttemptState.Created)
                throw Fail($"запуск попытки в состоянии {_state} — попытка запускается один раз.");

            var body = _attempt.Body;
            for (var i = 0; i < body.Count; i++)
            {
                if (body[i].FilePath == null || File.Exists(body[i].FilePath))
                    continue;
                Complete(AttemptResult.Failed(AttemptError.BodyFileMissing, $"Мок: файл сегмента тела №{i + 1} не найден."));
                return;
            }

            _state = AttemptState.Running;
            _clock.Start();
        }

        /// <inheritdoc/>
        public void Abort()
        {
            if (_state != AttemptState.Created && _state != AttemptState.Running)
                return;
            Complete(AttemptResult.Failed(AttemptError.Network, "Мок: попытка прервана."));
        }

        /// <inheritdoc/>
        public bool SaveResponseFile(out string error)
        {
            if (_state != AttemptState.Done || _result.FilePath == null)
                throw Fail($"сохранение файла ответа в состоянии {_state} или без файла-приёмника.");
            return ResponseFileController.SaveFromBytes(_plan.Body, _result.FilePath, out error);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _clock.Stop();
            _state = AttemptState.Disposed;
        }

        private void Advance()
        {
            if (_state != AttemptState.Running || _plan.Kind == MockReactionKind.NoResponse)
                return;

            var elapsed = (float)_clock.Elapsed.TotalSeconds;
            if (elapsed < _plan.Delay)
                return;

            _progress = _plan.TransferDuration > 0f
                ? Math.Min(1f, (elapsed - _plan.Delay) / _plan.TransferDuration)
                : 1f;
            if (_progress < 1f)
                return;

            Complete(BuildResult());
        }

        private AttemptResult BuildResult()
        {
            if (_plan.Kind == MockReactionKind.TransportError)
                return AttemptResult.Failed(AttemptError.Network, $"Мок: транспортная ошибка ({_plan.Source}).");
            if (_plan.Body.LongLength > _attempt.ResponseSizeLimit)
                return AttemptResult.Failed(AttemptError.ResponseSizeExceeded,
                    $"Мок: тело ответа {_plan.Body.LongLength} байт больше лимита {_attempt.ResponseSizeLimit}.");

            var code = _plan.StatusCode;
            if (_attempt.ResponseFilePath != null && code >= 200 && code <= 299)
                return AttemptResult.Response(code, _plan.Headers, null, _attempt.ResponseFilePath);
            return AttemptResult.Response(code, _plan.Headers, _plan.Body.Length == 0 ? null : _plan.Body, null);
        }

        private void Complete(AttemptResult result)
        {
            _clock.Stop();
            _result = result;
            _progress = 1f;
            _state = AttemptState.Done;
        }

        private static Exception Fail(string message)
        {
            var text = $"[{LogTag}] {message}";
            Debug.LogError(text);
            return new InvalidOperationException(text);
        }
    }
}
#endif
