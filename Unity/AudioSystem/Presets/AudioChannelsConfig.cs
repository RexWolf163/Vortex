using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.CoreAssetsSystem;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Unity.AudioSystem.Presets
{
    public partial class AudioChannelsConfig : ScriptableObject, ICoreAsset
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
#if UNITY_EDITOR
        /// <summary>Самопроверка для Data Tests: ассет в папках <c>Resources</c> должен быть один.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => SelfCheckResourcesDuplicates.Check(this);
#endif

        [OnValueChanged("OnChannelsChanged", true)] [SerializeField]
        private string[] channels;

        public IReadOnlyList<string> GetChannels() => channels;

#if UNITY_EDITOR
        private void OnChannelsChanged()
        {
            AudioDriver.ResetChannels();
        }
#endif
    }
}