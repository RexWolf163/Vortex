using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Vortex.Unity.AssetSwapSystem
{
    /// <summary>
    /// Страница <c>Project Settings → Vortex/AssetSwap</c>: список групп с кнопками
    /// New Group / Add Variant / Remove Group / Validate / Apply Variant K + окно Match.
    /// Все действия делегируются в <see cref="AssetSwapController"/>.
    ///
    /// Тяжёлые операции (Validate / Validate All / Apply) — асинхронные через UniTask
    /// с <c>DisplayCancelableProgressBar</c>: UI живой, лог капает в консоль в реальном
    /// времени, кнопка Cancel в баре прерывает прогон. Пока идёт async-операция,
    /// все кнопки страницы блокируются флагом <see cref="_busy"/> (иначе повторное
    /// нажатие Validate поверх текущего запустит его второй раз и оба будут перетирать
    /// друг другу progress-bar).
    /// </summary>
    internal sealed class AssetSwapSettingsProvider : SettingsProvider
    {
        private const string SettingsPath = "Project/Vortex/AssetSwap";

        // Левый отступ обеих строк варианта (заголовок+Comment и кнопки). Единое
        // значение — чтобы обе строки одного варианта были на одном indent-уровне
        // и варианты визуально «уступали» верхнеуровневой строке Targets группы.
        private const float VariantIndent = 48f;

        // Ввод в поле Comment — потенциальный источник тормозов: каждый keystroke — event,
        // и прямой SaveToDisk на диск за keystroke делает страницу неотзывчивой.
        // Батчим: правки Comment копятся в памяти, флашатся на OnDeactivate (переключение
        // страницы Project Settings) и перед действиями кнопок, которые сами меняют SO.
        private bool _dirty;

        // Идёт async-операция (Validate / Validate All / Apply). Пока true, все кнопки
        // страницы disabled — избегаем повторных запусков поверх текущего прогресс-бара.
        private bool _busy;

        // Счётчики «сколько ассетов помечено каждым label» пересчитываются целиком
        // на структурных изменениях (OnActivate + кнопки New Group / Remove / Add Variant /
        // Add label / Refresh Counts). OnGUI — только чтение из Dictionary. Ввод в Comment
        // OnGUI не удорожает: сканирования Database в перерисовку панели нет.
        private readonly Dictionary<string, int> _counts = new();

        private int GetCount(string label)
            => _counts.TryGetValue(label, out var count) ? count : 0;

        // Панель управления группами (по номеру группы): выбранный в выпадашке вариант (0 — не выбран) и результат
        // последнего Match (AssetSwapMatchWindow.FindFullMatch; нет записи — Match не проводился). Успешный Apply
        // записывает применённый вариант как совпавший — содержимое target'ов теперь его.
        private readonly Dictionary<int, int> _selectedVariant = new();
        private readonly Dictionary<int, int> _matchedVariant = new();

        private AssetSwapSettingsProvider(string path, SettingsScope scope) : base(path, scope)
        {
        }

        [SettingsProvider]
        private static SettingsProvider Create() =>
            new AssetSwapSettingsProvider(SettingsPath, SettingsScope.Project)
            {
                keywords = new[] { "vortex", "asset", "swap", "variant", "publish", "group", "label" }
            };

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            AssetSwapSettings.instance.Sanitize();
            _dirty = false;
            // Счётчики НЕ пересчитываем на Activate — только по явной кнопке Validate.
            // См. HelpBox на странице; кэш пуст → все числа показываются как 0 до Validate.
        }

        public override void OnDeactivate()
        {
            FlushIfDirty();
        }

        private void FlushIfDirty()
        {
            if (!_dirty) return;
            AssetSwapSettings.instance.SaveToDisk();
            _dirty = false;
        }

        public override void OnGUI(string searchContext)
        {
            var settings = AssetSwapSettings.instance;

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Счётчики Targets / Variant обновляются только при нажатии Validate, " +
                "Validate All или Apply — не автоматически. Каждый из этих проходов " +
                "инкрементально пишет свежие цифры в UI по мере получения (без глобального " +
                "сброса), поэтому цифры чужих групп не мигают. Ввод в Comment и любые " +
                "другие действия счётчики не двигают; при ручной правке labels в инспекторе " +
                "Unity число рядом с меткой станет актуальным лишь после следующей " +
                "валидации.\n\n" +
                "Validate / Validate All / Apply — асинхронные: во время прогона показывается " +
                "progress bar с кнопкой Cancel, лог виден в консоли по мере прохода шагов.",
                MessageType.Info);
            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(_busy))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("New Group", GUILayout.Width(120)))
                    {
                        FlushIfDirty();
                        var n = AssetSwapController.NewGroup();
                        Debug.Log($"[AssetSwap] Created AssetGroup{n}.");
                    }

                    if (GUILayout.Button("Validate All", GUILayout.Width(120)))
                    {
                        FlushIfDirty();
                        RunValidateAll().Forget();
                    }

                    if (GUILayout.Button("Match Window", GUILayout.Width(120)))
                    {
                        FlushIfDirty();
                        AssetSwapMatchWindow.ShowWindow();
                    }

                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button(new GUIContent("Экспорт настроек",
                            "Сохранить группы (номера, число вариантов, Comment) в текстовый файл (.txt) — для " +
                            "переноса в другой проект. Метки ассетов в файл не входят"), GUILayout.Width(150)))
                        ExportSettings();
                    if (GUILayout.Button(new GUIContent("Импорт настроек",
                            "Заменить группы группами из файла, сохранённого «Экспорт настроек» (с подтверждением). " +
                            "Метки ассетов не меняются"), GUILayout.Width(150)))
                        ImportSettings();
                }

                EditorGUILayout.Space();
                DrawControlPanel(settings);
                EditorGUILayout.Space();

                // Копия списка для безопасной итерации: RemoveGroup модифицирует settings.Groups.
                foreach (var group in new List<AssetSwapGroup>(settings.Groups))
                    DrawGroup(group);
            }
        }

        /// <summary>
        /// Панель управления: строка на группу — группа, выпадашка варианта, Match, Apply и итог Match. Match считает,
        /// какому варианту целиком соответствуют target'ы (как окно Match), и при единственном полном совпадении
        /// выбирает этот вариант — он помечен «✓ текущий». Apply применяет выбранный вариант
        /// </summary>
        private void DrawControlPanel(AssetSwapSettings settings)
        {
            if (settings.Groups.Count == 0)
                return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Управление группами", EditorStyles.boldLabel);
                foreach (var group in settings.Groups)
                    DrawControlRow(group);
            }
        }

        private void DrawControlRow(AssetSwapGroup group)
        {
            var matched = _matchedVariant.TryGetValue(group.index, out var m) ? m : (int?)null;
            _selectedVariant.TryGetValue(group.index, out var selected);
            if (selected > group.variantsCount)
                selected = 0;

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(GroupTitle(group), GUILayout.Width(200));

                var options = new string[group.variantsCount + 1];
                options[0] = "— вариант —";
                for (var k = 1; k <= group.variantsCount; k++)
                    options[k] = VariantTitle(group, k) + (matched == k ? "   ✓ текущий" : string.Empty);
                _selectedVariant[group.index] = EditorGUILayout.Popup(selected, options, GUILayout.MinWidth(160));

                if (GUILayout.Button(new GUIContent("Match", "Какому варианту соответствует содержимое target'ов"),
                        GUILayout.Width(70)))
                {
                    FlushIfDirty();
                    var found = AssetSwapMatchWindow.FindFullMatch(group);
                    _matchedVariant[group.index] = found;
                    if (found > 0)
                        _selectedVariant[group.index] = found;
                }

                using (new EditorGUI.DisabledScope(_selectedVariant[group.index] == 0))
                    if (GUILayout.Button(new GUIContent("Apply", "Применить выбранный вариант"), GUILayout.Width(70)))
                    {
                        FlushIfDirty();
                        RunApply(group.index, _selectedVariant[group.index]).Forget();
                    }

                EditorGUILayout.LabelField(MatchStatus(matched), EditorStyles.miniLabel, GUILayout.Width(170));
            }
        }

        private static string GroupTitle(AssetSwapGroup group) =>
            string.IsNullOrWhiteSpace(group.comment)
                ? $"AssetGroup{group.index}"
                : $"{group.comment.Trim()} (AssetGroup{group.index})";

        private static string VariantTitle(AssetSwapGroup group, int k)
        {
            var comment = k - 1 < group.variantComments.Count ? group.variantComments[k - 1] : null;
            return string.IsNullOrWhiteSpace(comment) ? $"Variant{k}" : $"{comment.Trim()} (Variant{k})";
        }

        /// <summary>Итог последнего Match группы; Match не проводился — пусто</summary>
        private static string MatchStatus(int? matched) => matched switch
        {
            null => string.Empty,
            AssetSwapMatchWindow.NoFullMatch => "нет полного совпадения",
            AssetSwapMatchWindow.AmbiguousMatch => "совпадает с несколькими",
            _ => $"текущий: Variant{matched}",
        };

        private void DrawGroup(AssetSwapGroup group)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"AssetGroup{group.index}", EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Remove Group", GUILayout.Width(120)))
                    {
                        if (EditorUtility.DisplayDialog(
                                "Remove group",
                                $"Remove AssetGroup{group.index}? " +
                                "All labels of this group will be stripped from project assets. " +
                                "Content of variant-files stays; can be undone via git.",
                                "Remove", "Cancel"))
                        {
                            FlushIfDirty();
                            AssetSwapController.RemoveGroup(group.index);
                            GUIUtility.ExitGUI();
                        }
                    }
                }

                // Comment батчится: keystrokes копятся в памяти, на диск флашатся
                // в OnDeactivate / перед действиями кнопок (см. FlushIfDirty).
                EditorGUI.BeginChangeCheck();
                var comment = EditorGUILayout.TextField("Comment", group.comment ?? string.Empty);
                if (EditorGUI.EndChangeCheck())
                {
                    group.comment = comment;
                    _dirty = true;
                }

                // Групповые действия: Add Variant / Validate — над данными (Targets/Variants),
                // чтобы «управление группой» читалось сверху единым блоком с заголовком/Comment,
                // а Targets/Variants ниже оставались чистыми списками данных.
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Add Variant", GUILayout.Width(100)))
                    {
                        FlushIfDirty();
                        var newK = AssetSwapController.AddVariant(group.index);
                        if (newK > 0)
                            Debug.Log($"[AssetSwap] AssetGroup{group.index}: added Variant{newK}.");
                    }

                    if (GUILayout.Button("Validate", GUILayout.Width(100)))
                    {
                        FlushIfDirty();
                        RunValidate(group.index).Forget();
                    }
                }

                // Targets row.
                using (new EditorGUILayout.HorizontalScope())
                {
                    var targetLabel = AssetSwapLabelHelper.TargetLabel(group.index);
                    EditorGUILayout.LabelField($"Targets: {GetCount(targetLabel)} ({targetLabel})");
                    if (GUILayout.Button("Select in Project", GUILayout.Width(140)))
                    {
                        FlushIfDirty();
                        AssetSwapLabelHelper.PingAssetsByLabel(targetLabel);
                    }
                    if (GUILayout.Button("Add label to Selected", GUILayout.Width(170)))
                    {
                        FlushIfDirty();
                        AssetSwapLabelHelper.AddLabelToSelected(targetLabel);
                    }
                }

                // Variants rows. Каждый вариант — box с двумя строками:
                //   (1) «Variant K: N (label)» + Comment TextField до конца строки;
                //   (2) Select | Add label | FlexibleSpace | Apply (Apply отделён от
                //       разрушающих правок Select/AddLabel пустым пространством, чтобы
                //       случайный клик не запустил перезапись файлов).
                // Обрамление helpBox — визуально отделяет варианты друг от друга и делает
                // очевидным, какая пара строк относится к одному варианту. Indent слева
                // задаётся внешним HorizontalScope с Space(VariantIndent) — сам box
                // начинается после отступа и тянется до правого края панели.
                // Комментарий батчится через _dirty ровно как основной group.comment.
                for (var k = 1; k <= group.variantsCount; k++)
                {
                    var variantLabel = AssetSwapLabelHelper.VariantLabel(group.index, k);

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(VariantIndent);
                        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                        {
                            // (1) заголовок + Comment.
                            using (new EditorGUILayout.HorizontalScope())
                            {
                                EditorGUILayout.LabelField(
                                    $"Variant{k}: {GetCount(variantLabel)} ({variantLabel})",
                                    GUILayout.Width(260 - VariantIndent));

                                var idx = k - 1;
                                var current = idx < group.variantComments.Count
                                    ? group.variantComments[idx]
                                    : string.Empty;
                                EditorGUI.BeginChangeCheck();
                                var next = EditorGUILayout.TextField(current);
                                if (EditorGUI.EndChangeCheck())
                                {
                                    while (group.variantComments.Count <= idx)
                                        group.variantComments.Add(string.Empty);
                                    group.variantComments[idx] = next;
                                    _dirty = true;
                                }
                            }

                            // (2) кнопки.
                            using (new EditorGUILayout.HorizontalScope())
                            {
                                if (GUILayout.Button("Select", GUILayout.Width(70)))
                                {
                                    FlushIfDirty();
                                    AssetSwapLabelHelper.PingAssetsByLabel(variantLabel);
                                }
                                if (GUILayout.Button("Add label", GUILayout.Width(80)))
                                {
                                    FlushIfDirty();
                                    AssetSwapLabelHelper.AddLabelToSelected(variantLabel);
                                }
                                if (GUILayout.Button("Remove Variant", GUILayout.Width(110)))
                                    RemoveVariant(group, k);
                                GUILayout.FlexibleSpace();
                                if (GUILayout.Button("Apply", GUILayout.Width(70)))
                                {
                                    FlushIfDirty();
                                    var applyGroup = group.index;
                                    var applyK = k;
                                    RunApply(applyGroup, applyK).Forget();
                                }
                            }
                        }
                    }
                }
            }
            EditorGUILayout.Space();
        }

        private void ExportSettings()
        {
            FlushIfDirty();
            var path = EditorUtility.SaveFilePanel("Экспорт настроек AssetSwap", "", "AssetSwapSettings", "txt");
            if (!string.IsNullOrEmpty(path))
            {
                try
                {
                    System.IO.File.WriteAllText(path, AssetSwapSettings.instance.ToTransferText());
                    Debug.Log($"[AssetSwap] Settings exported: {path}");
                }
                catch (System.IO.IOException e)
                {
                    EditorUtility.DisplayDialog("Экспорт настроек", $"Не удалось записать файл:\n{e.Message}", "OK");
                }
            }

            // Модальный диалог посреди OnGUI ломает раскладку текущего кадра — выйти и перерисовать заново
            GUIUtility.ExitGUI();
        }

        /// <summary>
        /// Заменить группы группами из файла после подтверждения. Счётчики, выбор в панели управления и итоги Match
        /// сбрасываются — они относились к прежним группам
        /// </summary>
        private void ImportSettings()
        {
            FlushIfDirty();
            var path = EditorUtility.OpenFilePanel("Импорт настроек AssetSwap", "", "txt");
            if (!string.IsNullOrEmpty(path) && EditorUtility.DisplayDialog("Импорт настроек",
                    $"Заменить группы AssetSwap группами из файла?\n{path}\n\nТекущие группы будут перезаписаны. " +
                    "Нужны — сперва сохраните их «Экспорт настроек». Метки ассетов не меняются: в этом проекте их " +
                    "нужно расставить заново (Add label to Selected / Add label).", "Заменить", "Отмена"))
            {
                string error;
                try
                {
                    if (AssetSwapSettings.instance.ApplyTransferText(System.IO.File.ReadAllText(path), out error))
                    {
                        _counts.Clear();
                        _selectedVariant.Clear();
                        _matchedVariant.Clear();
                        Debug.Log($"[AssetSwap] Settings imported: {path}");
                    }
                }
                catch (System.IO.IOException e)
                {
                    error = e.Message;
                }

                if (error != null)
                    EditorUtility.DisplayDialog("Импорт настроек", $"Настройки не изменены: {error}", "OK");
            }

            GUIUtility.ExitGUI();
        }

        /// <summary>
        /// Удалить вариант K группы после подтверждения. Номера вариантов после K сдвигаются вниз: вместе с ними
        /// сдвигаются счётчики страницы; выбор в панели управления и итог Match группы сбрасываются — их номера
        /// больше не те
        /// </summary>
        private void RemoveVariant(AssetSwapGroup group, int k)
        {
            var shifted = k < group.variantsCount
                ? $"\n\nVariant{k + 1}…Variant{group.variantsCount} will be renumbered to " +
                  $"Variant{k}…Variant{group.variantsCount - 1} (labels and comments move with them). " +
                  "Build scripts that select variants of this group by number must be updated; " +
                  "selection by comment is not affected."
                : string.Empty;
            if (!EditorUtility.DisplayDialog(
                    "Remove variant",
                    $"Remove {VariantTitle(group, k)} from AssetGroup{group.index}? " +
                    $"Label '{AssetSwapLabelHelper.VariantLabel(group.index, k)}' will be stripped from project " +
                    "assets. Content of variant-files and targets stays; can be undone via git." + shifted,
                    "Remove", "Cancel"))
                return;

            FlushIfDirty();
            var count = group.variantsCount;
            if (AssetSwapController.RemoveVariant(group.index, k))
            {
                for (var j = k; j < count; j++)
                    _counts[AssetSwapLabelHelper.VariantLabel(group.index, j)] =
                        GetCount(AssetSwapLabelHelper.VariantLabel(group.index, j + 1));
                _counts.Remove(AssetSwapLabelHelper.VariantLabel(group.index, count));
                _selectedVariant.Remove(group.index);
                _matchedVariant.Remove(group.index);
                Debug.Log($"[AssetSwap] AssetGroup{group.index}: removed Variant{k}.");
            }

            GUIUtility.ExitGUI();
        }

        // === async-обёртки под fire-and-forget из OnGUI. Держат _busy, гарантируют
        // Repaint страницы по завершению, ловят исключения (иначе fire-and-forget
        // проглотит их в дефолтном UniTaskScheduler).

        // Инкрементальный писатель счётчиков: async-операции контроллера прокидывают его
        // в ValidateInternalAsync, тот вызывает WriteCount сразу после FindAssetsByLabel.
        // Без Clear — цифры чужих групп остаются на месте, ничто не «обнуляется на Apply».
        private void WriteCount(string label, int count) => _counts[label] = count;

        private async UniTaskVoid RunValidate(int groupIndex)
        {
            _busy = true;
            try
            {
                var ok = await AssetSwapController.ValidateAsync(groupIndex, showProgressBar: true, WriteCount);
                Debug.Log(ok
                    ? $"[AssetSwap] AssetGroup{groupIndex}: validation passed."
                    : $"[AssetSwap] AssetGroup{groupIndex}: validation failed (or cancelled).");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[AssetSwap] Validate crashed: {e}");
            }
            finally
            {
                _busy = false;
                Repaint();
            }
        }

        private async UniTaskVoid RunValidateAll()
        {
            _busy = true;
            try
            {
                var ok = await AssetSwapController.ValidateAllAsync(showProgressBar: true, WriteCount);
                Debug.Log(ok
                    ? "[AssetSwap] Validation passed."
                    : "[AssetSwap] Validation failed (or cancelled). See errors above.");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[AssetSwap] Validate All crashed: {e}");
            }
            finally
            {
                _busy = false;
                Repaint();
            }
        }

        private async UniTaskVoid RunApply(int groupIndex, int variantIndex)
        {
            _busy = true;
            try
            {
                // Успешный Apply — target'ы теперь содержат этот вариант; иначе итог прежнего Match уже не достоверен
                if (await AssetSwapController.ApplyAsync(groupIndex, variantIndex, showProgressBar: true, WriteCount))
                    _matchedVariant[groupIndex] = variantIndex;
                else
                    _matchedVariant.Remove(groupIndex);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[AssetSwap] Apply crashed: {e}");
            }
            finally
            {
                _busy = false;
                Repaint();
            }
        }
    }
}
