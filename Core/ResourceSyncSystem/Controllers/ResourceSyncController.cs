#if USING_VORTEX_RESOURCE_SYNC
using System;
using System.Collections.Generic;
using Vortex.Core.ResourceSyncSystem.Model.Enums;
using Vortex.Core.ResourceSyncSystem.Providers;

namespace Vortex.Core.ResourceSyncSystem.Controllers
{
    /// <summary>
    /// Контроллер фиксации: единственный писатель модуля кэша. Ведёт инициализацию по готовностям глобального
    /// сейва и сети и каждый запуск провайдера — до ровно одного события итога.
    /// </summary>
    /// <remarks>
    /// <para>Контракт:</para>
    /// <list type="number">
    /// <item><see cref="Initialize"/> — один раз за запуск (вызывает самозапуск Unity-слоя через
    /// <c>ResourceSyncBootstrap</c>; ассет уже проверен). Повтор или предел меньше 0 — fast-fail. Строит
    /// ординальный индекс провайдеров по ключу (копия; ссылку на список ассета не держит), запоминает предел и
    /// стартовых провайдеров, затем ставит подписки (<c>-=</c> перед <c>+=</c>): готовность глобального сейва —
    /// открыть створку «сейв» → удалить записи без провайдера → зафиксировать, если что-то удалено → открыть
    /// створку «пакет»; готовность сети — именованный <c>OnNetworkInit() =&gt; HandleNetworkInit().Forget()</c>:
    /// кадр ожидания → створка «сеть», только если <c>DriverInitRegistry</c> отмечает подключение сети
    /// завершённым. Обе готовности → провайдеры «при старте» по одному разу, аргумент <c>null</c>. Тело каждого
    /// обработчика — в <c>try/catch</c> с логом: очереди готовности чужих систем подписчиков не изолируют.</item>
    /// <item><see cref="Request"/> — неизвестный ключ или вызов до <see cref="Initialize"/> — исключение
    /// вызывающему, без события. Иначе ровно одно событие итога через шину, никогда внутри вызова: ранние отказы
    /// (кэш или сеть не готовы, исключение сборки или отправки, нарушение контракта провайдера) — отложенной
    /// выдачей; дальше — ожидание, изъятие, разбор провайдером, приведение переводов строк, предел, проверка
    /// символов, запись, фиксация, событие.</item>
    /// <item>Допущение: драйверы сети инициализируются синхронно (настройки берутся в той же рассылке
    /// <c>OnInit</c>). Асинхронный драйвер с битыми настройками даст неудачу при отправке.</item>
    /// <item>Нет драйвера сейва или сети — fast-fail нет: створка просто не откроется. Своих событий у
    /// контроллера нет: сигналы — через шину (итог, открытие створок).</item>
    /// </list>
    /// </remarks>
    internal static partial class ResourceSyncController
    {
        private const string LogTag = nameof(ResourceSyncController);

        /// <summary>Индекс провайдеров по ключу (ординально); <c>null</c> — пакет не инициализирован.</summary>
        private static Dictionary<string, IResourceProvider> _providers;

        /// <summary>Предел длины записи в символах; 0 — без предела.</summary>
        private static int _maxEntryLength;

        /// <summary>Провайдеры «при старте» в порядке ассета.</summary>
        private static IResourceProvider[] _startup;

        /// <summary>Старт провайдеров «при старте» уже выполнен.</summary>
        private static bool _isStartDone;

        /// <summary>Принять провайдеров и предел длины записи; поставить подписки на готовности.</summary>
        internal static void Initialize(IReadOnlyList<IResourceProvider> providers, int maxEntryLength)
        {
            if (_providers != null)
                throw ResourceSyncTools.Fail(
                    new InvalidOperationException("Повторная инициализация пакета обновления ресурсов."), LogTag);
            if (maxEntryLength < 0)
                throw ResourceSyncTools.Fail(new ArgumentOutOfRangeException(nameof(maxEntryLength),
                    $"Предел длины записи {maxEntryLength} меньше 0."), LogTag);

            var index = new Dictionary<string, IResourceProvider>(providers.Count, StringComparer.Ordinal);
            var startup = new List<IResourceProvider>();
            foreach (var provider in providers)
            {
                index.Add(provider.Key, provider);
                if (provider.LaunchMode == ResourceLaunchMode.OnStartAndRequest)
                    startup.Add(provider);
            }

            _maxEntryLength = maxEntryLength;
            _startup = startup.ToArray();
            _providers = index;
            Subscribe();
        }

        /// <summary>Запустить провайдер по ключу.</summary>
        internal static void Request(string key, string data)
        {
            if (_providers == null)
                throw ResourceSyncTools.Fail(new InvalidOperationException(
                    $"Запуск «{key}» до инициализации пакета: самозапуск не прошёл или ещё не выполнен."), LogTag);
            if (!_providers.TryGetValue(key, out var provider))
                throw ResourceSyncTools.Fail(new ArgumentException($"Неизвестный ключ провайдера «{key}».",
                    nameof(key)), LogTag);

            Start(provider, data);
        }
    }
}
#endif
