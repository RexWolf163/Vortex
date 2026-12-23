using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.ImpactWaveSystem.Controllers;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Действия пешки за ход: сколько оплаченных применений обычной атаки и умений было с начала её последнего хода; до
    /// первого хода — с рождения. Что считать действием и когда обнулять, решает пакет; здесь только числа.
    /// </summary>
    /// <remarks>
    /// Применение, прерванное после оплаты, считается, отказ — нет. Расширение должно стоять в списке расширений пешки в
    /// настройках боя. Имя типа, пространство имён, сборка и имена свойств — формат сохранения: не менять. С
    /// <c>PawnActionCounters</c> основы не связано: те счётчики живут одно действие.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class TurnActionCounters : IPawnExtension
    {
        private readonly ImpactCounter _attacks = new();

        private readonly ImpactCounter _skills = new();

        /// <summary>Применений обычной атаки; в пробе — число пробы</summary>
        public int Attacks
        {
            get => _attacks.Value;
            internal set => _attacks.SetValue(value);
        }

        /// <summary>Применений прочих способностей; в пробе — число пробы</summary>
        public int Skills
        {
            get => _skills.Value;
            internal set => _skills.SetValue(value);
        }

        IReadOnlyList<ImpactCounter> IPawnExtension.GetWaveCounters() => new[] { _attacks, _skills };
    }
}
