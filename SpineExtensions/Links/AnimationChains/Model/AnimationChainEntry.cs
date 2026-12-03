using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.SpineExtensions.Links.AnimationChains.Model
{
    /// <summary>
    /// Строка условного входа <see cref="AnimationChain"/> без привязки к скелету: имя анимации канала, при которой
    /// строка срабатывает, и имя анимации входа. Имена разрешаются по скелету цепочки-владельца; вне цепочки строка
    /// не используется. Пустое условие не срабатывает никогда (ошибка проверки цепочки), пустой вход — сразу целевая
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public sealed class AnimationChainEntry
    {
        [SerializeField,
         Tooltip("Анимация канала в момент запуска, при которой срабатывает строка. Пусто — строка не срабатывает (ошибка проверки).")]
        private string condition;

        [SerializeField, Tooltip("Анимация входа. Пусто — сразу целевая анимация.")]
        private string incoming;

        /// <summary>Анимация канала, при которой срабатывает строка; пусто — не срабатывает</summary>
        public string Condition => condition;

        /// <summary>Анимация входа; пусто — сразу целевая</summary>
        public string Incoming => incoming;

        public AnimationChainEntry()
        {
        }

        public AnimationChainEntry(string condition, string incoming)
        {
            this.condition = condition;
            this.incoming = incoming;
        }
    }
}
