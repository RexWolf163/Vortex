using System;
using System.Collections.Generic;
using Vortex.Sdk.OnlineShopSystem.Model;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Единственный писатель применений, которые ещё не записаны сейвом (<see cref="UnsavedUses"/>).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Идёт ли сейв, писатель не знает: операцию под свой момент выбирает вызывающий.</item>
    /// <item>Удачный сейв: <see cref="TakeSaved"/>, затем <see cref="GoodsRightsController.AddUses"/>, затем фиксация
    /// модуля прав. В обратном порядке сбой посередине засчитал бы применения дважды. До начала проверить, что
    /// глобальное хранилище загружено: иначе применения уже забраны, а счётчик не вырос.</item>
    /// <item>Неудачный сейв операций не требует: применения ждут следующего, снимок перепишет его начало.</item>
    /// </list>
    /// </remarks>
    internal static class UnsavedUsesController
    {
        /// <summary>
        /// Учесть применения товара. Применённое во время идущего сейва в его снимок не попадает и ждёт следующего
        /// </summary>
        /// <param name="data">Применения до записи сейвом</param>
        /// <param name="itemGuid">Guid товара</param>
        /// <param name="count">Сколько раз применён, не меньше 1</param>
        /// <exception cref="ArgumentException">Guid пуст или число меньше 1</exception>
        internal static void AddApplied(this UnsavedUses data, string itemGuid, int count)
        {
            if (string.IsNullOrEmpty(itemGuid))
                throw new ArgumentException("Guid товара пуст.", nameof(itemGuid));
            if (count < 1)
                throw new ArgumentException($"Товар «{itemGuid}»: число применений {count} меньше 1.", nameof(count));

            data.Applied.TryGetValue(itemGuid, out var applied);
            data.Applied[itemGuid] = applied + count;
        }

        /// <summary>Начался сейв: запомнить, что применено к этому моменту. Прежний снимок заменяется целиком</summary>
        /// <param name="data">Применения до записи сейвом</param>
        internal static void SnapshotForSave(this UnsavedUses data) => CopyTo(data.Applied, data.InCurrentSave);

        /// <summary>
        /// Сейв записан: забрать применения, которые он сохранил. Снимок после этого пуст, повторный вызов вернёт пустой
        /// набор
        /// </summary>
        /// <param name="data">Применения до записи сейвом</param>
        /// <returns>Guid товара → сколько применений записано; отдельный экземпляр</returns>
        /// <exception cref="InvalidOperationException">В снимке больше, чем применено; ничего не изменено</exception>
        internal static Dictionary<string, int> TakeSaved(this UnsavedUses data)
        {
            foreach (var pair in data.InCurrentSave)
                if (!data.Applied.TryGetValue(pair.Key, out var applied) || applied < pair.Value)
                    throw new InvalidOperationException(
                        $"Товар «{pair.Key}»: в сейве применений {pair.Value}, а учтено {applied}.");

            var saved = new Dictionary<string, int>(data.InCurrentSave);
            foreach (var pair in saved)
            {
                var rest = data.Applied[pair.Key] - pair.Value;
                if (rest > 0)
                    data.Applied[pair.Key] = rest;
                else
                    data.Applied.Remove(pair.Key);
            }

            data.InCurrentSave.Clear();
            return saved;
        }

        /// <summary>
        /// Забыть всё: новая игра или загрузка сейва. Незаписанное можно будет получить снова. Выход из игры — не повод:
        /// сейв, поставленный в очередь до него, ещё запишет эту игру
        /// </summary>
        /// <remarks>
        /// Новая игра стирает и снимок идущего сейва: если он удастся, записанное в нём можно будет получить ещё раз.
        /// Засчитать его нельзя: новая игра сразу обнуляет данные, и в сейв могла попасть уже пустая игра — игрок потерял
        /// бы оплаченное
        /// </remarks>
        /// <param name="data">Применения до записи сейвом</param>
        internal static void Forget(this UnsavedUses data)
        {
            data.Applied.Clear();
            data.InCurrentSave.Clear();
        }

        private static void CopyTo(Dictionary<string, int> source, Dictionary<string, int> target)
        {
            target.Clear();
            foreach (var pair in source)
                target[pair.Key] = pair.Value;
        }
    }
}
