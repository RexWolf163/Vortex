using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Vortex.Core.Extensions.LogicExtensions
{
    /// <summary>
    /// Выдача данных по строковому значению: строка → байты файла; хранилище файлов по ссылке
    /// <c>rsfile:&lt;sha256&gt;</c>. Единая точка для потребителей, хранящих файлы строкой (кэш ResourceSync, записи
    /// баннеров, превью сохранений). Текстуры и спрайты из этих байтов — пакет TextureProcessingSystem.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Формы значения: base64 байтов или ссылка на файл <c>rsfile:&lt;sha256&gt;</c> (64 строчные шестнадцатеричные
    /// цифры). Ссылка не совпадает с base64: в алфавите base64 нет «:».</item>
    /// <item>Файлы лежат в <c>persistentDataPath/ResourceFiles/</c>, имя — SHA-256 содержимого: одинаковые байты —
    /// один файл, файл с данным именем не перезаписывается другим содержимым. Чистка — <see cref="CleanFiles()"/>:
    /// файл живёт, пока на него ссылается хотя бы один зарегистрированный источник ссылок.</item>
    /// <item>Состояние класса — реестр источников ссылок (<see cref="RegisterLinkSource"/>), сбрасывается при каждом
    /// входе в игру. Кто кладёт файлы через <see cref="PutFile"/> и хранит ссылки на них, обязан зарегистрировать
    /// источник ссылок — иначе его файлы удалит чистка.</item>
    /// <item>WebGL: после записи и удаления хранилище синхронизируется с IndexedDB (<c>FS.syncfs</c>); чтение —
    /// синхронно из смонтированной папки.</item>
    /// <item>Ожидаемый отказ (пусто, не base64, нет файла) — <c>false</c> с причиной для лога. Методы
    /// выдачи и записи не логируют; в лог пишут только <see cref="RegisterLinkSource"/> (повтор владельца) и
    /// <see cref="CleanFiles()"/> (сбой источника).</item>
    /// <item>Синхронно, главный поток.</item>
    /// </list>
    /// </remarks>
    public static partial class StringExtFile
    {
        /// <summary>Схема ссылки на файл хранилища.</summary>
        public const string FileLinkScheme = "rsfile:";

        private const string FilesFolderName = "ResourceFiles";
        private static readonly Regex LinkPattern = new("rsfile:([0-9a-f]{64})", RegexOptions.CultureInvariant);

        private static string FilesFolder => Path.Combine(Application.persistentDataPath, FilesFolderName);

        /// <summary>Значение — ссылка на файл хранилища (по схеме; годность имени проверяет чтение).</summary>
        public static bool IsFileLink(this string value) =>
            value != null && value.StartsWith(FileLinkScheme, StringComparison.Ordinal);

        /// <summary>Получить байты файла из строкового значения.</summary>
        /// <param name="value">Значение: base64 байтов (пробелы и переводы строк внутри допускаются) или ссылка
        /// <c>rsfile:&lt;sha256&gt;</c>.</param>
        /// <param name="bytes">При успехе — непустые байты; при отказе — <c>null</c>.</param>
        /// <param name="error">При отказе — причина для лога; при успехе — <c>null</c>.</param>
        public static bool TryGetFile(this string value, out byte[] bytes, out string error)
        {
            bytes = null;
            if (string.IsNullOrEmpty(value))
            {
                error = "значение пусто";
                return false;
            }

            return value.IsFileLink() ? TryReadFile(value, out bytes, out error) : TryDecodeBase64(value, out bytes, out error);
        }

        /// <summary>
        /// Положить байты в хранилище и получить ссылку. Файл с тем же содержимым уже есть — не пишется повторно.
        /// </summary>
        /// <param name="bytes">Непустые байты файла.</param>
        /// <returns>Ссылка <c>rsfile:&lt;sha256&gt;</c>.</returns>
        /// <exception cref="IOException">Сбой записи — пробрасывается вызывающему.</exception>
        public static string PutFile(this byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
                throw new ArgumentException("Пустые байты не кладутся в хранилище.", nameof(bytes));

            var hash = Hash(bytes);
            var path = Path.Combine(FilesFolder, hash);
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(FilesFolder);
                // Запись через временный файл: оборванная запись не оставит битый файл под именем содержимого
                var temp = path + ".tmp";
                File.WriteAllBytes(temp, bytes);
                File.Move(temp, path);
                SyncStorage();
            }

            return FileLinkScheme + hash;
        }

        /// <summary>
        /// Удалить из хранилища файлы, на которые не ссылается ни одно из значений (ссылки ищутся внутри строк,
        /// в том числе внутри сериализованных словарей).
        /// </summary>
        /// <param name="values">Все действующие значения; <c>null</c> среди них пропускается.</param>
        /// <returns>Сколько файлов удалено.</returns>
        /// <remarks>
        /// Реестр источников ссылок не учитывается: удаляется всё, на что не ссылаются переданные значения, — в том
        /// числе файлы других владельцев. Чистка по всем зарегистрированным источникам — <see cref="CleanFiles()"/>.
        /// </remarks>
        /// <exception cref="IOException">Сбой удаления — пробрасывается вызывающему.</exception>
        public static int CleanFiles(IEnumerable<string> values)
        {
            if (!Directory.Exists(FilesFolder))
                return 0;

            var keep = new HashSet<string>(StringComparer.Ordinal);
            foreach (var value in values)
                if (value != null)
                    foreach (Match match in LinkPattern.Matches(value))
                        keep.Add(match.Groups[1].Value);

            var removed = 0;
            foreach (var path in Directory.GetFiles(FilesFolder))
            {
                if (keep.Contains(Path.GetFileName(path)))
                    continue;
                File.Delete(path);
                removed++;
            }

            if (removed > 0)
                SyncStorage();
            return removed;
        }

        private static bool TryDecodeBase64(string value, out byte[] bytes, out string error)
        {
            bytes = null;
            byte[] decoded;
            try
            {
                decoded = Convert.FromBase64String(value);
            }
            catch (FormatException)
            {
                error = "значение не base64 (префикс «data:» не поддерживается)";
                return false;
            }

            if (decoded.Length == 0)
            {
                error = "значение не содержит байтов";
                return false;
            }

            bytes = decoded;
            error = null;
            return true;
        }

        private static bool TryReadFile(string link, out byte[] bytes, out string error)
        {
            bytes = null;
            var hash = link.Substring(FileLinkScheme.Length);
            if (!IsHash(hash))
            {
                error = $"ссылка «{link}» не по формату {FileLinkScheme}<sha256>";
                return false;
            }

            var path = Path.Combine(FilesFolder, hash);
            if (!File.Exists(path))
            {
                error = $"файл ссылки «{link}» не найден";
                return false;
            }

            try
            {
                bytes = File.ReadAllBytes(path);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                error = $"файл ссылки «{link}» не прочитан: {exception.Message}";
                return false;
            }

            if (bytes.Length == 0)
            {
                bytes = null;
                error = $"файл ссылки «{link}» пуст";
                return false;
            }

            error = null;
            return true;
        }

        private static string Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            var digest = sha.ComputeHash(bytes);
            var builder = new StringBuilder(digest.Length * 2);
            foreach (var b in digest)
                builder.Append(b.ToString("x2"));
            return builder.ToString();
        }

        // Только имя из 64 строчных шестнадцатеричных цифр: ссылка из кэша не уводит путь за папку хранилища
        private static bool IsHash(string value)
        {
            if (value.Length != 64)
                return false;
            foreach (var c in value)
                if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'f'))
                    return false;
            return true;
        }

        private static void SyncStorage()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            VortexFilesSync();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void VortexFilesSync();
#endif
    }
}
