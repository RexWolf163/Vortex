using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    [CreateAssetMenu(menuName = "BattleGame/Battle Game Prefabs Settings")]
    public class PrefabBinder : ScriptableObject
    {
        [Serializable]
        public struct Bind
        {
            [SerializeField, DbRecord(typeof(ExampleCharacterDefinition)), HideLabel, HorizontalGroup]
            private string id;

            [SerializeField, HideLabel, HorizontalGroup]
            private AssetReference prefab;

            public string Id => id;

            public AssetReference Prefab => prefab;
        }

        [SerializeField]
        [InfoBox("Тип пешек биндера (например, Hero, Enemy): по нему инструменты выбирают опорную пешку для новых " +
                 "префабов — фабрика ассетов берёт опорную пешку своего типа. Пусто — тип без имени.")]
        private string pawnType;

        [SerializeField] private Bind[] list = new Bind[0];

        /// <summary>Тип пешек биндера; не задан — пустая строка</summary>
        public string PawnType => pawnType ?? string.Empty;

        public Bind[] List => list;
    }
}