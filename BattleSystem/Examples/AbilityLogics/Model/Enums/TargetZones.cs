using System;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Кого вид цели может задеть. Общая зона у двух видов — их цели могут совпасть: по ней проверка состава находит два
    /// удара по одной цели. По стороне зон складываются в один выбор виды, которые выбирает игрок. Живость и число целей
    /// зона не описывает.
    /// </summary>
    [Flags]
    public enum TargetZones
    {
        /// <summary>Никого — ошибка настройки вида</summary>
        None = 0,

        /// <summary>Сам герой</summary>
        Hero = 1,

        /// <summary>Союзники, кроме героя</summary>
        OtherAllies = 2,

        /// <summary>Враг, которого выбрал игрок</summary>
        MainEnemy = 4,

        /// <summary>Враги, кроме выбранного</summary>
        OtherEnemies = 8
    }
}
