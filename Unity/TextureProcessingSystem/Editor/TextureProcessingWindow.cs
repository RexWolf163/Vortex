#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Vortex.Unity.TextureProcessingSystem.Editor
{
    /// <summary>
    /// Подтверждение перезаписи: какие файлы изменятся, до какого размера, какие пропущены и почему. Для сжатия до
    /// размера здесь же задаются режим и числа.
    /// </summary>
    internal sealed class TextureProcessingWindow : EditorWindow
    {
        private enum ResizeMode
        {
            Width,
            Height,
            Envelope
        }

        private enum ItemStatus
        {
            Change,
            Same,
            Refused
        }

        private readonly struct Item
        {
            public readonly TextureFile File;
            public readonly ResizePlan Plan;
            public readonly ItemStatus Status;
            public readonly string Text;

            public Item(TextureFile file, ResizePlan plan, ItemStatus status, string text)
            {
                File = file;
                Plan = plan;
                Status = status;
                Text = text;
            }
        }

        private static readonly string[] ModeNames = { "До ширины", "До высоты", "До конверта" };

        private List<TextureFile> _files;
        private Func<Vector2Int, ResizePlan> _plan;
        private List<Item> _items;
        private bool _isResize;
        private ResizeMode _mode;
        private int _width = 1024;
        private int _height = 1024;
        private Vector2 _scroll;

        /// <summary>Открыть для операции без параметров.</summary>
        public static void Open(string title, List<TextureFile> files, Func<Vector2Int, ResizePlan> plan) =>
            Show(title, files, plan, false);

        /// <summary>Открыть для сжатия до размера.</summary>
        public static void OpenResize(string title, List<TextureFile> files) => Show(title, files, null, true);

        private static void Show(string title, List<TextureFile> files, Func<Vector2Int, ResizePlan> plan, bool isResize)
        {
            var window = CreateInstance<TextureProcessingWindow>();
            window.titleContent = new GUIContent(title);
            window.minSize = new Vector2(520, 320);
            window._files = files;
            window._isResize = isResize;
            window._plan = isResize ? window.PlanResize : plan;
            window.Rebuild();
            window.ShowUtility();
        }

        private void OnGUI()
        {
            // После перезагрузки скриптов список файлов потерян: окно устарело
            if (_files == null)
            {
                Close();
                return;
            }

            if (_isResize)
                DrawResize();
            DrawItems();
            DrawButtons();
        }

        private void DrawResize()
        {
            EditorGUI.BeginChangeCheck();
            _mode = (ResizeMode)EditorGUILayout.Popup("Режим", (int)_mode, ModeNames);
            if (_mode != ResizeMode.Height)
                _width = EditorGUILayout.IntField("Ширина", _width);
            if (_mode != ResizeMode.Width)
                _height = EditorGUILayout.IntField("Высота", _height);
            if (EditorGUI.EndChangeCheck())
                Rebuild();
            EditorGUILayout.Space();
        }

        private void DrawItems()
        {
            EditorGUILayout.LabelField(
                $"Изменится: {Count(ItemStatus.Change)}, без изменений: {Count(ItemStatus.Same)}, " +
                $"пропущено: {Count(ItemStatus.Refused)}", EditorStyles.boldLabel);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var item in _items)
                EditorGUILayout.HelpBox($"{item.File.Path}\n{item.Text}",
                    item.Status == ItemStatus.Refused ? MessageType.Error : MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        private void DrawButtons()
        {
            EditorGUILayout.HelpBox("Файлы перезаписываются, отменить это в Unity нельзя.", MessageType.Warning);
            EditorGUILayout.BeginHorizontal();
            var isCancelled = GUILayout.Button("Отмена");
            bool isApplied;
            using (new EditorGUI.DisabledScope(_items.Count == 0))
                isApplied = GUILayout.Button(Count(ItemStatus.Change) > 0 ? "Перезаписать" : "Записать причины в лог");
            EditorGUILayout.EndHorizontal();

            if (!isCancelled && !isApplied)
                return;

            var items = _items;
            Close();
            if (isApplied)
                Apply(items);
            GUIUtility.ExitGUI();
        }

        private static void Apply(List<Item> items)
        {
            foreach (var item in items)
                if (item.Status == ItemStatus.Refused)
                    Debug.LogError($"[TextureProcessing] {item.File.Path} пропущен: {item.Text}");
                else if (item.Status == ItemStatus.Same)
                    Debug.Log($"[TextureProcessing] {item.File.Path}: {item.Text}");

            var changes = items.Where(item => item.Status == ItemStatus.Change).ToList();
            try
            {
                for (var i = 0; i < changes.Count; i++)
                {
                    var item = changes[i];
                    EditorUtility.DisplayProgressBar("Обработка картинок", item.File.Path, (float)i / changes.Count);
                    TextureFileRewriter.Rewrite(item.File, item.Plan);
                    Debug.Log($"[TextureProcessing] {item.File.Path}: {item.Text}");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void Rebuild() => _items = _files.Select(Build).ToList();

        private Item Build(TextureFile file)
        {
            if (file.Refusal != null)
                return new Item(file, default, ItemStatus.Refused, file.Refusal);

            ResizePlan plan;
            try
            {
                plan = _plan(file.Size);
            }
            catch (ArgumentException exception)
            {
                return new Item(file, default, ItemStatus.Refused, exception.Message);
            }

            return plan.Result == file.Size
                ? new Item(file, plan, ItemStatus.Same, $"{Format(file.Size)} — размер уже подходит")
                : new Item(file, plan, ItemStatus.Change, $"{Format(file.Size)} → {Format(plan.Result)}");
        }

        private ResizePlan PlanResize(Vector2Int size) => _mode switch
        {
            ResizeMode.Width => ResizePlan.ToWidth(size, _width),
            ResizeMode.Height => ResizePlan.ToHeight(size, _height),
            ResizeMode.Envelope => ResizePlan.ToEnvelope(size, _width, _height),
            _ => throw new InvalidOperationException($"Неизвестный режим: {_mode}")
        };

        private int Count(ItemStatus status) => _items.Count(item => item.Status == status);

        private static string Format(Vector2Int size) => $"{size.x}x{size.y}";
    }
}
#endif
