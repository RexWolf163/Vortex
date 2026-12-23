using System.Collections.Generic;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Применения товаров, которые ещё не записаны сейвом: все и та их часть, что была сделана к началу идущего сейва.
    /// Живёт только в памяти.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Меняет данные один писатель; остальной код пакета только читает.</item>
    /// <item>Удачный сейв переносит в счётчик только <see cref="InCurrentSave"/>: применённое после начала записи могло в
    /// сейв не попасть и ждёт следующего.</item>
    /// <item><see cref="InCurrentSave"/> входит в <see cref="Applied"/> и по каждому товару не больше его.</item>
    /// <item>Вне идущего сейва <see cref="InCurrentSave"/> не читать: после неудачной записи там остаётся устаревшая часть.
    /// Идёт ли сейв, по нему не узнать.</item>
    /// <item>Новая игра и загрузка стирают всё. Выход из игры ничего не стирает: сейв, поставленный в очередь до него, ещё
    /// запишет эту игру.</item>
    /// </list>
    /// </remarks>
    internal sealed class UnsavedUses
    {
        /// <summary>Guid товара → сколько применений не записано</summary>
        internal Dictionary<string, int> Applied { get; } = new();

        /// <summary>Guid товара → сколько из них было сделано к началу идущего сейва</summary>
        internal Dictionary<string, int> InCurrentSave { get; } = new();
    }
}
