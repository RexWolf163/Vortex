using System.Globalization;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.Core.GameCore;
using Vortex.Sdk.Quests;
using Vortex.Unity.SaveSystem.Presets;

namespace Vortex.Sdk.QuestProgress
{
    /// <summary>
    /// Прогресс прохождения по квестам: доля веса успешно завершённых квестов (<see cref="QuestState.Reward"/>,
    /// <see cref="QuestState.Completed"/>) от суммарного веса квестов из <see cref="QuestProgressSettings"/>.
    /// <list type="bullet">
    /// <item><see cref="Progress"/> — реактивное значение 0..100, менять его может только контроллер.</item>
    /// <item>Пересчёт — на новой игре, на загрузке и на каждом обновлении квестов (<see cref="QuestController.OnUpdateData"/>,
    /// в том числе на завершении квеста).</item>
    /// <item>Значение не сохраняется в тело сейва: оно выводится из состояний квестов текущей игры. В саммари сейва
    /// пишется метаблок <see cref="SaveSettings.ProgressMetaKey"/> — прогресс на момент запроса сохранения
    /// (<see cref="SaveController.OnSaveRequest"/>), число 0..100 строкой. Выключенный кнопкой в <c>SaveSettings</c>
    /// блок отбрасывает драйвер сейвов.</item>
    /// <item>Настройки загружаются при первом запросе. Ассета нет: при выключенной кнопке метаблока — молча, прогресс 0;
    /// при включённой — в редакторе ассет создаётся, в билде — ошибка в лог и прогресс 0.</item>
    /// <item>Квест из списка, которого нет в текущей игре (не найден в индексе квестов), и запись без квеста входят
    /// в сумму весов, но завершёнными не считаются.</item>
    /// <item>Список пуст или сумма весов 0, игра не начата — прогресс 0.</item>
    /// </list>
    /// </summary>
    public static class QuestProgressController
    {
        /// <summary>
        /// Путь ассета настроек относительно любой <c>Resources/</c>-папки.
        /// </summary>
        public const string ResourcePath = "QuestProgressSettings";

        /// <summary>Владелец реактивного значения прогресса.</summary>
        private static readonly object OwnerKey = new();

        private static QuestProgressSettings _settings;

        /// <summary>Настройки уже запрошены (найдены, созданы или признаны отсутствующими).</summary>
        private static bool _settingsResolved;

        /// <summary>
        /// Прогресс прохождения в процентах 0..100 (с округлением вниз: 100 — только когда завершены все квесты).
        /// Изменяется только контроллером.
        /// </summary>
        public static IntData Progress { get; } = new(0, OwnerKey);

        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            _settings = null;
            _settingsResolved = false;

            GameController.OnNewGame -= Refresh;
            GameController.OnNewGame += Refresh;
            GameController.OnLoadGame -= Refresh;
            GameController.OnLoadGame += Refresh;
            QuestController.OnUpdateData -= Refresh;
            QuestController.OnUpdateData += Refresh;
            SaveController.OnSaveRequest -= AddSaveMeta;
            SaveController.OnSaveRequest += AddSaveMeta;

            Progress.Set(0, OwnerKey);
        }

        /// <summary>
        /// Пересчитать прогресс по текущим состояниям квестов.
        /// </summary>
        public static void Refresh() => Progress.Set(Calculate(), OwnerKey);

        /// <summary>
        /// Настройки прогресса; загружаются при первом запросе. null — ассета нет (и не создан).
        /// </summary>
        private static QuestProgressSettings Settings
        {
            get
            {
                if (_settingsResolved)
                    return _settings;

                _settingsResolved = true;
                _settings = Resources.Load<QuestProgressSettings>(ResourcePath);
                if (_settings != null || !SaveSettings.IsMetaEnabled(SaveSettings.ProgressMetaKey))
                    return _settings;

#if UNITY_EDITOR
                _settings = CreateSettingsAsset();
#else
                Debug.LogError($"[QuestProgressController] Ассет 'Resources/{ResourcePath}.asset' не найден, " +
                               "хотя метаблок прогресса включён в SaveSettings. Прогресс — 0.");
#endif
                return _settings;
            }
        }

        private static int Calculate()
        {
            var settings = Settings;
            if (settings == null)
                return 0;

            var index = GameController.Get<QuestModels>()?.Index;
            if (index == null)
                return 0;

            var total = 0;
            var done = 0;
            foreach (var entry in settings.Quests)
            {
                total += entry.Weight;
                if (!string.IsNullOrEmpty(entry.Quest) && index.TryGetValue(entry.Quest, out var quest) &&
                    IsSucceeded(quest.State))
                    done += entry.Weight;
            }

            return total > 0 ? done * 100 / total : 0;
        }

        /// <summary>Квест завершён успешно: награда ждёт выдачи или квест закрыт.</summary>
        private static bool IsSucceeded(QuestState state) =>
            state == QuestState.Reward || state == QuestState.Completed;

        /// <summary>Метаблок прогресса в саммари сейва: текущее значение на момент запроса сохранения.</summary>
        private static void AddSaveMeta() =>
            SaveController.AddMeta(SaveSettings.ProgressMetaKey, Progress.Value.ToString(CultureInfo.InvariantCulture));

#if UNITY_EDITOR
        /// <summary>Папка, куда создаётся ассет настроек.</summary>
        private const string AssetFolder = "Assets/Resources";

        /// <summary>
        /// Создать пустой ассет настроек в <see cref="AssetFolder"/> (папка создаётся при необходимости).
        /// </summary>
        private static QuestProgressSettings CreateSettingsAsset()
        {
            if (!UnityEditor.AssetDatabase.IsValidFolder(AssetFolder))
                UnityEditor.AssetDatabase.CreateFolder("Assets", "Resources");

            var settings = ScriptableObject.CreateInstance<QuestProgressSettings>();
            var path = $"{AssetFolder}/{ResourcePath}.asset";
            UnityEditor.AssetDatabase.CreateAsset(settings, path);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"[QuestProgressController] Создан ассет настроек прогресса: {path}", settings);
            return settings;
        }
#endif
    }
}
