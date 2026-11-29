#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.NetworkSystem.Config;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Config
{
    /// <summary>
    /// Настройки мок-драйвера: общие настройки связи (база) плюс то, чем мок отвечает (реакция для попыток
    /// без правила, список правил), и возможности транспорта, которые драйвер объявляет ядру.
    /// </summary>
    /// <remarks>
    /// Только данные. Правила проверяет и выбирает драйвер; он же фиксирует возможности при инициализации.
    /// Признаки прогресса не настраиваются: у мока они всегда «да». Класс существует только в редакторе
    /// и отладочной сборке: в релизе его нет.
    /// </remarks>
    internal sealed class MockNetworkSettings : NetworkSettingsAsset
    {
        private const string ResponsesGroup = "Ответы мока";
        private const string CapabilitiesGroup = "Возможности транспорта";

        [BoxGroup(ResponsesGroup)]
        [SerializeField, Tooltip("Реакция для попыток, которым не подошло ни одно правило.")]
        private MockReaction defaultReaction = new(404);

        [BoxGroup(ResponsesGroup)]
        [SerializeField, Tooltip("Правила. Проверяются сверху вниз до первого совпадения.")]
        private MockRule[] rules = new MockRule[0];

        [BoxGroup(CapabilitiesGroup)]
        [SerializeField, Tooltip("Объявлять ли ядру возможность «скачивание в файл». " +
                                 "Выключить — проверить отказ ядра «драйвер не умеет».")]
        private bool canDownloadToFile = true;

        [BoxGroup(CapabilitiesGroup)]
        [SerializeField, Tooltip("Объявлять ли ядру возможность «тело запроса из файлов». " +
                                 "Выключить — проверить отказ ядра «драйвер не умеет».")]
        private bool canStreamBodyFromFile = true;

        [BoxGroup(CapabilitiesGroup)]
        [SerializeField, Tooltip("Объявлять ли ядру возможность «запрет переходов для попытки».")]
        private bool canForbidRedirects = true;

        [BoxGroup(CapabilitiesGroup)]
        [SerializeField, Tooltip("Заголовки, которые мок объявляет неустанавливаемыми.")]
        private string[] forbiddenHeaders = new string[0];

        /// <summary>Реакция для попыток, которым не подошло ни одно правило.</summary>
        public MockReaction DefaultReaction => defaultReaction;

        /// <summary>Правила: проверяются сверху вниз до первого совпадения.</summary>
        public IReadOnlyList<MockRule> Rules => rules;

        /// <summary>Объявлять ли возможность «скачивание в файл».</summary>
        public bool CanDownloadToFile => canDownloadToFile;

        /// <summary>Объявлять ли возможность «тело из файлов».</summary>
        public bool CanStreamBodyFromFile => canStreamBodyFromFile;

        /// <summary>Объявлять ли возможность «запрет переходов для попытки».</summary>
        public bool CanForbidRedirects => canForbidRedirects;

        /// <summary>Заголовки, которые мок объявляет неустанавливаемыми.</summary>
        public IReadOnlyList<string> ForbiddenHeaders => forbiddenHeaders;
    }
}
#endif
