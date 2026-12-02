#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace Vortex.Unity.UI.CarouselSystem
{
    /// <summary>
    /// Редакторный сахар карусели: построение и очистка экземпляров для визуальной проверки стыков арта,
    /// предупреждение о непустом контейнере, выпадающий список стартового ключа.
    /// </summary>
    public partial class UICarousel
    {
        private const string UndoName = "Carousel Build";

        private bool ShowNotEmptyWarning => !Application.isPlaying && content != null && content.childCount > 0;

        private ValueDropdownList<string> GetStartKeys()
        {
            var list = new ValueDropdownList<string> { { "[Первый элемент]", string.Empty } };
            var seen = new HashSet<string>();
            foreach (var entry in entries)
                if (entry != null && !string.IsNullOrEmpty(entry.Key) && seen.Add(entry.Key))
                    list.Add(entry.Key, entry.Key);
            return list;
        }

        /// <summary>
        /// Построить экземпляры так же, как при запуске (с клонами и стартовым элементом в центре), со ссылкой
        /// на префаб. Сигналы и хранилища не трогаются. Одна операция Undo.
        /// </summary>
        [Button("Построить"), HideInPlayMode]
        private void BuildInEditor()
        {
            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            try
            {
                ClearContentInEditor();

                _self = (RectTransform)transform;
                TakeSnapshot();

                var items = new List<CarouselItem>();
                BuildItems(SpawnInEditor, Undo.DestroyObjectImmediate, items, null);

                var model = new CarouselModel();
                model.SetItems(items);
                model.ApplyLayout(_spacing, _cyclic);

                var start = FindStart(items);
                if (start != null)
                {
                    model.SetScroll(start.Position);
                    Place(model, items);
                }

                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }

        /// <summary>Удалить все экземпляры из контейнера. Одна операция Undo.</summary>
        [Button("Очистить"), HideInPlayMode]
        private void ClearInEditor()
        {
            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Carousel Clear");
            ClearContentInEditor();
            Undo.CollapseUndoOperations(group);
        }

        private void ClearContentInEditor()
        {
            for (var i = content.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(content.GetChild(i).gameObject);
        }

        private GameObject SpawnInEditor(GameObject prefab)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, content);
            Undo.RegisterCreatedObjectUndo(instance, UndoName);
            return instance;
        }
    }
}
#endif
