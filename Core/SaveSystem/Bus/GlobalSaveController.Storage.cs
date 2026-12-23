using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.SaveSystem.Model;
using Vortex.Core.SettingsSystem.Bus;

namespace Vortex.Core.SaveSystem.Bus
{
    /// <summary>
    /// Кодек контейнера и работа с драйвером: чтение с восстановлением из копии, запись, резервные копии.
    /// Контейнер — <see cref="GlobalContainer"/> в XML, сжатый <c>Compress</c>, как тело слота. Шифрования нет:
    /// защита данных от правки — забота модуля.
    /// </summary>
    public partial class GlobalSaveController
    {
        private const string PackKey = "global";

        private static readonly XmlSerializer ContainerSerializer = new(typeof(GlobalContainer));

        /// <summary>Резервная копия этого запуска уже сделана.</summary>
        private static bool _copyDone;

        /// <summary>
        /// Последняя сборка контейнера нашла модуль, не ложащийся в контейнер: следующая идёт сразу поблочно —
        /// до первого чистого цикла.
        /// </summary>
        private static bool _lastWriteFailed;

        /// <summary>Идёт сборка контейнера: запись из сеттеров модуля при откате не запускается.</summary>
        private static bool _isEncoding;

        /// <summary>Последние пригодные данные модулей по ключу — источник отката «память».</summary>
        private static readonly Dictionary<string, string> LastValid = new();

        /// <summary>
        /// Резерв отката «файл»: прежние данные сбойных модулей из файла, пока поднят флаг ошибки; <c>null</c> —
        /// в файле модуля нет. Снятие флага очищает резерв (<see cref="GetPrevious"/>).
        /// </summary>
        private static readonly Dictionary<string, string> Reserve = new();

        /// <summary>Модули, откатанные при сборке контейнера и ещё не попавшие в уведомление.</summary>
        private static readonly HashSet<Type> RolledBack = new();

        /// <summary>Сколько резервных копий держать (<c>SaveSettings</c>). 0 — копий нет.</summary>
        private static int Backups => Math.Max(0, Settings.Data()?.GlobalSaveBackups ?? 0);

        /// <summary>Источник отката (<c>SaveSettings</c>): <c>false</c> — файл хранилища, <c>true</c> — память.</summary>
        private static bool RollbackFromMemory => Settings.Data()?.GlobalSaveRollbackFromMemory ?? false;

        /// <summary>
        /// Прочитать контейнер. Нет контейнера — пустой набор папок (первый запуск). Нечитаемый — самая свежая
        /// целая копия, если копии включены. <c>false</c> — прочитать нечего.
        /// </summary>
        private static bool TryReadStorage(out Dictionary<string, string> folders, out bool restored)
        {
            restored = false;
            folders = null;
            if (!HasDriver())
            {
                Log.Print(LogLevel.Error, "Драйвер глобального хранилища не подключён", LogTag);
                return false;
            }

            var status = Driver.Read(out var raw);
            if (status == GlobalReadStatus.NoData)
            {
                folders = new Dictionary<string, string>();
                return true;
            }

            if (status == GlobalReadStatus.Ok && TryDecode(raw, out folders))
                return true;

            Log.Print(LogLevel.Warning, "Основной контейнер глобального хранилища нечитаем", LogTag);
            restored = TryRestore(out folders);
            return restored;
        }

        private static bool TryRestore(out Dictionary<string, string> folders)
        {
            folders = null;
            if (Backups <= 0)
                return false;

            // Идентификаторы — UTC-тики фиксированной длины: порядок строк совпадает с порядком времени
            var copies = Driver.GetCopies() ?? Array.Empty<string>();
            Array.Sort(copies, StringComparer.Ordinal);
            for (var i = copies.Length - 1; i >= 0; i--)
            {
                if (!Driver.ReadCopy(copies[i], out var raw) || !TryDecode(raw, out folders))
                    continue;

                Log.Print(LogLevel.Warning, $"Глобальное хранилище восстановлено из резервной копии {copies[i]}", LogTag);
                return true;
            }

            return false;
        }

        private static bool TryDecode(string raw, out Dictionary<string, string> folders)
        {
            folders = null;
            try
            {
                var xml = raw.Decompress(PackKey);
                if (string.IsNullOrEmpty(xml))
                    return false;

                using var reader = new StringReader(xml);
                if (ContainerSerializer.Deserialize(reader) is not GlobalContainer container)
                    return false;

                folders = new Dictionary<string, string>();
                if (container.Modules == null)
                    return true;

                foreach (var module in container.Modules)
                    if (!string.IsNullOrEmpty(module.Id))
                        folders[module.Id] = module.Data;
                return true;
            }
            catch (Exception e)
            {
                Log.Print(LogLevel.Warning, $"Контейнер глобального хранилища не разобран: {e.Message}", LogTag);
                return false;
            }
        }

        /// <summary>
        /// Контейнер из текущих модулей. Пишутся только модули индекса. Сначала — полная сериализация; её ошибка
        /// (или ошибка прошлой записи) — поблочная: модуль, данные которого не ложатся в контейнер, откатывается
        /// к прежнему варианту (<see cref="Rollback"/>), остальные пишутся. Поблочно — до первого чистого цикла.
        /// </summary>
        private static string Encode()
        {
            _isEncoding = true;
            try
            {
                if (!_lastWriteFailed)
                {
                    try
                    {
                        return EncodeWhole();
                    }
                    catch (Exception e)
                    {
                        Log.Print(LogLevel.Warning,
                            $"Полная сериализация глобального хранилища не удалась ({e.GetBaseException().Message}) — " +
                            "поблочная проверка",
                            LogTag);
                    }
                }

                return EncodeByModule();
            }
            finally
            {
                _isEncoding = false;
            }
        }

        private static string EncodeWhole()
        {
            var container = new GlobalContainer();
            foreach (var pair in ByKey)
                container.Modules.Add(new SaveData { Id = pair.Key, Data = SerializeModule(pair.Value) });

            var packed = Pack(container);
            RememberValid(container);
            return packed;
        }

        /// <summary>Поблочная сборка: проверка каждого модуля, откат виновных, сборка из годных данных.</summary>
        private static string EncodeByModule()
        {
            var container = new GlobalContainer();
            var file = new FileSource();
            var hasFailed = false;

            foreach (var pair in ByKey)
            {
                var key = pair.Key;
                var module = pair.Value;
                if (TryEncodeModule(key, module, out var data, out var reason))
                {
                    container.Modules.Add(new SaveData { Id = key, Data = data });
                    // Модуль снова годен: его данные уйдут в файл, резерв устарел («блуждающий сбой» затёр бы их)
                    Reserve.Remove(key);
                    continue;
                }

                hasFailed = true;
                Log.Print(LogLevel.Error,
                    $"Модуль «{key}» ({module.GetType().Name}) не ложится в контейнер глобального хранилища: {reason}. " +
                    "Данные модуля откатываются к прежнему варианту.", LogTag);

                var previous = GetPrevious(key, ref file);
                if (Rollback(key, module, previous, out data))
                    container.Modules.Add(new SaveData { Id = key, Data = data });
            }

            _lastWriteFailed = hasFailed;
            if (!hasFailed)
                Reserve.Clear();

            var packed = Pack(container);
            RememberValid(container);
            return packed;
        }

        /// <summary>
        /// Данные модуля, пригодные для XML 1.0. Недопустимый символ — исключение: сериализатор контейнера пишет
        /// управляющие символы без ошибки, но прочитать такой контейнер уже нельзя — терялись бы данные всех модулей.
        /// </summary>
        private static string SerializeModule(IGlobalData module)
        {
            var data = module.SerializeProperties();
            if (data != null)
                XmlConvert.VerifyXmlChars(data);
            return data;
        }

        /// <summary>
        /// Данные модуля и проверка тем же сериализатором контейнера (контейнер из одного модуля): ловит ровно то,
        /// что сорвало бы полную запись.
        /// </summary>
        private static bool TryEncodeModule(string key, IGlobalData module, out string data, out string reason)
        {
            try
            {
                data = SerializeModule(module);
                var probe = new GlobalContainer();
                probe.Modules.Add(new SaveData { Id = key, Data = data });
                using var writer = new StringWriter();
                ContainerSerializer.Serialize(writer, probe);
                reason = null;
                return true;
            }
            catch (Exception e)
            {
                // Сериализатор контейнера оборачивает причину («ошибка генерации документа») — нужна исходная
                data = null;
                reason = e.GetBaseException().Message.TrimEnd('.');
                return false;
            }
        }

        /// <summary>Файл хранилища, прочитанный не больше одного раза за сборку контейнера.</summary>
        private struct FileSource
        {
            public bool IsRead;
            public Dictionary<string, string> Folders;   // null — файл не прочитан (ошибка чтения)
        }

        /// <summary>
        /// Прежние данные модуля — источник отката (<c>SaveSettings</c>). <c>null</c> — прежнего варианта нет
        /// (значения по умолчанию).
        /// <para>Память — последние пригодные данные модуля.</para>
        /// <para>
        /// Файл — резерв, пока поднят флаг ошибки: первый сбой модуля читает файл и кладёт данные модуля в резерв
        /// (в файле модуля нет — отметка <c>null</c>); повторный сбой берёт их из резерва. Резерв совпадает
        /// с файлом: откат сразу пишется, годный модуль из резерва удаляется. Ошибка чтения файла в резерв
        /// не кладётся — временный сбой диска не закрепляет значения по умолчанию.
        /// </para>
        /// </summary>
        private static string GetPrevious(string key, ref FileSource file)
        {
            if (RollbackFromMemory)
                return LastValid.TryGetValue(key, out var valid) ? valid : null;

            if (Reserve.TryGetValue(key, out var reserved))
                return reserved;

            if (!file.IsRead)
            {
                file.IsRead = true;
                file.Folders = ReadFileFolders();
            }

            if (file.Folders == null)
                return null;

            var previous = file.Folders.TryGetValue(key, out var stored) ? stored : null;
            Reserve[key] = previous;
            return previous;
        }

        /// <summary>Данные модулей из файла хранилища. Файла нет — пусто. <c>null</c> — файл не прочитан.</summary>
        private static Dictionary<string, string> ReadFileFolders()
        {
            var status = Driver.Read(out var raw);
            if (status == GlobalReadStatus.NoData)
                return new Dictionary<string, string>();
            if (status == GlobalReadStatus.Ok && TryDecode(raw, out var folders))
                return folders;

            Log.Print(LogLevel.Error,
                "Файл глобального хранилища для отката не прочитан — модули откатываются к значениям по умолчанию",
                LogTag);
            return null;
        }

        /// <summary>
        /// Откат модуля в том же экземпляре: значения по умолчанию, затем заливка прежних данных (как при
        /// загрузке). <paramref name="data"/> — прежние данные для контейнера; нет их — данные по умолчанию.
        /// <c>false</c> — модуль не ложится в контейнер и после отката: не пишется.
        /// </summary>
        private static bool Rollback(string key, IGlobalData module, string previous, out string data)
        {
            var type = module.GetType();
            RolledBack.Add(type);
            ResetInPlace(module);

            data = previous;
            if (data != null)
            {
                if (TryUpload(module, data))
                    return true;
                Log.Print(LogLevel.Error,
                    $"Прежние данные модуля «{key}» ({type.Name}) нечитаемы — значения по умолчанию", LogTag);
                // Пишутся значения по умолчанию: резерв держит то же, что файл
                if (Reserve.ContainsKey(key))
                    Reserve[key] = null;
            }

            if (TryEncodeModule(key, module, out data, out var reason))
                return true;

            Log.Print(LogLevel.Error,
                $"Модуль «{key}» ({type.Name}) не ложится в контейнер и со значениями по умолчанию: {reason}. " +
                "Модуль не записан.", LogTag);
            return false;
        }

        private static string Pack(GlobalContainer container)
        {
            using var writer = new StringWriter();
            ContainerSerializer.Serialize(writer, container);
            return writer.ToString().Compress(PackKey);
        }

        /// <summary>Источник отката «память»: данные модулей собранного контейнера — последние пригодные.</summary>
        private static void RememberValid(GlobalContainer container)
        {
            if (!RollbackFromMemory)
                return;
            foreach (var module in container.Modules)
                LastValid[module.Id] = module.Data;
        }

        /// <summary>Типы модулей, откатанных при последних сборках контейнера; забирает уведомление записи.</summary>
        private static List<Type> TakeRolledBack()
        {
            var list = new List<Type>(RolledBack);
            RolledBack.Clear();
            return list;
        }

        /// <summary>
        /// Записать основной контейнер. Ошибка — лог и <c>false</c>; данные остаются в памяти, следующая запись повторит.
        /// </summary>
        private static bool WriteMain()
        {
            if (!HasDriver())
            {
                Log.Print(LogLevel.Error, "Драйвер глобального хранилища не подключён — запись невозможна", LogTag);
                return false;
            }

            try
            {
                if (Driver.Write(Encode()))
                    return true;

                Log.Print(LogLevel.Error,
                    "Запись глобального хранилища не удалась — данные в памяти, следующая фиксация повторит запись",
                    LogTag);
            }
            catch (Exception e)
            {
                Log.Print(LogLevel.Error, $"Запись глобального хранилища: {e.Message}", LogTag);
            }

            return false;
        }

        /// <summary>Одна резервная копия за запуск; при переполнении удаляются самые старые.</summary>
        private static void MakeCopy()
        {
            var limit = Backups;
            if (_copyDone || limit <= 0 || !IsInit || !HasDriver())
                return;
            _copyDone = true;

            try
            {
                var id = DateTime.UtcNow.Ticks.ToString("D19", CultureInfo.InvariantCulture);
                if (Driver.WriteCopy(id, Encode()))
                {
                    var copies = Driver.GetCopies() ?? Array.Empty<string>();
                    Array.Sort(copies, StringComparer.Ordinal);
                    for (var i = 0; i < copies.Length - limit; i++)
                        Driver.DeleteCopy(copies[i]);
                }
                else
                    Log.Print(LogLevel.Error, "Резервная копия глобального хранилища не записана", LogTag);
            }
            catch (Exception e)
            {
                Log.Print(LogLevel.Error, $"Резервная копия глобального хранилища: {e.Message}", LogTag);
            }

            // Модули, откатанные при сборке копии (испортились без фиксации): своего уведомления у копии нет
            var rolledBack = TakeRolledBack();
            if (rolledBack.Count > 0)
                OnChanged?.Invoke(rolledBack);
        }
    }
}
