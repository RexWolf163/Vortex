using System;
using UnityEngine;
using Vortex.BattleSystem.Examples.PlayerInventory.Model;
using Vortex.BattleSystem.Examples.PlayerInventory.Settings;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Sdk.Core.GameCore;
using Vortex.Sdk.ShopSystem.InventoryBridge;

namespace Vortex.BattleSystem.Examples.PlayerInventory.Controllers
{
    /// <summary>
    /// Готовит инвентарь игрока к игре и отдаёт его на запрос <see cref="TradingInventory.OnRequested"/> — магазину,
    /// квестам и другим пакетам.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Подписки встают до загрузки сцены. Это раньше квестов: квест, стартующий вместе с игрой, уже видит
    /// инвентарь. И позже отладочного реестра инвентарей: он сбрасывается по тому же событию новой игры, и инвентарь,
    /// созданный до сброса, из него пропал бы.</item>
    /// <item>На запрос отвечает кто-то один. Если в приложении инвентарь игрока уже есть, этот пакет не нужен.</item>
    /// <item>Новая игра и загрузка создают новый объект: ссылку между играми не хранят.</item>
    /// </list>
    /// </remarks>
    internal static class PlayerInventoryController
    {
        private const string Source = "BattleSystem.Examples.PlayerInventory";

        private static BattleSystemPlayerInventorySettings _settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => _settings = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            GameController.OnNewGame -= Prepare;
            GameController.OnNewGame += Prepare;
            GameController.OnLoadGame -= Prepare;
            GameController.OnLoadGame += Prepare;
            TradingInventory.OnRequested -= Respond;
            TradingInventory.OnRequested += Respond;
        }

        /// <summary>
        /// Подготовить инвентарь начавшейся игры: нет — создать по шаблону вместе со стартовым наполнением; пришёл
        /// из сохранения — наложить ограничения шаблона, состав не меняется
        /// </summary>
        /// <exception cref="InvalidOperationException">Нет ассета настроек или их несколько</exception>
        private static void Prepare()
        {
            var data = GameController.Get<PlayerInventoryData>();
            var template = LoadSettings().Template;
            if (data.Inventory != null)
            {
                data.Inventory.AdoptConfig(template);
                return;
            }

            data.Inventory = template.DeepCopy();
            // Наполнение появляется при первом чтении состава. Без чтения сохранение, сделанное раньше любого
            // обращения к инвентарю, было бы пустым, и после загрузки наполнение пропало бы
            _ = data.Inventory.Items;
        }

        /// <summary>
        /// Вне игры и во время загрузки ответ пуст: после выхода в меню данные прошлой игры ещё лежат в памяти,
        /// а загруженный инвентарь до подготовки не имеет ограничений
        /// </summary>
        private static void Respond(InventoryRequest request)
        {
            if (GameController.GetState() is GameStates.Off or GameStates.Loading)
                return;

            request.Inventory = GameController.Get<PlayerInventoryData>().Inventory;
        }

        /// <summary>
        /// Ассет настроек: ищется по типу во всех папках <c>Resources</c> один раз за сессию. Нужен ровно один: какой из
        /// нескольких верный, поиск не решает
        /// </summary>
        private static BattleSystemPlayerInventorySettings LoadSettings()
        {
            if (_settings != null)
                return _settings;

            var assets = Resources.LoadAll<BattleSystemPlayerInventorySettings>(string.Empty);
            if (assets.Length == 1)
                return _settings = assets[0];

            var message = $"Ассетов {nameof(BattleSystemPlayerInventorySettings)} в папках Resources — " +
                          $"{assets.Length}, а нужен один.";
            Log.Print(LogLevel.Error, message, Source);
            throw new InvalidOperationException(message);
        }
    }
}
