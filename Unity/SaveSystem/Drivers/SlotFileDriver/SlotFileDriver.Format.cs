using System;
using System.IO;
using System.Text;
using System.Xml.Serialization;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Unity.SaveSystem.Presets;

namespace Vortex.Unity.SaveSystem.Drivers.SlotFileDriver
{
    /// <summary>
    /// Формат файла слота: сводка (XML, можно править вручную), строка <see cref="BodyMarker"/>, сжатое тело.
    /// </summary>
    /// <remarks>
    /// Файл слота начинается с <c>&lt;</c>, тело прежнего формата (base64) — никогда. Маркер с данными не
    /// совпадает: в значениях сводки <c>&lt;</c> экранирован, в теле его не бывает. Длин блоков в файле нет — их
    /// сломала бы ручная правка сводки.
    /// </remarks>
    public sealed partial class SlotFileDriver
    {
        private const string BodyMarker = "<!--BODY-->";

        /// <summary>Служебный метаблок сводки с номером формата</summary>
        private const string FormatKey = "slotFormat";

        private const int FormatVersion = 1;

        private static string ComposeSlot(SaveSummary summary, string body) =>
            $"{Serialize(summary)}{Environment.NewLine}{BodyMarker}{Environment.NewLine}{body}";

        /// <summary>Прочитать сводку сейва любого формата; нечитаемая — исключение.</summary>
        private static SaveSummary ReadSummary(string guid)
        {
            using var reader = new StreamReader(GetSavePath(guid));
            if (!IsSlotFile(reader))
                return Deserialize<SaveSummary>(File.ReadAllText(GetOldSummaryPath(guid)));

            var text = new StringBuilder();
            ReadToBody(reader, line => text.AppendLine(line));
            var summary = Deserialize<SaveSummary>(text.ToString());

            var format = summary.GetMeta(FormatKey);
            if (!int.TryParse(format, out var version) || version < 1)
                throw new InvalidDataException($"в сводке нет номера формата ({FormatKey})");
            if (version > FormatVersion)
                throw new InvalidDataException($"формат {version} новее известного {FormatVersion}");
            return summary;
        }

        /// <summary>Прочитать и распаковать тело сейва любого формата; нечитаемое — исключение.</summary>
        private static string ReadBody(string guid)
        {
            using var reader = new StreamReader(GetSavePath(guid));
            if (IsSlotFile(reader))
                ReadToBody(reader, null);

            // Имя записи в архиве — GUID: у переименованного файла записи с таким именем нет
            return reader.ReadToEnd().Decompress(guid) ??
                   throw new InvalidDataException("в теле нет данных этого сейва");
        }

        private static bool IsSlotFile(StreamReader reader)
        {
            // Пустые строки перед сводкой могла оставить ручная правка
            while (reader.Peek() >= 0 && char.IsWhiteSpace((char)reader.Peek()))
                reader.Read();
            return reader.Peek() == '<';
        }

        /// <summary>Дочитать до начала тела; строки сводки — в <paramref name="onLine"/>.</summary>
        private static void ReadToBody(StreamReader reader, Action<string> onLine)
        {
            while (reader.ReadLine() is { } line)
            {
                if (line.Trim() == BodyMarker)
                    return;
                onLine?.Invoke(line);
            }

            throw new InvalidDataException($"нет строки {BodyMarker}");
        }

        private static string Serialize<T>(T value)
        {
            using var writer = new StringWriter();
            new XmlSerializer(typeof(T)).Serialize(writer, value);
            return writer.ToString();
        }

        private static T Deserialize<T>(string xml)
        {
            using var reader = new StringReader(xml);
            return (T)new XmlSerializer(typeof(T)).Deserialize(reader);
        }
    }
}
