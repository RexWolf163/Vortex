using System;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.BattleSystem.Examples.BattleUi.DataTests
{
    /// <summary>
    /// Данные боя этой игры: бои сценариев начнутся (<see cref="BattleRequestsCheck"/>), а записям есть что показать
    /// игроку (<see cref="BattleRecordsCheck"/>).
    /// </summary>
    /// <remarks>
    /// Правила самих данных боя проверяет раздел «Battle», настройки по отдельности — раздел Self Checks. Пресеты в папках,
    /// исключённых из проверок, не видны.
    /// </remarks>
    public sealed class GameBattleDataCheck : IDataCheck
    {
        /// <summary>Идентификатор проверки</summary>
        public const string CheckId = "battle-game";

        /// <inheritdoc />
        public string Id => CheckId;

        /// <inheritdoc />
        public string Title => "Battle Game";

        /// <inheritdoc />
        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var run = new GameBattleCheckRun(settings, progress);
            BattleRequestsCheck.Run(run);
            BattleRecordsCheck.Run(run);
            return new CheckReport(CheckId, Title, DateTime.Now, GameBattleCheckRun.Categories, run.Findings,
                run.ScannedFiles, 0);
        }

        [MenuItem(DataTestsMenu.Root + "Battle Game", false, DataTestsMenu.ChecksPriority + 64)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<GameBattleDataCheck>();
    }
}
