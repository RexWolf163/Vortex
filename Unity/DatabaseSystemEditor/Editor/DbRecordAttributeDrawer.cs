#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using UnityEditor;
using UnityEngine;
using Vortex.Core.DatabaseSystem;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.DatabaseSystem.Attributes;
using Vortex.Unity.DatabaseSystem.Presets;
using Vortex.Unity.EditorTools.Elements;
using Object = UnityEngine.Object;

namespace Vortex.Unity.DatabaseSystemEditor.Editor
{
    /// <summary>
    /// Drawer для <see cref="DbRecordAttribute"/>. Рисует список записей <see cref="Database"/>
    /// в виде древовидного дропдауна с поиском по полному пути (см. <see cref="SearchablePopup"/>).
    ///
    /// Поведение:
    ///  • Имена записей с разделителем "." преобразуются в иерархию через "/" — Odin/SearchablePopup
    ///    строит из них раскрываемые группы (например, <c>"February.miss.en.1"</c> → разделы
    ///    <c>February → miss → en → 1</c>).
    ///  • Поиск матчит подстрокой по полному пути, поэтому ввод имени раздела находит весь
    ///    его поддерев, а в выдаче поиска родительские группы остаются видимыми — лист
    ///    показывается в контексте своих групп.
    ///  • Атрибут поддерживает фильтрацию по <see cref="DbRecordAttribute.RecordType"/>
    ///    (Singleton / MultiInstance / null = обе ветки) и по <see cref="DbRecordAttribute.RecordClass"/>.
    ///  • Слева от дропдауна — индикатор валидности GUID: красный, если запись с таким GUID
    ///    отсутствует в Database. Справа — кнопка <c>Find</c>, выделяющая ассет пресета в Project.
    ///
    /// Кеширование:
    ///  • Список (имена + GUID) собирается тяжело: <see cref="IDriverEditor.ReloadDatabase"/>
    ///    + два прохода по базе с генерацией параллельных массивов. На инспекторе с несколькими
    ///    [DbRecord]-полями и большой базой (например, Sound-каталог с сотнями записей)
    ///    это убивает FPS редактора.
    ///  • Static-кеш: drawer-инстансы с одинаковыми настройками атрибута
    ///    (<see cref="DbRecordAttribute.RecordType"/> + <see cref="DbRecordAttribute.RecordClass"/>)
    ///    делят результат.
    ///  • База перезагружается не по таймеру, а только после событий, которые могли её изменить:
    ///    изменение проекта (создание/удаление/импорт ассетов), правка свойств пресета БД,
    ///    Undo/Redo, смена Play Mode, сигнал драйвера <see cref="IDriverEditor.OnEditorDatabaseChanged"/>
    ///    (например, правка записей и меток Addressables, ещё не сохранённая на диск).
    ///    Событие лишь помечает базу «грязной», сама перезагрузка —
    ///    при следующей отрисовке поля, одна на все drawer'ы, и не чаще раза в
    ///    <see cref="MinReloadIntervalSeconds"/> (печать в поле пресета не перезагружает базу
    ///    на каждый символ). Пока событий нет, отрисовка ничего не пересобирает.
    ///  • Лаг видимости правки в выпадашке — до <see cref="MinReloadIntervalSeconds"/>.
    /// </summary>
    public class DbRecordAttributeDrawer : OdinAttributeDrawer<DbRecordAttribute, string>
    {
        /// <summary>Минимальный интервал между перезагрузками базы, пока идут правки</summary>
        private const double MinReloadIntervalSeconds = 1.0;

        /// <summary>База могла измениться — перезагрузить при следующей отрисовке</summary>
        private static bool _dbDirty = true;

        /// <summary>Время последней перезагрузки базы drawer'ом</summary>
        private static double _lastReloadTime;

        /// <summary>Версия содержимого базы: растёт с каждой перезагрузкой, по ней устаревают списки кеша</summary>
        private static int _dbVersion;

        [InitializeOnLoadMethod]
        private static void SubscribeInvalidation()
        {
            EditorApplication.projectChanged += MarkDirty;
            Undo.undoRedoPerformed += MarkDirty;
            EditorApplication.playModeStateChanged += _ => MarkDirty();
            ObjectChangeEvents.changesPublished += OnChangesPublished;
        }

        private static void MarkDirty() => _dbDirty = true;

        /// <summary>Драйвер, на сигнал которого подписан drawer; сменился драйвер — подписка переносится</summary>
        private static IDriverEditor _watchedDriver;

        /// <summary>
        /// Подписаться на сигнал драйвера «состав базы мог измениться». Драйвер берётся при отрисовке, а не при
        /// загрузке редактора: на <c>InitializeOnLoad</c> он может быть ещё не зарегистрирован.
        /// </summary>
        private static void WatchDriver(IDriverEditor driver)
        {
            if (ReferenceEquals(driver, _watchedDriver))
                return;

            if (_watchedDriver != null)
                _watchedDriver.OnEditorDatabaseChanged -= MarkDirty;
            _watchedDriver = driver;
            driver.OnEditorDatabaseChanged += MarkDirty;
            // Сигналы до подписки пропущены — перечитать на всякий случай
            MarkDirty();
        }

        /// <summary>
        /// Правки ассетов в инспекторе (до сохранения на диск projectChanged не приходит).
        /// Создание/удаление ассета — всегда, правка свойств — только если это пресет БД.
        /// </summary>
        private static void OnChangesPublished(ref ObjectChangeEventStream stream)
        {
            for (var i = 0; i < stream.length; i++)
            {
                switch (stream.GetEventType(i))
                {
                    case ObjectChangeKind.CreateAssetObject:
                    case ObjectChangeKind.DestroyAssetObject:
                        MarkDirty();
                        return;
                    case ObjectChangeKind.ChangeAssetObjectProperties:
                        stream.GetChangeAssetObjectPropertiesEvent(i, out var e);
                        if (EditorUtility.InstanceIDToObject(e.instanceId) is IRecordPreset)
                        {
                            MarkDirty();
                            return;
                        }

                        break;
                }
            }
        }

        private readonly struct CacheKey : IEquatable<CacheKey>
        {
            public readonly RecordTypes? RecordType;
            public readonly Type RecordClass;
            public readonly bool GroupByType;
            public readonly bool SortByName;

            public CacheKey(RecordTypes? recordType, Type recordClass, bool groupByType, bool sortByName)
            {
                RecordType = recordType;
                RecordClass = recordClass;
                GroupByType = groupByType;
                SortByName = sortByName;
            }

            public bool Equals(CacheKey other) =>
                RecordType == other.RecordType && RecordClass == other.RecordClass &&
                GroupByType == other.GroupByType && SortByName == other.SortByName;

            public override bool Equals(object obj) => obj is CacheKey o && Equals(o);

            public override int GetHashCode() =>
                HashCode.Combine(RecordType, RecordClass, GroupByType, SortByName);
        }

        private sealed class CacheEntry
        {
            public string[] Names;
            public string[] Guids;

            /// <summary>Версия базы (<see cref="_dbVersion"/>), из которой собраны списки</summary>
            public int BuiltForVersion;
        }

        private static readonly Dictionary<CacheKey, CacheEntry> Cache = new();

        protected override void DrawPropertyLayout(GUIContent label)
        {
            var driver = Database.GetDriver() as IDriverEditor;
            if (driver == null)
            {
                Debug.LogError("[DbRecordAttributeDrawer] Не получилось получить драйвер Базы данных.");
                return;
            }

            var (names, guids) = ResolveList(Attribute, driver);

            var btnWidth = ValueEntry.SmartValue.IsNullOrWhitespace() ? 0f : 40f;
            var controlRect =
                EditorGUILayout.GetControlRect(true, EditorGUIUtility.singleLineHeight, EditorStyles.numberField);

            var dropdownRect = new Rect(
                controlRect.x,
                controlRect.y,
                controlRect.width - btnWidth,
                controlRect.height
            );
            var buttonRect = new Rect(
                dropdownRect.x + dropdownRect.width,
                controlRect.y,
                btnWidth,
                controlRect.height
            );

            // Префикс-label + индикатор валидности.
            // Если label пустой (типичный случай элемента списка без [LabelText]) — не резервируем
            // под него половину rect'а, используем весь dropdownRect под попап.
            var hasLabel = label != null && !string.IsNullOrEmpty(label.text);
            var contentRect = hasLabel ? EditorGUI.PrefixLabel(dropdownRect, label) : dropdownRect;

            var prevColor = GUI.color;
            var valid = TestRecord();
            if (!valid) GUI.color = Color.red;

            var currentIndex = Array.IndexOf(guids, ValueEntry.SmartValue ?? string.Empty);

            // Снимок guids на момент открытия попапа — кеш может обновиться между
            // открытием попапа и его callback'ом. Снимок гарантирует, что индекс выбора
            // резолвится в тот же GUID, что был под курсором при открытии.
            var guidsSnapshot = guids;

            SearchablePopup.Draw(contentRect, names, currentIndex, null, picked =>
            {
                var newGuid = picked >= 0 && picked < guidsSnapshot.Length
                    ? guidsSnapshot[picked]
                    : string.Empty;

                if (newGuid != ValueEntry.SmartValue)
                    ValueEntry.SmartValue = newGuid;
            });

            GUI.color = prevColor;

            if (!ValueEntry.SmartValue.IsNullOrWhitespace() && GUI.Button(buttonRect, "Find"))
                FindRecordAsset(ValueEntry.SmartValue);
        }

        /// <summary>
        /// Достаёт список (имена + GUID) из кеша. Если база помечена «грязной» и с прошлой
        /// перезагрузки прошло не меньше <see cref="MinReloadIntervalSeconds"/> — перезагружает
        /// её (одна перезагрузка на все ключи кеша); список ключа пересобирается, если собран
        /// из устаревшей версии базы.
        /// Ключ кеша — <c>(RecordType, RecordClass)</c>: drawer-инстансы с одинаковыми
        /// настройками атрибута делят результат, на каждое поле в инспекторе пересборка
        /// не происходит.
        /// </summary>
        private static (string[] names, string[] guids) ResolveList(
            DbRecordAttribute attribute, IDriverEditor driver)
        {
            WatchDriver(driver);
            var key = new CacheKey(attribute.RecordType, attribute.RecordClass, attribute.GroupByType,
                attribute.SortByName);
            var now = EditorApplication.timeSinceStartup;

            if (_dbDirty && now - _lastReloadTime >= MinReloadIntervalSeconds)
            {
                _dbDirty = false;
                _lastReloadTime = now;
                driver.ReloadDatabase();
                _dbVersion++;
            }

            if (!Cache.TryGetValue(key, out var entry))
            {
                entry = new CacheEntry();
                Cache[key] = entry;
            }

            if (entry.Names == null || entry.BuiltForVersion != _dbVersion)
            {
                BuildLists(attribute, driver, out entry.Names, out entry.Guids);
                entry.BuiltForVersion = _dbVersion;
            }

            return (entry.Names, entry.Guids);
        }

        /// <summary>
        /// Собирает параллельные массивы имён и GUID'ов под текущие настройки атрибута.
        /// Имя записи преобразуется заменой "." → "/" — SearchablePopup строит из этого
        /// иерархию групп.
        /// </summary>
        private static void BuildLists(
            DbRecordAttribute attribute, IDriverEditor driver,
            out string[] names, out string[] guids)
        {
            var n = new List<string>();
            var g = new List<string>();

            if (attribute.RecordType == null || attribute.RecordType == RecordTypes.Singleton)
            {
                var list = attribute.RecordClass != null
                    ? Database.GetRecords(attribute.RecordClass)
                    : Database.GetRecords();
                foreach (var record in list)
                {
                    var name = record.Name.Replace(".", "/");
                    if (attribute.GroupByType)
                        name = record.GetType().Name + "/" + name;
                    n.Add(name);
                    g.Add(record.GuidPreset);
                }
            }

            if (attribute.RecordType == null || attribute.RecordType == RecordTypes.MultiInstance)
            {
                var list = Database.GetMultiInstancePresets();
                foreach (var guid in list)
                {
                    var record = driver.GetPresetForRecord(guid) as IRecordPreset;
                    if (record == null)
                    {
                        Debug.LogError(
                            $"[DbRecordAttributeDrawer] Ошибка приведения элемента GUID#{guid} к типу IRecordPreset.");
                        continue;
                    }

                    // GetData() создаёт новый инстанс модели через CopyFrom — считаем один раз,
                    // используем и для фильтра RecordClass, и для префикса группировки.
                    var dataType = record.GetData().GetType();

                    if (attribute.RecordClass != null && !attribute.RecordClass.IsAssignableFrom(dataType))
                        continue;

                    var name = record.Name.Replace(".", "/");
                    if (attribute.GroupByType)
                        name = dataType.Name + "/" + name;
                    n.Add(name);
                    g.Add(record.GuidPreset);
                }
            }

            names = n.ToArray();
            guids = g.ToArray();

            // Сортируем параллельные массивы синхронно: guids переставляются вслед за names.
            if (attribute.SortByName)
                Array.Sort(names, guids, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Текущий GUID валиден — запись с таким ID существует в Database.</summary>
        private bool TestRecord() =>
            !ValueEntry.SmartValue.IsNullOrWhitespace() && Database.TestRecord(ValueEntry.SmartValue);

        /// <summary>Выделяет в Project View ассет пресета, соответствующий указанному GUID.</summary>
        private static void FindRecordAsset(string recordId)
        {
            var driver = Database.GetDriver() as IDriverEditor;
            if (driver == null)
            {
                Debug.LogError("[DbRecordAttributeDrawer] Не получилось получить драйвер Базы данных.");
                return;
            }

            var resource = driver.GetPresetForRecord(recordId) as Object;
            if (resource == null)
            {
                Debug.LogWarning("[DbRecordAttributeDrawer] Пресет не найден");
                return;
            }

            Selection.activeObject = resource;
        }
    }
}
#endif
