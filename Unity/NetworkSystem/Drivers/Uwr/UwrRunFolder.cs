using System;
using System.IO;
using System.Linq;

namespace Vortex.Unity.NetworkSystem.Drivers.Uwr
{
    /// <summary>
    /// Папка временных файлов одного запуска: путь <c>&lt;корень&gt;/&lt;идентификатор запуска&gt;</c> и операции над
    /// ним — выдать уникальный путь файла (создавая каталог, если его нет), удалить чужие подпапки корня
    /// старше заданного срока, удалить свою папку.
    /// </summary>
    /// <remarks>
    /// Каталог на диске появляется только с первым временным файлом: вне Play и до первого запроса диск
    /// не трогается. Возраст чужой подпапки — по самой поздней записи в ней; удаление идёт пофайлово, занятое
    /// пропускается. Удаление — «насколько удаётся»: ошибки ввода-вывода не выходят наружу. Срок хранения
    /// и момент удаления своей папки задаёт драйвер.
    /// </remarks>
    internal sealed class UwrRunFolder
    {
        private readonly string _root;
        private readonly string _path;

        /// <summary>Новая папка запуска внутри корня. На диске ничего не создаёт.</summary>
        internal UwrRunFolder(string root)
        {
            _root = root;
            _path = Path.Combine(root, Guid.NewGuid().ToString("N"));
        }

        /// <summary>Уникальный путь временного файла. Каталог создаётся, если его нет — в том числе заново.</summary>
        internal string NewFilePath()
        {
            Directory.CreateDirectory(_path);
            return Path.Combine(_path, Guid.NewGuid().ToString("N") + ".tmp");
        }

        /// <summary>Удалить чужие подпапки корня, в которые не писали дольше срока.</summary>
        internal void DeleteForeign(TimeSpan maxAge)
        {
            var threshold = DateTime.UtcNow - maxAge;
            string[] directories;
            try
            {
                if (!Directory.Exists(_root))
                    return;
                directories = Directory.GetDirectories(_root);
            }
            catch (Exception exception) when (IsFileSystemError(exception))
            {
                // Чистка — «насколько удаётся»: остаток подберёт следующий запуск
                return;
            }

            // Каждая папка — отдельно: недоступная папка не останавливает чистку остальных
            foreach (var directory in directories)
                Try(() =>
                {
                    if (!IsSame(directory, _path) && GetLatestWrite(directory) < threshold)
                        DeleteTree(directory);
                });
        }

        /// <summary>Удалить свою папку, насколько удаётся.</summary>
        internal void Delete() => DeleteTree(_path);

        private static DateTime GetLatestWrite(string directory)
        {
            var latest = Directory.GetLastWriteTimeUtc(directory);
            foreach (var file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
            {
                var written = File.GetLastWriteTimeUtc(file);
                if (written > latest)
                    latest = written;
            }

            return latest;
        }

        private static void DeleteTree(string directory)
        {
            try
            {
                if (!Directory.Exists(directory))
                    return;
                foreach (var file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
                    Try(() => File.Delete(file));
                foreach (var nested in Directory.GetDirectories(directory, "*", SearchOption.AllDirectories)
                             .OrderByDescending(path => path.Length))
                    Try(() => Directory.Delete(nested, false));
                Try(() => Directory.Delete(directory, false));
            }
            catch (Exception exception) when (IsFileSystemError(exception))
            {
                // Занятое остаётся: удаление — «насколько удаётся»
            }
        }

        private static void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception) when (IsFileSystemError(exception))
            {
                // Занятый файл или непустой каталог пропускается
            }
        }

        private static bool IsSame(string left, string right) =>
            string.Equals(Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);

        private static bool IsFileSystemError(Exception exception) =>
            exception is IOException || exception is UnauthorizedAccessException;
    }
}
