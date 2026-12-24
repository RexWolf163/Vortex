using System;
using UnityEngine;
using Vortex.Core.AssetHandleSystem;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.Battlefields.Model
{
    /// <summary>Поле боя: ключ и ссылка на префаб фона.</summary>
    [Serializable, ClassLabel("$Label")]
    internal sealed class Battlefield
    {
        [SerializeField, Tooltip("Ключ, по которому поле выбирают. Не повторяется; регистр важен.")]
        private string key;

        [SerializeReference, Tooltip("Префаб фона. Прямая ссылка держит его в памяти вместе с настройками, " +
                                     "Addressables загружает по требованию.")]
        private AssetHandle<GameObject> prefab;

        /// <summary>Ключ поля</summary>
        internal string Key => key;

        /// <summary>Ссылка на префаб; <c>null</c> — ошибка настройки</summary>
        internal AssetHandle<GameObject> Prefab => prefab;

        private string Label() => string.IsNullOrEmpty(key) ? "(без ключа)" : key;
    }
}
