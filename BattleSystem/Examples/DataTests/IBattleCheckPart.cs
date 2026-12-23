using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests
{
    /// <summary>Часть раздела «Battle»: одно правило о данных боя и виды проблем, которые оно находит</summary>
    /// <remarks>Состояния между прогонами не хранит, ассеты не меняет.</remarks>
    internal interface IBattleCheckPart
    {
        /// <summary>
        /// Виды проблем — подгруппы отчёта; Id уникальны в разделе. Общие <see cref="BattleCheckRun.Ok"/> и
        /// <see cref="BattleCheckRun.NoAsset"/> не объявляются
        /// </summary>
        IReadOnlyList<FindingCategory> Problems { get; }

        /// <summary>Проверить данные и дописать находки в прогон</summary>
        /// <param name="run">Прогон раздела</param>
        /// <exception cref="System.OperationCanceledException">Пользователь отменил прогон</exception>
        void Run(BattleCheckRun run);
    }
}
