using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Переменная Naninovel в форме для переноса через сейв: имя и значение с видом. Без реактивности — это пассивные
    /// данные: их пишут при запросе сохранения и читают при загрузке. Область видимости не хранится — Naninovel
    /// выводит её из имени (префикс глобальной переменной).
    /// </summary>
    /// <remarks>
    /// Вид значения — строкой со своими константами, а не перечислением: перечисление сериализуется по имени, и
    /// неизвестное имя оборвало бы загрузку. Пустое <see cref="Name"/> или неизвестный <see cref="ValueKind"/> —
    /// элемент недействителен.
    /// Часть формата сейва: имя типа, namespace, сборка, имена свойств и значения констант вида пишутся в сейв —
    /// изменения только через <c>SaveReactor</c>.
    /// </remarks>
    [POCO]
    public sealed class NaniSaveVariable
    {
        /// <summary>Вид значения: строка</summary>
        public const string KindString = "String";

        /// <summary>Вид значения: число</summary>
        public const string KindNumber = "Number";

        /// <summary>Вид значения: логическое</summary>
        public const string KindBoolean = "Boolean";

        /// <summary>Имя переменной, как его отдал Naninovel. Пусто — элемент недействителен</summary>
        public string Name { get; internal set; } = string.Empty;

        /// <summary>
        /// Вид значения: <see cref="KindString"/>, <see cref="KindNumber"/> или <see cref="KindBoolean"/>.
        /// Пусто или иное — элемент недействителен
        /// </summary>
        public string ValueKind { get; internal set; } = string.Empty;

        /// <summary>Значение при виде <see cref="KindString"/>; при прочих видах не значимо</summary>
        public string StringValue { get; internal set; } = string.Empty;

        /// <summary>
        /// Значение при виде <see cref="KindNumber"/>; при прочих видах не значимо. <c>double</c>, хотя Naninovel хранит
        /// <c>float</c>: сериализатор пишет <c>float</c> семью значащими цифрами и теряет точность (<c>1/3f</c>,
        /// <c>16777216</c> → <c>16777220</c>), <c>double</c> возвращает исходный <c>float</c> без потерь
        /// </summary>
        public double NumberValue { get; internal set; }

        /// <summary>Значение при виде <see cref="KindBoolean"/>; при прочих видах не значимо</summary>
        public bool BooleanValue { get; internal set; }
    }
}
