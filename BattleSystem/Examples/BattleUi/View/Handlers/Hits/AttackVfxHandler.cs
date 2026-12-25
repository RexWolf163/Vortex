using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.EffectSpawnSystem.Attributes;
using Vortex.Sdk.EffectSpawnSystem.Bus;
using Vortex.Unity.UI.Misc;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Hits
{
    /// <summary>
    /// Эффект атакующего, летящий в цели: <see cref="Fire"/> (например, из события хореографии удара)
    /// спаунит эффект <see cref="effect"/> в точке <see cref="point"/> по эффекту на каждую цель последнего применения
    /// пешки из хранилища. Цель эффекта (<c>effectTarget</c> → <c>EffectView.Target</c>) — точка эффектов удара по
    /// пешке цели (<see cref="BattleShowBus.GetTargetHitPoints"/>); на неё свои объекты ставят хэндлеры цели эффекта
    /// (<c>EffectTargetTransformHandler</c>, <c>EffectTargetSpineHandler</c>). Целей с пешкой на поле нет — один эффект
    /// без цели. Удар по целям эффект не наносит — это событие удара (<see cref="BattleStrikeHandler"/>)
    /// </summary>
    public class AttackVfxHandler : DataStorageView<PawnShowData>
    {
        [SerializeField, EffectKey, Tooltip("Эффект из каталога эффектов.")]
        private string effect;

        [SerializeField, Tooltip("Откуда эффект: позиция спауна и поиск слоя парковки. Пусто — сам объект хэндлера.")]
        private Transform point;

        /// <summary>
        /// Точки целей текущего запуска
        /// </summary>
        private readonly List<Transform> _targets = new();

        protected override void OnDataUpdated()
        {
        }

        /// <summary>
        /// Спаунить эффект по целям. Без бойца в хранилище — ничего; эффект не задан — ошибка в лог
        /// </summary>
        [Button]
        public void Fire()
        {
            if (Data == null)
                return;
            if (string.IsNullOrEmpty(effect))
            {
                Debug.LogError($"[{nameof(AttackVfxHandler)}] Эффект не задан", this);
                return;
            }

            var origin = point != null ? point : transform;
            _targets.Clear();
            BattleShowBus.GetTargetHitPoints(Data.Pawn, _targets);
            if (_targets.Count == 0)
            {
                EffectSpawn.Spawn(origin, effect);
                return;
            }

            foreach (var target in _targets)
                EffectSpawn.Spawn(origin, effect, effectTarget: target);
            _targets.Clear();
        }
    }
}
