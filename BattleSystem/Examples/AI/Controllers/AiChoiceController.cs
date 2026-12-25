using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.AI.Abstractions;
using Vortex.BattleSystem.Examples.AI.Model;
using Vortex.BattleSystem.Examples.AI.Settings;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.CharacterBattle;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AI.Controllers
{
    /// <summary>
    /// Какой ИИ у пешки: на её первом ходу выбирает строку списка и записывает ключ, дальше находит её по ключу.
    /// Единственный, кто пишет <see cref="SelectedAi"/>.
    /// </summary>
    internal static class AiChoiceController
    {
        /// <summary>Настройки ИИ из настроек боя</summary>
        /// <exception cref="InvalidOperationException">Настроек ИИ нет</exception>
        internal static BattleAiSettings GetSettings() => BattleBus.GetExtension<BattleAiSettings>() ??
                                                          throw new InvalidOperationException(
                                                              $"В настройках боя нет {nameof(BattleAiSettings)}.");

        /// <summary>
        /// ИИ пешки; ещё не выбран — выбрать броском боя. Звать в её ходу, вне рассылок боя и при опущенном признаке
        /// превью
        /// </summary>
        /// <param name="pawn">Ходящая пешка</param>
        /// <exception cref="InvalidOperationException">
        /// Нет настроек, расширения пешки, описания персонажа, подходящей строки, строки с запомненным ключом или ИИ в ней
        /// </exception>
        internal static PawnAi GetAi(ExamplePawn pawn)
        {
            var selected = pawn.GetExtension<SelectedAi>();
            var list = GetList(pawn);
            if (string.IsNullOrEmpty(selected.Key))
                selected.Key = Choose(pawn, list).Key;

            var row = list.Find(selected.Key) ?? throw new InvalidOperationException(
                $"ИИ «{selected.Key}» пешки {pawn} в её списке ИИ нет: ключ строки переименован или строка удалена.");
            return row.Ai ?? throw new InvalidOperationException($"В строке «{row.Key}» списка ИИ не выбран ИИ.");
        }

        /// <summary>Список пешки: свой из пресета персонажа, иначе общий</summary>
        private static AiList GetList(ExamplePawn pawn) =>
            CharacterParticipant.GetDefinition(pawn).GetExtension<CharacterAiList>()?.List ?? GetSettings().CommonList;

        /// <summary>Одна из подходящих строк — случайно, по весам</summary>
        private static AiRow Choose(ExamplePawn pawn, AiList list)
        {
            var suitable = list.Rows.Where(row => row.IsSuitable()).ToList();
            if (suitable.Count == 0)
                throw new InvalidOperationException($"Пешке {pawn} не подходит ни одна строка списка ИИ.");
            var row = Pick(suitable);
            return string.IsNullOrEmpty(row.Key)
                ? throw new InvalidOperationException($"У выпавшей пешке {pawn} строки списка ИИ не задан ключ.")
                : row;
        }

        /// <summary>Бросок одной кости на сумму весов: выпавшее число считается по строкам в порядке списка</summary>
        private static AiRow Pick(IReadOnlyList<AiRow> rows)
        {
            var total = rows.Sum(row => row.Weight);
            var roll = (int)BattleBus.Roll(checked((byte)total));
            if (roll < 1 || roll > total)
                throw new InvalidOperationException(
                    $"Выбор ИИ: логика броска боя ответила {roll} на кость в {total} граней.");

            var index = 0;
            while (roll > rows[index].Weight)
                roll -= rows[index++].Weight;
            return rows[index];
        }
    }
}
