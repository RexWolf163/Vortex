using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Unity.NetworkSystem.Drivers.Uwr
{
    /// <summary>
    /// Одна попытка через UnityWebRequest: состояние, запрос Unity, временные файлы тела и ответа, прогресс,
    /// результат — и её ход: сборка тела и запроса при запуске, опрос со сверкой принятого и заявленного
    /// объёма с лимитом, перевод исхода Unity в результат ядра, прерывание, сохранение файла ответа,
    /// освобождение.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Своего тика нет: попытку опрашивает ядро, переход в «готова» происходит в опросе <see cref="IsDone"/>.
    /// При переходе запрос Unity сразу освобождается: результат от транспорта не зависит, временный файл
    /// ответа закрыт к моменту переноса. Таймаут ведёт ядро: встроенный таймаут Unity — 0.
    /// </para>
    /// <para>
    /// Тело с файловыми сегментами склеивается при запуске во временный файл и отправляется из него — синхронно.
    /// Сбой ввода-вывода при запуске — результат, не исключение: файла сегмента нет — «файл тела не найден»,
    /// прочее — ошибка сети. Ответ не-2xx при файле-приёмнике отдаётся в память, временный файл удаляется.
    /// </para>
    /// </remarks>
    internal sealed class UwrAttempt : INetworkAttempt
    {
        private const string LogTag = nameof(UwrAttempt);
        private const string ContentTypeHeader = "Content-Type";
        private const string UserAgentHeader = "User-Agent";
        private const string ContentLengthHeader = "Content-Length";

        private static readonly KeyValuePair<string, string>[] NoHeaders = new KeyValuePair<string, string>[0];

        private readonly PreparedAttempt _attempt;
        private readonly UwrRunFolder _folder;
        private readonly int? _redirectLimit;
        private readonly string _userAgent;

        private UnityWebRequest _request;
        private string _bodyFilePath;
        private string _responseFilePath;
        private AttemptState _state = AttemptState.Created;
        private AttemptResult _result;
        private float _uploadProgress;
        private float _downloadProgress;

        /// <summary>Создать попытку. Ничего не занимает.</summary>
        /// <param name="attempt">Подготовленная попытка ядра.</param>
        /// <param name="folder">Папка временных файлов запуска.</param>
        /// <param name="redirectLimit">Лимит редиректов. <c>null</c> — лимит задаёт браузер (WebGL).</param>
        /// <param name="userAgent">Свой <c>User-Agent</c>. <c>null</c> — не ставится.</param>
        internal UwrAttempt(PreparedAttempt attempt, UwrRunFolder folder, int? redirectLimit, string userAgent)
        {
            _attempt = attempt;
            _folder = folder;
            _redirectLimit = redirectLimit;
            _userAgent = userAgent;
        }

        /// <inheritdoc/>
        public float UploadProgress => _uploadProgress;

        /// <inheritdoc/>
        public float DownloadProgress => _downloadProgress;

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
                Complete(AttemptResult.Failed(AttemptError.BodyFileMissing, $"Файл сегмента тела №{i + 1} не найден."));
                return;
            }

            try
            {
                CreateRequest();
                _request.SendWebRequest();
                _state = AttemptState.Running;
            }
            catch (Exception exception) when (exception is FileNotFoundException || exception is DirectoryNotFoundException)
            {
                ReleaseAll();
                Complete(AttemptResult.Failed(AttemptError.BodyFileMissing,
                    $"Файл сегмента тела не найден при склейке: {exception.Message}"));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                ReleaseAll();
                Complete(AttemptResult.Failed(AttemptError.Network, $"Не удалось подготовить попытку: {exception.Message}"));
            }
            catch
            {
                ReleaseAll();
                throw;
            }
        }

        /// <inheritdoc/>
        public void Abort()
        {
            if (_state != AttemptState.Created && _state != AttemptState.Running)
                return;
            _request?.Abort();
            Complete(AttemptResult.Failed(AttemptError.Network, "Попытка прервана."));
        }

        /// <inheritdoc/>
        public bool SaveResponseFile(out string error)
        {
            if (_state != AttemptState.Done || _result.FilePath == null)
                throw Fail($"сохранение файла ответа в состоянии {_state} или без файла-приёмника.");
            return ResponseFileController.SaveFromFile(_responseFilePath, _result.FilePath, out error);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_state == AttemptState.Disposed)
                return;
            _request?.Abort();
            ReleaseAll();
            _state = AttemptState.Disposed;
        }

        private void CreateRequest()
        {
            _request = new UnityWebRequest(_attempt.Url, GetMethodName(_attempt.Method));
            _request.timeout = 0;
            if (_redirectLimit.HasValue)
                _request.redirectLimit = _attempt.ForbidRedirects ? 0 : _redirectLimit.Value;

            _request.uploadHandler = CreateUploadHandler();
            if (_attempt.ResponseFilePath != null)
            {
                _responseFilePath = _folder.NewFilePath();
                _request.downloadHandler = new DownloadHandlerFile(_responseFilePath) { removeFileOnAbort = true };
            }
            else
            {
                _request.downloadHandler = new DownloadHandlerBuffer();
            }

            foreach (var header in _attempt.Headers)
                _request.SetRequestHeader(header.Key, header.Value);
            if (_request.uploadHandler != null && _attempt.Headers.TryGetValue(ContentTypeHeader, out var contentType))
                _request.uploadHandler.contentType = contentType;
            if (_userAgent != null && !_attempt.Headers.ContainsKey(UserAgentHeader))
                _request.SetRequestHeader(UserAgentHeader, _userAgent);
        }

        // Только байты — из памяти; есть файловые сегменты — склейка во временный файл; пустое тело — без обработчика
        private UploadHandler CreateUploadHandler()
        {
            var body = _attempt.Body;
            var hasFiles = false;
            long length = 0;
            for (var i = 0; i < body.Count; i++)
            {
                if (body[i].FilePath != null)
                    hasFiles = true;
                else
                    length += body[i].Bytes.LongLength;
            }

            if (hasFiles)
            {
                _bodyFilePath = _folder.NewFilePath();
                using (var output = File.Create(_bodyFilePath))
                    for (var i = 0; i < body.Count; i++)
                    {
                        if (body[i].FilePath == null)
                        {
                            output.Write(body[i].Bytes, 0, body[i].Bytes.Length);
                            continue;
                        }

                        using var input = File.OpenRead(body[i].FilePath);
                        input.CopyTo(output);
                    }

                return new UploadHandlerFile(_bodyFilePath);
            }

            if (length == 0)
                return null;

            var bytes = new byte[length];
            long offset = 0;
            for (var i = 0; i < body.Count; i++)
            {
                Buffer.BlockCopy(body[i].Bytes, 0, bytes, (int)offset, body[i].Bytes.Length);
                offset += body[i].Bytes.LongLength;
            }

            return new UploadHandlerRaw(bytes);
        }

        // Только в «идёт»: прогресс, сверка объёма с лимитом, завершение. Повторный опрос готовой ничего не меняет
        private void Advance()
        {
            if (_state != AttemptState.Running)
                return;

            var request = _request;
            var limit = _attempt.ResponseSizeLimit;
            var declared = GetDeclaredLength(request);
            var received = request.downloadedBytes > long.MaxValue ? long.MaxValue : (long)request.downloadedBytes;

            _uploadProgress = Mathf.Clamp01(request.uploadProgress);
            _downloadProgress = declared > 0 ? Mathf.Clamp01((float)((double)received / declared)) : 0f;

            if (received > limit || (declared > limit && HasBody(request)))
            {
                request.Abort();
                Complete(AttemptResult.Failed(AttemptError.ResponseSizeExceeded,
                    $"Ответ больше лимита {limit} байт: приём прерван."));
                return;
            }

            if (!request.isDone)
                return;

            Complete(BuildResult(request));
        }

        private AttemptResult BuildResult(UnityWebRequest request)
        {
            var code = (int)request.responseCode;
            var outcome = request.result;
            var isResponse = code > 0 && (outcome == UnityWebRequest.Result.Success
                                          || outcome == UnityWebRequest.Result.ProtocolError
                                          || (code >= 300 && code <= 399));
            if (!isResponse)
                return AttemptResult.Failed(AttemptError.Network, request.error);

            IEnumerable<KeyValuePair<string, string>> headers =
                (IEnumerable<KeyValuePair<string, string>>)request.GetResponseHeaders() ?? NoHeaders;

            if (_attempt.ResponseFilePath == null)
            {
                var data = request.downloadHandler.data;
                return AttemptResult.Response(code, headers, data != null && data.Length > 0 ? data : null, null);
            }

            if (code >= 200 && code <= 299)
                return AttemptResult.Response(code, headers, null, _attempt.ResponseFilePath);

            // Тело ошибки — в память: ядро сохраняет файл только при успехе, а тело нужно потребителю
            ReleaseRequest();
            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(_responseFilePath);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                DeleteFile(ref _responseFilePath);
                return AttemptResult.Failed(AttemptError.Network, $"Не удалось прочитать тело ответа: {exception.Message}");
            }

            DeleteFile(ref _responseFilePath);
            return AttemptResult.Response(code, headers, bytes.Length > 0 ? bytes : null, null);
        }

        // Заявленная длина описывает тело, только если тело есть: не HEAD, код известен и не 1xx, 204, 304
        private bool HasBody(UnityWebRequest request)
        {
            var code = request.responseCode;
            return _attempt.Method != QueryMethod.Head && code >= 200 && code != 204 && code != 304;
        }

        private static long GetDeclaredLength(UnityWebRequest request)
        {
            var value = request.GetResponseHeader(ContentLengthHeader);
            return value != null && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var length)
                ? length
                : -1;
        }

        private void Complete(AttemptResult result)
        {
            ReleaseRequest();
            _result = result;
            _uploadProgress = 1f;
            _downloadProgress = 1f;
            _state = AttemptState.Done;
        }

        private void ReleaseRequest()
        {
            _request?.Dispose();
            _request = null;
        }

        private void ReleaseAll()
        {
            ReleaseRequest();
            DeleteFile(ref _bodyFilePath);
            DeleteFile(ref _responseFilePath);
        }

        private static void DeleteFile(ref string path)
        {
            if (path == null)
                return;
            try
            {
                File.Delete(path);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // Остаток подберёт чистка папок запуска
            }

            path = null;
        }

        private static string GetMethodName(QueryMethod method) => method switch
        {
            QueryMethod.Get => UnityWebRequest.kHttpVerbGET,
            QueryMethod.Post => UnityWebRequest.kHttpVerbPOST,
            QueryMethod.Put => UnityWebRequest.kHttpVerbPUT,
            QueryMethod.Patch => "PATCH",
            QueryMethod.Delete => UnityWebRequest.kHttpVerbDELETE,
            QueryMethod.Head => UnityWebRequest.kHttpVerbHEAD,
            _ => throw Fail($"HTTP-метод {method} не поддерживается.")
        };

        private static Exception Fail(string message)
        {
            var text = $"[{LogTag}] {message}";
            Debug.LogError(text);
            return new InvalidOperationException(text);
        }
    }
}
