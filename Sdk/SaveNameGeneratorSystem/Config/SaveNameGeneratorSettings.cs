using System.Collections.Generic;
using UnityEngine;
using Vortex.Sdk.SaveNameGeneratorSystem.Logics;
using Vortex.Unity.CoreAssetsSystem;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.SaveNameGeneratorSystem.Config
{
    /// <summary>
    /// Правила генерации имени сейва: ключ метаблока сводки, имя по умолчанию и логики по убыванию приоритета.
    ///
    /// Экземпляр один (<see cref="ICoreAsset"/>): создаётся в <c>Assets/Resources/Settings/</c> контроллером
    /// Core Assets (<c>Tools → Vortex → Debug → Check Core Assets</c> либо при авторежиме — на перезагрузке домена).
    /// </summary>
    public class SaveNameGeneratorSettings : ScriptableObject, ICoreAsset
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
#if UNITY_EDITOR
        /// <summary>Самопроверка для Data Tests: ассет в папках <c>Resources</c> должен быть один.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => SelfCheckResourcesDuplicates.Check(this);
#endif

        [SerializeField, Tooltip("Ключ метаблока сводки сейва, в который пишется имя.")]
        private string metaKey = "saveName";

        [SerializeField, Tooltip("Имя, если ни одна логика не ответила. Пусто — метаблок не пишется.")]
        private string defaultName;

        [SerializeReference, Tooltip("Логики по убыванию приоритета: имя даёт первая, вернувшая непустую строку.")]
        private SaveNameLogic[] logics = new SaveNameLogic[0];

        /// <summary>Ключ метаблока сводки сейва</summary>
        public string MetaKey => metaKey;

        /// <summary>Имя, если ни одна логика не ответила</summary>
        public string DefaultName => defaultName;

        /// <summary>Логики по убыванию приоритета</summary>
        public IReadOnlyList<SaveNameLogic> Logics => logics;
    }
}
