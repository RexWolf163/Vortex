using System;
using System.Globalization;
using Vortex.BattleSystem.BuffSystemV2.Model.Enums;

namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Значение метаданных, записанное логикой баффа: хранит то, что записано (целое, признак или строку), и читается в
    /// любом виде по правилам ТЗ. Производные виды вычисляются при записи, без выделения памяти (строка из числа
    /// строится только при чтении строкой). <c>default</c> — «не задано».
    /// </summary>
    /// <remarks>
    /// Правила чтения:
    /// <list type="bullet">
    /// <item>число — из целого как есть; из признака 1/0; из строки — разбором в инвариантной культуре, нечисловая строка — исключение;</item>
    /// <item>признак — из целого «не ноль»; из строки только "true" без учёта регистра (строка "1" — false);</item>
    /// <item>строка — из целого в инвариантной культуре; из признака "TRUE"/"FALSE".</item>
    /// </list>
    /// Чтение «не задано» — исключение: отсутствие значения обрабатывает держатель до чтения.
    /// Строка сохранения несёт вид префиксом до первого «:» (<c>i:150</c>, <c>b:1</c>, <c>s:текст</c>); «не задано» не сохраняется.
    /// Ключа, шкалы числа и хранилища здесь нет — их знают логика и держатель метаданных.
    /// </remarks>
    public readonly struct MetaValue : IEquatable<MetaValue>
    {
        /// <summary>Строка признака «да»</summary>
        public const string TrueText = "TRUE";

        /// <summary>Строка признака «нет»</summary>
        public const string FalseText = "FALSE";

        private const string TrueWord = "true";
        private const char IntPrefix = 'i';
        private const char BoolPrefix = 'b';
        private const char StringPrefix = 's';
        private const char Separator = ':';

        private readonly int _number;
        private readonly bool _hasNumber;
        private readonly bool _flag;
        private readonly string _text;

        private MetaValue(MetaValueKind kind, int number, bool hasNumber, bool flag, string text)
        {
            Kind = kind;
            _number = number;
            _hasNumber = hasNumber;
            _flag = flag;
            _text = text;
        }

        /// <summary>Вид записанного значения</summary>
        public MetaValueKind Kind { get; }

        /// <summary>Значение задано</summary>
        public bool IsSet => Kind != MetaValueKind.None;

        /// <summary>Значение читается числом без исключения</summary>
        public bool HasNumber => _hasNumber;

        /// <summary>Запись целого</summary>
        public static MetaValue OfInt(int value) => new(MetaValueKind.Int, value, true, value != 0, null);

        /// <summary>Запись признака</summary>
        public static MetaValue OfBool(bool value) =>
            new(MetaValueKind.Bool, value ? 1 : 0, true, value, value ? TrueText : FalseText);

        /// <summary>
        /// Запись строки; разбор числа — один раз, в инвариантной культуре
        /// </summary>
        /// <exception cref="ArgumentNullException">Строка null</exception>
        public static MetaValue OfString(string value)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));
            var hasNumber = int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                out var number);
            var flag = string.Equals(value, TrueWord, StringComparison.OrdinalIgnoreCase);
            return new MetaValue(MetaValueKind.String, number, hasNumber, flag, value);
        }

        /// <summary>
        /// Чтение числом
        /// </summary>
        /// <exception cref="InvalidOperationException">Значение не задано</exception>
        /// <exception cref="FormatException">Строка не является числом</exception>
        public int AsInt()
        {
            RequireSet();
            if (!_hasNumber)
                throw new FormatException($"Значение метаданных «{_text}» не является числом.");
            return _number;
        }

        /// <summary>
        /// Чтение признаком
        /// </summary>
        /// <exception cref="InvalidOperationException">Значение не задано</exception>
        public bool AsBool()
        {
            RequireSet();
            return _flag;
        }

        /// <summary>
        /// Чтение строкой; из целого — строится при чтении (выделение памяти)
        /// </summary>
        /// <exception cref="InvalidOperationException">Значение не задано</exception>
        public string AsString()
        {
            RequireSet();
            return Kind == MetaValueKind.Int ? _number.ToString(CultureInfo.InvariantCulture) : _text;
        }

        /// <summary>
        /// Строка сохранения с префиксом вида
        /// </summary>
        /// <exception cref="InvalidOperationException">Значение не задано</exception>
        public string ToSaveString() => Kind switch
        {
            MetaValueKind.Int => IntPrefix + ":" + _number.ToString(CultureInfo.InvariantCulture),
            MetaValueKind.Bool => _flag ? "b:1" : "b:0",
            MetaValueKind.String => StringPrefix + ":" + _text,
            _ => throw new InvalidOperationException("Значение метаданных не задано — сохранять нечего.")
        };

        /// <summary>
        /// Значение из строки сохранения
        /// </summary>
        /// <exception cref="ArgumentNullException">Строка null</exception>
        /// <exception cref="FormatException">Нет префикса вида, неизвестный вид или неверное тело</exception>
        public static MetaValue FromSaveString(string saved)
        {
            if (saved == null)
                throw new ArgumentNullException(nameof(saved));
            if (saved.Length < 2 || saved[1] != Separator)
                throw new FormatException($"Строка метаданных «{saved}» без префикса вида.");
            var body = saved.Substring(2);
            return saved[0] switch
            {
                IntPrefix => OfInt(ParseSavedInt(body)),
                BoolPrefix => OfBool(ParseSavedBool(body)),
                StringPrefix => OfString(body),
                _ => throw new FormatException($"Строка метаданных «{saved}»: неизвестный вид «{saved[0]}».")
            };
        }

        /// <inheritdoc />
        public bool Equals(MetaValue other) => Kind == other.Kind && Kind switch
        {
            MetaValueKind.Int => _number == other._number,
            MetaValueKind.Bool => _flag == other._flag,
            MetaValueKind.String => string.Equals(_text, other._text, StringComparison.Ordinal),
            _ => true
        };

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is MetaValue other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => Kind switch
        {
            MetaValueKind.Int => HashCode.Combine(Kind, _number),
            MetaValueKind.Bool => HashCode.Combine(Kind, _flag),
            MetaValueKind.String => HashCode.Combine(Kind, StringComparer.Ordinal.GetHashCode(_text)),
            _ => 0
        };

        /// <summary>Равенство по виду и значению</summary>
        public static bool operator ==(MetaValue left, MetaValue right) => left.Equals(right);

        /// <summary>Неравенство по виду и значению</summary>
        public static bool operator !=(MetaValue left, MetaValue right) => !left.Equals(right);

        private void RequireSet()
        {
            if (Kind == MetaValueKind.None)
                throw new InvalidOperationException("Значение метаданных не задано.");
        }

        private static int ParseSavedInt(string body) =>
            int.TryParse(body, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
                ? number
                : throw new FormatException($"Тело «{body}» сохранённого числа метаданных не является числом.");

        private static bool ParseSavedBool(string body) => body switch
        {
            "1" => true,
            "0" => false,
            _ => throw new FormatException($"Тело «{body}» сохранённого признака метаданных не 1 и не 0.")
        };
    }
}
