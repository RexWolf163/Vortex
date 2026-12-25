using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AI.Model;
using Vortex.BattleSystem.Examples.Battle.Settings;

namespace Vortex.BattleSystem.Examples.AI.Settings
{
    /// <summary>
    /// «ИИ пешек» — элемент слота расширений настроек боя: какими сторонами управляет ИИ, сколько он ждёт перед
    /// действием и общий список ИИ для мобов без своего списка.
    /// </summary>
    /// <remarks>
    /// Правит инспектор; в бою настройки не меняются. Вместе с ними в расширениях пешки должен стоять
    /// <see cref="SelectedAi"/>. Имена типа и полей заморожены данными ассета: перенос и переименование — только с
    /// <c>[MovedFrom]</c> и <c>[FormerlySerializedAs]</c>.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class BattleAiSettings : BattleConfigExtension
    {
        [SerializeField, Tooltip("Стороны, которыми управляет ИИ: 0 — игрок, 1 — противник; без повторов. Пусто — ИИ " +
                                 "никем не управляет.")]
        private List<int> sides = new() { 1 };

        [SerializeField, Min(0f), Tooltip("Сколько секунд игрового времени ИИ ждёт перед каждым действием, чтобы " +
                                          "игрок успевал следить. На паузе игры ожидание стоит.")]
        private float pauseSeconds = 0.6f;

        [SerializeField, InlineProperty, HideLabel,
         Tooltip("Общий список: из него берут ИИ мобы, у которых в пресете нет своего.")]
        private AiList commonList = new();

        /// <summary>Что настраивает элемент — с текущими числами</summary>
        public override string Description =>
            $"ИИ пешек: стороны под ИИ — {(sides.Count == 0 ? "нет" : string.Join(", ", sides))}, пауза перед " +
            $"действием {pauseSeconds:0.##} с. На первом ходу моб берёт из подходящих строк одну, случайно по весам, и " +
            "держится её до конца боя.";

        /// <summary>
        /// Стороной управляет ИИ: способностей за неё не запускают и ход не завершают ни игрок, ни показ боя
        /// </summary>
        /// <param name="side">Сторона: 0 — игрока, 1 — противника</param>
        public bool IsControlled(int side) => sides.Contains(side);

        /// <summary>Пауза перед действием, секунды игрового времени</summary>
        internal float PauseSeconds => pauseSeconds;

        /// <summary>Общий список ИИ</summary>
        internal AiList CommonList => commonList;
    }
}
