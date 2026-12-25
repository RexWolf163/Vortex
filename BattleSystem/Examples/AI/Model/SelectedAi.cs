using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AI.Model
{
    /// <summary>
    /// ИИ, который достался мобу: ключ строки его списка. Пуст до первого хода моба, пишется один раз и держится до конца
    /// боя, в том числе через сохранение.
    /// </summary>
    /// <remarks>
    /// Расширение должно стоять в списке расширений пешки в настройках боя. Сам список и строку ключ не называет: их
    /// находит выбор ИИ. Имя типа, пространство имён, сборка и имя свойства — формат сохранения: не менять.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class SelectedAi : IPawnExtension
    {
        /// <summary>Ключ строки списка ИИ; пусто — ИИ ещё не выбран</summary>
        public string Key { get; internal set; }
    }
}
