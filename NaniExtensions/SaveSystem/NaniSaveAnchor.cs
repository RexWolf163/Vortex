using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Ссылка на строку сценария Naninovel, переживающая правку сценария: постоянная метка строки вместо её номера.
    /// Метка — либо стабильный id реплики (<c>|#id|</c>), либо метка вёрстки (<c>meta:SAVE=&lt;метка&gt;</c>).
    /// Путь сценария и номер строки хранит владелец якоря; поиск строки по якорю здесь не выполняется.
    /// </summary>
    /// <remarks>
    /// Часть формата сейва: имя типа, namespace, сборка и имена свойств пишутся в сейв — изменения только через
    /// <c>SaveReactor</c>. Вид метки — признаком, а не перечислением: перечисление сериализуется по имени, и неизвестное
    /// имя оборвало бы загрузку.
    /// </remarks>
    [POCO]
    public sealed class NaniSaveAnchor
    {
        /// <summary>
        /// Тело метки без разделителей: id без <c>|#</c> и <c>|</c> либо значение метки без <c>SAVE=</c>.
        /// Пусто — якоря нет.
        /// </summary>
        public string Key { get; internal set; } = string.Empty;

        /// <summary>
        /// Вид метки: <c>false</c> — стабильный id реплики <c>|#id|</c>, <c>true</c> — метка вёрстки <c>meta:SAVE</c>.
        /// При пустом <see cref="Key"/> значения не имеет.
        /// </summary>
        public bool IsSaveMeta { get; internal set; }
    }
}
