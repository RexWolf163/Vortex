using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Common;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.CharacterBattle;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.DatabaseSystem.Attributes;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.StateSwitcher;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Fighters
{
    /// <summary>
    /// Ось «id персонажа»: переключает свитчер в состояние, привязанное к записи персонажа
    /// (<see cref="ExampleCharacterDefinition"/>), из которой родился боец. Данных в контейнере нет, записи нет в привязках
    /// или у привязки не задано состояние — <see cref="defaultState"/>.
    /// Сам — хранилище показываемого бойца (<see cref="GetData{T}"/> с <see cref="PawnShowData"/>) и guid его записи (с
    /// <c>string</c>)
    /// </summary>
    public class FighterIdSwitchHandler : DataStorageView<PawnShowData>, IDataStorage
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [Serializable]
        public class Bind : ISwitcherBind
        {
            [SerializeField, DbRecord(typeof(ExampleCharacterDefinition)), HideLabel, HorizontalGroup]
            private string id;

            /// <summary>
            /// Состояние свитчера; -1 — не задано (создаётся синхронизацией)
            /// </summary>
            [SerializeField, HideLabel, HorizontalGroup, ValueSelector("GetStates")]
            private int state = -1;

            public string Id => id;

            public int State => state;

#if UNITY_EDITOR
            [NonSerialized] internal FighterIdSwitchHandler owner;

            void ISwitcherBind.SetState(int value) => state = value;

            private Dictionary<string, int> GetStates()
            {
                var states = new Dictionary<string, int> { { "[Нет]", -1 } };
                if (owner != null)
                    foreach (var pair in owner.GetStates())
                        states.TryAdd(pair.Key, pair.Value);
                return states;
            }
#endif
        }

        [SerializeField] private UIStateSwitcher switcher;

        /// <summary>
        /// Состояние свитчера без данных или без привязки записи бойца (Unknown)
        /// </summary>
        [SerializeField, ValueSelector("GetStates")]
        private int defaultState;

        [SerializeField, OnInspectorGUI("LinkBinds", false)]
        [InfoBox("$DuplicatesError", InfoMessageType.Error, "HasDuplicates")]
        private Bind[] binds = new Bind[0];

        /// <summary>
        /// Смена показываемого бойца
        /// </summary>
        public event Action OnUpdateLink;

        /// <summary>
        /// Боец, состояние которого показывает свитчер; показан <see cref="defaultState"/> — <c>null</c>
        /// </summary>
        private PawnShowData _shown;

        /// <summary>
        /// Показываемый боец — <c>GetData&lt;PawnShowData&gt;()</c>, guid его записи — <c>GetData&lt;string&gt;()</c>
        /// </summary>
        public T GetData<T>() where T : class => _shown as T ?? (_shown == null ? null : GetGuid(_shown) as T);

        protected override void Init()
        {
            base.Init();
            if (Data == null)
                Show(defaultState, null);
        }

        /// <summary>
        /// Привязан боец
        /// </summary>
        protected override void OnDataUpdated()
        {
            var state = SwitcherBinds.StateOf(binds, GetGuid(Data));
            if (state >= 0)
                Show(state, Data);
            else
                Show(defaultState, null);
        }

        /// <summary>
        /// Показать бойца: сначала показываемый боец и перелинковка подписчиков, потом состояние свитчера — дочерние,
        /// которых включит свитчер, в своём <c>Init</c> сразу читают нового бойца, а не прошлого
        /// </summary>
        private void Show(int state, PawnShowData fighter)
        {
            if (fighter != _shown)
            {
                _shown = fighter;
                OnUpdateLink?.Invoke();
            }

            switcher.Set(state);
        }

        private static string GetGuid(PawnShowData fighter) =>
            CharacterParticipant.GetDefinition(fighter.Pawn).GuidPreset;

#if UNITY_EDITOR
        /// <summary>
        /// Состояния свитчера для выбора: имя → номер. Повтор имени — в выбор попадает первое состояние
        /// </summary>
        private Dictionary<string, int> GetStates() => SwitcherBinds.GetStates(switcher);

        /// <summary>
        /// Сообщение о привязках с одинаковым пресетом; повторов нет — <c>null</c>
        /// </summary>
        private string DuplicatesError() => SwitcherBinds.DuplicatesError(binds);

        private bool HasDuplicates() => DuplicatesError() != null;

        /// <summary>Самопроверка для Data Tests: повторы пресетов бойцов в привязках (то же правило, что InfoBox)</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => SwitcherBinds.DuplicateIssues(binds, nameof(binds));

        private void LinkBinds()
        {
            foreach (var bind in binds)
                if (bind != null)
                    bind.owner = this;
        }

        /// <summary>
        /// Подгонка состояний свитчера под привязки по имени пресета (<see cref="SwitcherBinds.Sync"/>)
        /// </summary>
        [Button("Синхронизировать свитчер"), ShowIf("@switcher != null")]
        private void SyncSwitcher() =>
            SwitcherBinds.Sync(this, switcher, binds, ref defaultState, "Sync Fighter Id Switcher");
#endif
    }
}
