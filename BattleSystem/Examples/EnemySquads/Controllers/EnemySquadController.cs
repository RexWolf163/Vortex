using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Character.Controllers;
using Vortex.BattleSystem.Examples.CharacterBattle;
using Vortex.BattleSystem.Examples.EnemySquads.Settings;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.EnemySquads.Controllers
{
    /// <summary>
    /// Собирает сторону противника для состава боя по ключу отряда.
    /// </summary>
    /// <remarks>
    /// Описания персонажей берутся из Database: база должна быть загружена. Бой здесь не запускается.
    /// </remarks>
    public static class EnemySquadController
    {
        private const string Source = "BattleSystem.Examples.EnemySquads";

        /// <summary>
        /// Участники отряда по порядку из настроек — новые персонажи-мобы. Каждый вызов создаёт их заново. Номера идут
        /// от 1 и различают мобов только внутри отряда: у такого же моба на другой стороне номер может совпасть
        /// </summary>
        /// <param name="key">Ключ отряда; регистр важен</param>
        /// <returns>
        /// <c>null</c> — отряда с таким ключом нет, он пуст или кого-то из участников не создать: причина в логе.
        /// Пустой и неполной сторона не бывает
        /// </returns>
        /// <exception cref="InvalidOperationException">Нет ассета настроек</exception>
        public static IReadOnlyList<IBattleParticipant> CreateSide(string key)
        {
            var squad = LoadSettings().Find(key);
            if (squad == null)
            {
                Error($"Отряда противника «{key}» в настройках нет.");
                return null;
            }

            if (squad.Members.Count == 0)
            {
                Error($"В отряде противника «{key}» нет участников.");
                return null;
            }

            var side = new IBattleParticipant[squad.Members.Count];
            for (var i = 0; i < side.Length; i++)
            {
                var member = squad.Members[i];
                var character = ExampleCharacterController.Create(member.CharacterGuid, member.Level);
                if (character == null)
                {
                    Error($"Отряд противника «{key}» не собран: участник {i + 1} не создан, причина выше в логе.");
                    return null;
                }

                side[i] = CharacterParticipant.CreateMob(character, i + 1);
            }

            return side;
        }

        private static BattleSystemEnemySquadsSettings LoadSettings()
        {
            var settings =
                Resources.Load<BattleSystemEnemySquadsSettings>(BattleSystemEnemySquadsSettings.ResourcePath);
            if (settings != null)
                return settings;

            throw new InvalidOperationException("Ассет настроек отрядов противника не найден по пути Resources/" +
                                                BattleSystemEnemySquadsSettings.ResourcePath + ".");
        }

        private static void Error(string message) => Log.Print(LogLevel.Error, message, Source);
    }
}
