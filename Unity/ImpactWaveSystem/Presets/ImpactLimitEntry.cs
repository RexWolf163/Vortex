using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.ImpactWaveSystem.Config;

namespace Vortex.Unity.ImpactWaveSystem.Presets
{
    /// <summary>Редактируемая форма одного лимита цепочки: предельное значение и признак «контроль включён».</summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class ImpactLimitEntry
    {
        [SerializeField, Tooltip("Предельное значение.")]
        private int value;

        [SerializeField, InfoBox("$EnabledInfo"), Tooltip("Включён ли контроль этого лимита.")]
        private bool isEnabled = true;

        /// <summary>Пустая запись для сериализатора; контроль включён.</summary>
        public ImpactLimitEntry()
        {
        }

        /// <summary>Запись со значением; контроль включён.</summary>
        internal ImpactLimitEntry(int value)
        {
            this.value = value;
        }

        /// <summary>Снимок лимита для ядра.</summary>
        internal ImpactLimit ToLimit() => new ImpactLimit(value, isEnabled);

#if UNITY_EDITOR
        private string EnabledInfo() => isEnabled
            ? $"Контроль включён: превышение значения {value} прерывает цепочку целиком (статус «прерван лимитом», ошибка в лог)."
            : "Контроль выключен: значение не проверяется, цепочка по этой мере не ограничивается.";
#endif
    }
}
