using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.CoreAssetsSystem;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Unity.UI.VirtualCursorSystem.InputDrivers
{
    /// <summary>
    /// Настроечный ассет пакета: список подключаемых драйверов ввода курсора. <see cref="ICoreAsset"/> —
    /// авто-создаётся редактором в <c>Resources/Settings/</c>. Загружается <see cref="CursorInputLoader"/>
    /// на старте (<c>Resources.Load</c>). Порядок драйверов не важен — в контроллере last-source-wins.
    ///
    /// Failfast на загрузке: если модуль включён (<c>USING_VORTEX_CURSOR</c>), а ассета нет или
    /// <see cref="Drivers"/> пуст — <see cref="CursorInputLoader"/> кидает исключение (не тихий отказ).
    /// </summary>
    [CreateAssetMenu(fileName = "InputDriverSet", menuName = "Vortex/Cursor/Input Driver Set")]
    public class InputDriverSet : ScriptableObject, ICoreAsset
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
#if UNITY_EDITOR
        /// <summary>Самопроверка для Data Tests: ассет в папках <c>Resources</c> должен быть один.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => SelfCheckResourcesDuplicates.Check(this);
#endif

        [SerializeReference, HideReferenceObjectPicker]
        [Tooltip("Подключаемые драйверы ввода курсора. Добавляй реализации InputDriver.")]
        private InputDriver[] drivers = Array.Empty<InputDriver>();

        /// <summary>Подключаемые драйверы (элементы могут быть null — загрузчик их пропускает).</summary>
        public InputDriver[] Drivers => drivers;
    }
}
