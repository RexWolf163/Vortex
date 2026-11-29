using Vortex.Core.NetworkSystem.Driver;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Итог запроса по результату попытки: HTTP-код или категория ошибки транспорта → значение
    /// <see cref="QueryOutcome"/>.
    /// </summary>
    internal static class OutcomeController
    {
        /// <summary>
        /// Итог по результату попытки. Ответ 3xx (кроме 304) — итог «редирект»: сервер ответил переходом,
        /// переход не выполнен.
        /// </summary>
        /// <param name="result">Результат завершённой попытки.</param>
        internal static QueryOutcome FromResult(AttemptResult result)
        {
            switch (result.Error)
            {
                case AttemptError.Network:
                    return QueryOutcome.Network;
                case AttemptError.BodyFileMissing:
                    return QueryOutcome.BodyError;
                case AttemptError.ResponseSizeExceeded:
                    return QueryOutcome.SizeExceeded;
            }

            var status = result.StatusCode;
            if (status >= 200 && status < 300)
                return QueryOutcome.Success;
            if (status == 304)
                return QueryOutcome.NotModified;
            if (status >= 300 && status < 400)
                return QueryOutcome.Redirect;
            if (status >= 400 && status < 500)
                return QueryOutcome.ClientError;
            if (status >= 500 && status < 600)
                return QueryOutcome.ServerError;
            return QueryOutcome.Network;
        }
    }
}
