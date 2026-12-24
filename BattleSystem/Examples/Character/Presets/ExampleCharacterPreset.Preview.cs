#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Abstractions;
using Vortex.BattleSystem.Examples.Character.Controllers;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Character.Settings;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.Character.Presets
{
    /// <summary>
    /// Предпросмотр персонажа в инспекторе: характеристики и открытые способности на выбранном уровне. Считают те же
    /// операции, что и в игре. Только показ: в ассет ничего не пишется.
    /// </summary>
    /// <remarks>
    /// Любое исключение расчёта показано текстом в строке своей характеристики и рисование не обрывает; остальные строки
    /// считаются как обычно. В консоль оно не пишется: строки считаются при каждой отрисовке.
    /// </remarks>
    public sealed partial class ExampleCharacterPreset
    {
        private int _previewLevel = ExampleCharacterController.MinLevel;
        private List<(string Title, string Text)> _previewLines = new();

        /// <summary>Уровень и строки предпросмотра</summary>
        [OnInspectorGUI, PropertyOrder(2)]
        private void DrawPreview()
        {
            // Строки — только на Layout: ввод уровня посреди другого события не меняет их число до следующей отрисовки
            if (Event.current.type == EventType.Layout)
                _previewLines = CollectPreview();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Предпросмотр", EditorStyles.boldLabel);
            _previewLevel = Math.Max(ExampleCharacterController.MinLevel,
                EditorGUILayout.IntField("Уровень", _previewLevel));
            foreach (var (title, text) in _previewLines)
                EditorGUILayout.LabelField(title, text, EditorStyles.wordWrappedLabel);
        }

        private List<(string Title, string Text)> CollectPreview()
        {
            var lines = new List<(string Title, string Text)>();
            ExampleCharacterDefinition record;
            try
            {
                record = ShownRecord;
            }
            catch (Exception exception)
            {
                lines.Add(("Показать нечего", Describe(exception)));
                return lines;
            }

            if (record.Composition == null)
            {
                lines.Add(("Показать нечего", "описание не собралось, причина — в замечаниях выше"));
                return lines;
            }

            CollectCharacteristics(lines, record);
            CollectAbilities(lines, record);
            return lines;
        }

        private void CollectCharacteristics(List<(string Title, string Text)> lines, ExampleCharacterDefinition record)
        {
            var settings = BattleSystemCharacterSettings.FindInEditor();
            if (settings == null || !settings.HasGrowthFormula)
            {
                lines.Add(("Характеристики", settings == null
                    ? BattleSystemCharacterSettings.NoAssetProblem
                    : BattleSystemCharacterSettings.NoFormulaProblem));
                return;
            }

            foreach (var (key, _, title) in CharacteristicRows.All)
                lines.Add((title, DescribeCharacteristic(record, key, settings.GrowthFormula)));
        }

        private string DescribeCharacteristic(ExampleCharacterDefinition record, string key, GrowthFormula formula)
        {
            try
            {
                var value = ExampleCharacterController.GetCharacteristic(record, key, _previewLevel, formula);
                return ((decimal)value / FixedPoint.Scale).ToString("0.##");
            }
            catch (Exception exception)
            {
                return Describe(exception);
            }
        }

        private void CollectAbilities(List<(string Title, string Text)> lines, ExampleCharacterDefinition record)
        {
            var number = 0;
            foreach (var guid in ExampleCharacterController.GetOpenAbilities(record, _previewLevel))
                lines.Add((++number == 1 ? "Обычная атака" : $"Способность {number}", DescribeAbility(guid)));
        }

        private static string DescribeAbility(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return "не задана";
            return FindAbility(guid)?.Name ?? $"«{guid}» — в Database нет";
        }

        private static string Describe(Exception exception) => $"{exception.GetType().Name}: {exception.Message}";
    }
}
#endif
