using System;
using UnityEngine;
using Vortex.NaniExtensions.Core;
using Vortex.Sdk.Quests;
using Vortex.Sdk.Quests.Conditions;

namespace Vortex.NaniExtensions.QuestSystem.Conditions
{
    /// <summary>
    /// Условие квеста «состояние плеера Naninovel»: истинно, когда плеер играет (<c>isPlay</c> = true) или
    /// стоит (<c>isPlay</c> = false).
    /// Перепроверка — по старту и остановке плеера.
    ///
    /// Отписка снимает только свою подписку: обработчик — общий статический делегат, и безусловный <c>-=</c> из
    /// неподписанного экземпляра удалил бы подписку другого условия на то же событие.
    /// </summary>
    [Serializable]
    public class NaniPlayerState : QuestConditionLogic
    {
        [SerializeField] private bool isPlay;

        /// <summary>Подписан ли этот экземпляр</summary>
        private bool _subscribed;

        public override bool Check()
        {
            var naniPlay = NaniWrapper.NaniIsPlaying();
            return isPlay == naniPlay;
        }

        public override void InitListeners()
        {
            DisposeListeners();
            NaniWrapper.OnNaniStart += QuestController.CheckQuestStartConditions;
            NaniWrapper.OnNaniStop += QuestController.CheckQuestStartConditions;
            _subscribed = true;
        }

        public override void DisposeListeners()
        {
            if (!_subscribed)
                return;
            NaniWrapper.OnNaniStart -= QuestController.CheckQuestStartConditions;
            NaniWrapper.OnNaniStop -= QuestController.CheckQuestStartConditions;
            _subscribed = false;
        }
    }
}