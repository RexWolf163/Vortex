using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Unity.DatabaseSystem.Attributes;
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Иконки баффов: запись баффа → иконка. Список переопределяет иконку самой записи. Выдаёт их держатель
    /// <c>BattleIconsHandler</c>, в поле которого ассет и подключается
    /// </summary>
    [CreateAssetMenu(menuName = "BattleGame/Battle Buff Icons")]
    public class BuffIconBinder : ScriptableObject
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [Serializable]
        public struct Bind
        {
            [SerializeField, DbRecord(typeof(BuffDefinition)), HorizontalGroup, HideLabel]
            private string id;

            [SerializeField, HorizontalGroup(60), PreviewField, HideLabel]
            private Sprite icon;

            public string Id => id;

            public Sprite Icon => icon;
        }

        /// <summary>
        /// Иконка баффа, которого нет в списке и у записи которого нет своей; не задана — у такого баффа иконки нет
        /// </summary>
        [SerializeField, BoxGroup("Fallback — своей иконки нет"), PreviewField, LabelText("Icon"), LabelWidth(50)]
        private Sprite fallback;

        [SerializeField, PropertySpace(8)] private Bind[] list = new Bind[0];

        public Bind[] List => list;

        /// <summary>
        /// Запасная иконка; не задана — <c>null</c>
        /// </summary>
        public Sprite Fallback => fallback;

#if UNITY_EDITOR
        /// <summary>
        /// Самопроверка для Data Tests: повтор баффа в списке и строка на удалённую запись
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() =>
            IconBinderSelfCheck.Check<BuffDefinition>(list.Select(bind => bind.Id), nameof(list));
#endif
    }
}
