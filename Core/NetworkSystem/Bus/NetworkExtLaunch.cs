using System.Threading;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Bus
{
    /// <summary>Проверки при запуске запроса и подготовка данных его исполнения.</summary>
    public partial class Network
    {
        /// <summary>
        /// Проверить запрос и подготовить данные исполнения: адрес, правила по маскам, действующие таймаут
        /// и политика, тело, заголовки, возможности драйвера. Любая ошибка — fast-fail; запрос не меняется.
        /// </summary>
        private static QueryRun PrepareRun(Query query, INetworkSettings settings)
        {
            var address = UrlBuildController.Compose(query, settings);
            var probe = UrlBuildController.Resolve(address, address, query.Id);
            if (probe.IsHttp && !RuleController.IsHttpAllowed(settings, probe.MaskInput))
                throw Fail(query, "http-адрес не входит в список разрешённых http-хостов.");

            var authRule = RuleController.FindAuthRule(settings, probe.MaskInput);
            if (authRule != null)
            {
                if (probe.IsHttp)
                    throw Fail(query, "правило авторизации совпало на http-адресе: токен по http не отправляется.");
                if (!TokenSources.ContainsKey(authRule.Provider.TokenSourceKey))
                    throw Fail(query, $"источник токена «{authRule.Provider.TokenSourceKey}» не зарегистрирован.");
            }

            var timeout = query.Timeout ?? settings.DefaultTimeout;
            if (!(timeout > 0f) || float.IsInfinity(timeout))
                throw Fail(query, "таймаут попытки — конечное число больше 0.");

            var provider = RuleController.FindBodyProvider(settings, probe.MaskInput);
            var addressParameters = BodyController.GetAddressParameters(query, provider);
            var body = BodyController.Prepare(query, provider);
            CheckCapabilities(query, body);

            var hasBody = body.ContentType != null;
            HeaderController.Check(query.Id, settings.DefaultHeaders, Driver.ForbiddenHeaders, hasBody);
            HeaderController.Check(query.Id, query.Headers, Driver.ForbiddenHeaders, hasBody);

            var url = UrlBuildController.AppendParameters(address, query.Url.Parameters, query.Id);
            if (addressParameters != null)
                url = UrlBuildController.AppendParameters(url, addressParameters, query.Id);

            return new QueryRun(query)
            {
                Url = new ResolvedUrl(url, probe.MaskInput, probe.IsHttp),
                Timeout = timeout,
                AllowRetry = query.AllowRetry ?? query.Method == QueryMethod.Get,
                Policy = query.RetryPolicy ?? settings.DefaultRetryPolicy,
                Body = body,
                AuthRule = authRule,
                ReadyForSlot = authRule == null,
                // Драйвер без такой возможности запрет не применяет: предупреждение об этом — при инициализации
                ForbidRedirects = authRule != null && !settings.FollowAuthRedirects && Driver.CanForbidRedirects,
                Cancellation = CancellationTokenSource.CreateLinkedTokenSource(query.CancellationToken)
            };
        }

        /// <summary>Запрос не использует возможности, которых у драйвера на этой платформе нет.</summary>
        private static void CheckCapabilities(Query query, PreparedBody body)
        {
            if (query.ResponseFilePath != null && !Driver.CanDownloadToFile)
                throw Fail(query, "драйвер не умеет скачивать ответ в файл.");
            if (Driver.CanStreamBodyFromFile)
                return;
            foreach (var segment in body.Segments)
                if (segment.FilePath != null)
                    throw Fail(query, "драйвер не умеет отправлять часть тела из файла.");
        }
    }
}
