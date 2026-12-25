using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Squad.Controllers;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Sdk.Quests.QuestsLogics;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.BattleSystem.Examples.Squad.Quests
{
    /// <summary>
    /// Логика квеста: выдать игроку героя.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Герой уже в отряде — ошибка в лог, квест идёт дальше: герой у игрока есть.</item>
    /// <item>Выдать нельзя — исключение: контроллер квестов завершит квест с ошибкой в логе. Обычный отказ
    /// перезапускал бы нефейлящийся квест без конца.</item>
    /// <item>Между выдачей и сценарием обязана стоять <see cref="SavePoint"/>: без неё загрузка посреди сцены запустит
    /// квест с начала — сцена пойдёт заново, а повторная выдача даст ошибку в лог.</item>
    /// <item>Имена типа и поля заморожены данными квестов.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class AddPawnForPlayer : QuestLogic
    {
        [SerializeField, DbRecord(typeof(ExampleCharacterDefinition), RecordTypes.Singleton),
         Tooltip("Кого выдать. В пресете персонажа обязана быть ступень героя.")]
        private string characterGuid;

        /// <summary>Выдать героя</summary>
        /// <param name="token">Отмена логики квеста; выдача мгновенна и не отменяется</param>
        /// <returns>Всегда true: герой в отряде</returns>
        /// <exception cref="InvalidOperationException">Описания персонажа нет или в нём нет ступени героя</exception>
        public override UniTask<bool> Run(CancellationToken token)
        {
            if (!SquadController.AddHero(characterGuid) && !SquadController.IsMember(characterGuid))
                throw new InvalidOperationException(
                    $"Герой с описанием «{characterGuid}» не выдан, причина выше в логе.");
            return UniTask.FromResult(true);
        }
    }
}
