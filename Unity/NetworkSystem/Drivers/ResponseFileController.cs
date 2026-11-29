using System;
using System.IO;

namespace Vortex.Unity.NetworkSystem.Drivers
{
    /// <summary>
    /// Перенос тела ответа на путь приёмника так, чтобы сбой не испортил файл потребителя: тело пишется
    /// в промежуточный файл рядом с приёмником, затем этот файл заменяет приёмник.
    /// </summary>
    /// <remarks>
    /// Промежуточный и резервный файлы лежат в каталоге приёмника под уникальными узнаваемыми именами, поэтому
    /// замена идёт в пределах одного тома, даже если временный файл попытки лежит на другом. Прежний приёмник
    /// на время замены сохраняется резервной копией: сбой замены возвращает его на место. Каталог приёмника
    /// не создаётся: его отсутствие — сбой. Сбой файловой операции — <c>false</c> и сообщение. Сохранять ли
    /// файл, решает ядро; временные файлы попытки удаляет сама попытка. Общий для драйвера UnityWebRequest
    /// и мока: оба сохраняют ответ одним порядком.
    /// </remarks>
    public static class ResponseFileController
    {
        private const string NamePrefix = ".vortex-network-";
        private const string StagingSuffix = ".partial";
        private const string BackupSuffix = ".backup";

        /// <summary>Сохранить тело из временного файла попытки. Файла нет — сбой: тело потеряно.</summary>
        /// <param name="sourcePath">Временный файл с телом ответа.</param>
        /// <param name="targetPath">Путь приёмника.</param>
        /// <param name="error">Сообщение о сбое. <c>null</c>, если файл сохранён.</param>
        /// <returns><c>true</c> — файл лежит по пути приёмника.</returns>
        public static bool SaveFromFile(string sourcePath, string targetPath, out string error)
        {
            if (!File.Exists(sourcePath))
            {
                error = "Временный файл ответа не найден — файл приёмника не изменён.";
                return false;
            }

            return Save(targetPath, staging => File.Copy(sourcePath, staging), out error);
        }

        /// <summary>Сохранить тело из памяти. <c>null</c> — пустое тело: по пути приёмника пустой файл.</summary>
        /// <param name="bytes">Тело ответа или <c>null</c>.</param>
        /// <param name="targetPath">Путь приёмника.</param>
        /// <param name="error">Сообщение о сбое. <c>null</c>, если файл сохранён.</param>
        /// <returns><c>true</c> — файл лежит по пути приёмника.</returns>
        public static bool SaveFromBytes(byte[] bytes, string targetPath, out string error) =>
            Save(targetPath, staging => File.WriteAllBytes(staging, bytes ?? Array.Empty<byte>()), out error);

        private static bool Save(string targetPath, Action<string> writeStaging, out string error)
        {
            string staging = null;
            string backup = null;
            var hadTarget = false;
            try
            {
                var directory = Path.GetDirectoryName(Path.GetFullPath(targetPath));
                staging = Path.Combine(directory, NewName(StagingSuffix));
                writeStaging(staging);
                if (File.Exists(targetPath))
                {
                    hadTarget = true;
                    backup = Path.Combine(directory, NewName(BackupSuffix));
                    File.Replace(staging, targetPath, backup);
                    TryDelete(backup);
                }
                else
                {
                    File.Move(staging, targetPath);
                }

                error = null;
                return true;
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                error = Recover(targetPath, staging, backup, hadTarget, exception.Message);
                return false;
            }
        }

        // Прежний приёмник пропал, а резервная копия есть — вернуть её. Вернуть не удалось — не удалять ничего:
        // данные потребителя лежат в промежуточном и резервном файлах, их имена — в сообщении
        private static string Recover(string targetPath, string staging, string backup, bool hadTarget, string reason)
        {
            var message = $"Не удалось сохранить файл ответа: {reason}";
            if (hadTarget && !File.Exists(targetPath) && backup != null && File.Exists(backup))
            {
                try
                {
                    File.Move(backup, targetPath);
                }
                catch (Exception exception) when (IsFileError(exception))
                {
                    return $"{message} Прежний файл приёмника остался под именем «{Path.GetFileName(backup)}», " +
                           $"полученный — «{Path.GetFileName(staging)}».";
                }
            }

            if (staging != null)
                TryDelete(staging);
            return message;
        }

        private static string NewName(string suffix) => NamePrefix + Guid.NewGuid().ToString("N") + suffix;

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // Файл остаётся: имя узнаваемо, приёмник не тронут
            }
        }

        private static bool IsFileError(Exception exception) =>
            exception is IOException || exception is UnauthorizedAccessException || exception is NotSupportedException;
    }
}
