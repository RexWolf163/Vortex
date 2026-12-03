using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.SpineExtensions.Links.AnimationChains.Model
{
    /// <summary>
    /// Настройка перехода к целевой анимации не более чем через одну входящую на одном канале одного скелета Spine.
    /// Три единицы: адресат (скелет, канал), цель (имя, признак цикла), правило выбора входа (вход по умолчанию и
    /// упорядоченный список строк <see cref="AnimationChainEntry"/>; срабатывает первая совпавшая).
    ///
    /// Строго данные: во время игры не меняется и состояния выполнения не хранит. Запуск — методы-расширения
    /// контроллера. Настройка может быть неполной — полноту проверяют самопроверка и запуск
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public sealed partial class AnimationChain
    {
        [SerializeField, ClassFilter(typeof(IHasSkeletonDataAsset)),
         Tooltip("Скелет Spine (SkeletonGraphic или SkeletonAnimation), чей канал и чьи анимации.")]
        private Component skeleton;

        [SerializeField, Min(0), Tooltip("Канал (track) скелета, на котором работает цепочка.")]
        private int channel;

        [SerializeField, Tooltip("Целевая анимация. Обязательна.")]
        private string target;

        [SerializeField, Tooltip("Цикл целевой анимации.")]
        private bool loop = true;

        [SerializeField, Tooltip("Вход, если текущая анимация канала не нашлась среди условий. Пусто — сразу целевая.")]
        private string defaultIncoming;

        [SerializeField, Tooltip("Условные входы. Срабатывает первая строка, условие которой совпало с анимацией канала.")]
        private AnimationChainEntry[] entries = new AnimationChainEntry[0];

        /// <summary>Скелет Spine: чей канал и чьи анимации</summary>
        public Component Skeleton => skeleton;

        /// <summary>Канал (track) скелета</summary>
        public int Channel => channel;

        /// <summary>Целевая анимация</summary>
        public string Target => target;

        /// <summary>Цикл целевой анимации</summary>
        public bool Loop => loop;

        /// <summary>Вход по умолчанию; пусто — сразу целевая</summary>
        public string DefaultIncoming => defaultIncoming;

        /// <summary>Условные входы в порядке приоритета</summary>
        public IReadOnlyList<AnimationChainEntry> Entries => entries;

        public AnimationChain()
        {
        }

        public AnimationChain(string target, string defaultIncoming = "", bool loop = true, int channel = 0)
        {
            this.target = target;
            this.defaultIncoming = defaultIncoming;
            this.loop = loop;
            this.channel = channel;
        }
    }
}
