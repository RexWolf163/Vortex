#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Sdk.OnlineShopSystem.Presets;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Редакторная часть: имя файла по названию, новый guid для копии, самопроверка товара и её показ под полями.
    /// </summary>
    public abstract partial class OnlineGoods : ISelfCheck
    {
        /// <summary>
        /// Срок показанных замечаний, сек: guid сверяется с другими ассетами, а их правка этот ассет не уведомляет
        /// </summary>
        private const double ShownIssuesLifetime = 1.0;

        /// <summary>Задержка переименования файла после последнего ввода названия, сек</summary>
        private const double RenameDelay = 1.0;

        private IReadOnlyList<SelfCheckIssue> _shownIssues;
        private double _shownIssuesTime;

        /// <summary>Время редактора, когда файл будет переименован; каждый ввод его сдвигает</summary>
        private double _renameAt;

        /// <summary>Самопроверка товара; ассет не меняется</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            // Только предупреждение: о самом незаданном компоненте ошибкой сообщат правила
            MissingReferenceCheck.Collect(this, SelfCheckIssueKind.Warning, issues);
            OnlineGoodsAssetCheck.CollectIssues(this, issues);

            var problems = new List<GoodsProblem>();
            var logics = OnlineGoodsRules.GetLogics(this);
            OnlineGoodsRules.CollectProblems(this, logics, problems);
            foreach (var problem in problems)
                issues.Add(new SelfCheckIssue(problem.Path, SelfCheckIssueKind.Error, problem.Message));

            // Замечания самих логик, если те умеют себя проверять
            foreach (var entry in logics)
                issues.AddNested(entry.Path, entry.Logic);
            return issues;
        }

        /// <summary>Вариант издания: guid у него от оригинала, менять его нельзя</summary>
        private bool IsVariant() => OnlineGoodsFinder.IsInEditorFolder(AssetDatabase.GetAssetPath(this));

        /// <summary>Сделать копию ассета новым товаром</summary>
        [Button("Новый guid"), HideIf("IsVariant"), PropertyOrder(1)]
        private void ResetGuid()
        {
            // Кнопку скрывает первый из выделенных ассетов, а нажатие доходит до каждого
            if (IsVariant())
            {
                Debug.LogError($"[OnlineShop] «{AssetDatabase.GetAssetPath(this)}» — вариант издания: guid у него от " +
                               "оригинала и не меняется.", this);
                return;
            }

            if (!EditorUtility.DisplayDialog("Новый guid товара",
                    $"Ассет «{name}» станет другим товаром: купившие его потеряют права, а строка в таблице провайдера " +
                    "перестанет на него указывать.\n\nНажимать только у копии, из которой делается новый товар.",
                    "Сменить guid", "Отмена"))
                return;

            Undo.RecordObject(this, "Новый guid товара");
            guid = Crypto.GetNewGuid();
            EditorUtility.SetDirty(this);
            _shownIssues = null;
        }

        /// <summary>
        /// Ввод названия: файл переименовывается через <see cref="RenameDelay"/> после последнего ввода, а не на каждый
        /// символ
        /// </summary>
        private void OnNameChanged()
        {
            _renameAt = EditorApplication.timeSinceStartup + RenameDelay;
            EditorApplication.update -= WaitRename;
            EditorApplication.update += WaitRename;
        }

        private void WaitRename()
        {
            // Ассет могли удалить за время ожидания
            if (this == null)
            {
                EditorApplication.update -= WaitRename;
                return;
            }

            if (EditorApplication.timeSinceStartup < _renameAt)
                return;

            EditorApplication.update -= WaitRename;
            RenameFile();
        }

        /// <summary>
        /// Дать файлу имя по названию товара. Имя занято — добавляется номер. Вариант издания не переименовывается: по
        /// имени файла подмена находит его оригинал
        /// </summary>
        private void RenameFile()
        {
            var fileName = GetFileName(nameGoods);
            if (fileName.Length == 0 || IsVariant())
                return;

            var path = AssetDatabase.GetAssetPath(this);
            var folder = path.Substring(0, path.LastIndexOf('/') + 1);
            var freeName = fileName;
            // Свой файл имя не занимает: иначе не сменить регистр букв
            for (var number = 1; IsTaken($"{folder}{freeName}.asset", path); number++)
                freeName = $"{fileName} ({number})";
            if (freeName == name)
                return;

            var error = AssetDatabase.RenameAsset(path, freeName);
            if (error.Length > 0)
            {
                Debug.LogError($"[OnlineShop] «{path}» не переименован в «{freeName}»: {error}", this);
                return;
            }

            AssetDatabase.SaveAssetIfDirty(this);
        }

        private static bool IsTaken(string path, string ownPath) =>
            !string.Equals(path, ownPath, StringComparison.OrdinalIgnoreCase) && AssetDatabase.AssetPathExists(path);

        /// <summary>Название без знаков, которые в имени файла лишние или запрещены; может оказаться пустым</summary>
        private static string GetFileName(string goodsName) =>
            Regex.Replace(Regex.Replace(goodsName, @"[^\w\s-]", ""), @"\s+", " ").Trim();

        /// <summary>Замечания под полями. Обновляются только на разметке: между ней и отрисовкой их число не меняется</summary>
        [OnInspectorGUI, PropertyOrder(2)]
        private void DrawSelfCheck()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_shownIssues == null ||
                Event.current.type == EventType.Layout && now - _shownIssuesTime > ShownIssuesLifetime)
            {
                _shownIssues = SelfCheck();
                _shownIssuesTime = now;
            }

            SelfCheckBox.Draw(_shownIssues);
        }
    }
}
#endif
