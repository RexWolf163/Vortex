using System;
using System.Globalization;
using UnityEngine;

namespace Vortex.Sdk.BannersSystem.Model
{
    /// <summary>
    /// Ключ файла баннера: однозначная строка <c>&lt;длина версии&gt;:&lt;версия&gt;&lt;адрес&gt;</c> из пары
    /// (версия баннера, адрес картинки) и обратный разбор. Эта же строка — ключ словарей файлов в хранилище пакета
    /// и аргумент запроса провайдера файлов.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Формат — по типу netstring: длина версии — десятичное число из ASCII-цифр без ведущих нулей, в единицах
    /// UTF-16 (<c>string.Length</c>). Однозначен при любых символах версии и адреса: пара ↔ строка взаимно
    /// однозначны (разбор сверяется обратной сборкой).</item>
    /// <item>Годность адреса кодек не проверяет: адрес приходит проверенным разбором записи
    /// (<see cref="BannerEntryFormat.IsValidLink"/>) — в том числе без пробелов по краям. Это условие сохранности ключа:
    /// сериализатор глобального сохранения обрезает пробелы по краям ключей словаря, а ключ кончается адресом.</item>
    /// </list>
    /// </remarks>
    internal static class BannerFileKey
    {
        private const string LogTag = "[BannerFileKey]";
        private const char LengthSeparator = ':';

        /// <summary>Собрать ключ файла.</summary>
        /// <param name="version">Версия баннера: непрозрачная строка, может быть пустой.</param>
        /// <param name="address">Полный адрес картинки: непустой.</param>
        /// <exception cref="ArgumentNullException">Версия или адрес — <c>null</c>.</exception>
        /// <exception cref="ArgumentException">Адрес пуст.</exception>
        internal static string Format(string version, string address)
        {
            if (version == null)
                throw Fail(new ArgumentNullException(nameof(version), $"{LogTag} версия — null."));
            if (string.IsNullOrEmpty(address))
                throw Fail(address == null
                    ? new ArgumentNullException(nameof(address), $"{LogTag} адрес — null.")
                    : new ArgumentException($"{LogTag} адрес пуст.", nameof(address)));

            return version.Length.ToString(CultureInfo.InvariantCulture) + LengthSeparator + version + address;
        }

        /// <summary>Разобрать ключ файла в пару.</summary>
        /// <param name="key">Ключ файла; <c>null</c> — отказ.</param>
        /// <param name="version">При успехе — версия; при отказе — <c>null</c>.</param>
        /// <param name="address">При успехе — адрес (непустой, годность не проверяется); при отказе — <c>null</c>.</param>
        /// <param name="error">При отказе — причина; при успехе — <c>null</c>.</param>
        /// <returns><c>false</c> — строка не ключ файла. Не бросает и не логирует.</returns>
        internal static bool TryParse(string key, out string version, out string address, out string error)
        {
            version = null;
            address = null;
            if (key == null)
            {
                error = "ключ файла — null";
                return false;
            }

            var separator = key.IndexOf(LengthSeparator);
            if (separator <= 0)
            {
                error = $"в ключе файла «{key}» нет длины версии перед «{LengthSeparator}»";
                return false;
            }

            if (!int.TryParse(key.Substring(0, separator), NumberStyles.None, CultureInfo.InvariantCulture,
                    out var length))
            {
                error = $"длина версии в ключе файла «{key}» — не десятичное число";
                return false;
            }

            var rest = key.Length - separator - 1;
            if (length >= rest)
            {
                error = $"в ключе файла «{key}» длина версии {length} не оставляет места для адреса";
                return false;
            }

            var parsedVersion = key.Substring(separator + 1, length);
            var parsedAddress = key.Substring(separator + 1 + length);
            if (!string.Equals(Format(parsedVersion, parsedAddress), key, StringComparison.Ordinal))
            {
                error = $"ключ файла «{key}» не каноничен";
                return false;
            }

            version = parsedVersion;
            address = parsedAddress;
            error = null;
            return true;
        }

        private static Exception Fail(Exception exception)
        {
            Debug.LogError(exception.Message);
            return exception;
        }
    }
}
