using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Battle.Model;

namespace Vortex.BattleSystem.Examples.Battlefields.Model
{
    /// <summary>
    /// Поле, выбранное для этого боя. Задаётся при создании и дальше не меняется; сохраняется вместе с боем.
    /// </summary>
    /// <remarks>
    /// Расширение должно стоять в списке расширений боя в его настройках; при старте его передают в составе боя. Не
    /// передали — ключ пуст, бой идёт без фона. Имя типа, пространство имён, сборка и имя свойства — формат сохранения:
    /// не менять.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class BattlefieldData : IBattleExtension
    {
        /// <summary>Поле не выбрано</summary>
        public BattlefieldData()
        {
        }

        /// <summary>Поле выбрано</summary>
        /// <param name="key">
        /// Ключ поля из настроек полей; есть ли такое поле, здесь не проверяется. <c>null</c> — поле не выбрано
        /// </param>
        public BattlefieldData(string key) => Key = key ?? string.Empty;

        /// <summary>Ключ поля; пустой — поле не выбрано</summary>
        public string Key { get; private set; } = string.Empty;
    }
}
