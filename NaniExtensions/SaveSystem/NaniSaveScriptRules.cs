using System;
using System.Collections.Generic;
using System.Text;
using Naninovel;
using Naninovel.Commands;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Общие правила разбора сценария для сохранения позиции: метка вёрстки <c>meta:SAVE</c>, стабильные id
    /// <c>|#id|</c> и границы набора вариантов <c>@choice</c>. Одно правило для писателя и читателя позиции
    /// (снимок при сохранении, поиск позиции при загрузке) и для проверок Data Tests — расхождение дало бы продолжение
    /// не с того места.
    /// </summary>
    /// <remarks>
    /// Чистые функции над командами сценария: без сервисов Naninovel и без состояния — работают и в редакторе без
    /// запущенного движка. Поиск строки по якорю и точка продолжения сюда не входят.
    /// </remarks>
    public static class NaniSaveScriptRules
    {
        /// <summary>Имя параметра с данными вёрстки (<c>meta:KEY=value;…</c>)</summary>
        public const string MetaParameter = "meta";

        /// <summary>Ключ метки вёрстки для сохранения позиции (<c>meta:SAVE=&lt;метка&gt;</c>)</summary>
        public const string SaveKey = "SAVE";

        /// <summary>
        /// Метка вёрстки команды. Параметр <c>meta</c> ищется по имени в сценарии (алиас, иначе имя поля; без учёта
        /// регистра, как сопоставляет Naninovel) у любой команды — задел для команд внешних расширений. Не задан —
        /// <see cref="NaniSaveMetaLabelState.None"/>; значение не простой текст —
        /// <see cref="NaniSaveMetaLabelState.Unparsed"/>; иначе разбор <see cref="ParseSaveLabel"/>.
        /// </summary>
        /// <param name="command">Команда сценария</param>
        /// <param name="label">Метка при исходе <see cref="NaniSaveMetaLabelState.Label"/>; иначе пусто</param>
        public static NaniSaveMetaLabelState ReadSaveLabel(Command command, out string label)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));

            label = string.Empty;
            foreach (var parameter in CommandParameter.Extract(command))
            {
                var name = parameter.Alias ?? parameter.Id;
                if (!string.Equals(name, MetaParameter, StringComparison.OrdinalIgnoreCase))
                    continue;

                var raw = parameter.Instance?.RawValue;
                if (raw == null)
                    return NaniSaveMetaLabelState.None;

                var text = new StringBuilder();
                foreach (var part in raw.Value.Parts)
                {
                    if (part.Kind != ParameterValuePartKind.PlainText)
                        return NaniSaveMetaLabelState.Unparsed;
                    text.Append(part.Text);
                }

                return ParseSaveLabel(text.ToString(), out label);
            }

            return NaniSaveMetaLabelState.None;
        }

        /// <summary>
        /// Метка из значения <c>meta</c>: пары через <c>;</c>, ключ и значение обрезаются, значение — после первого
        /// <c>=</c>, ключ сравнивается с учётом регистра, при повторе ключа побеждает последний.
        /// </summary>
        /// <remarks>
        /// Отличие от разбора кнопки выбора (<c>AddChoiceWithMeta.Parse</c>, где пара без <c>=</c> пропускается):
        /// пара без <c>=</c> — ключ с пустым значением. Голый <c>SAVE</c> — пустая метка, а не «метки нет»: иначе
        /// ошибка вёрстки молча теряла бы якорь.
        /// </remarks>
        /// <param name="meta">Значение параметра <c>meta</c></param>
        /// <param name="label">Метка при исходе <see cref="NaniSaveMetaLabelState.Label"/>; иначе пусто</param>
        public static NaniSaveMetaLabelState ParseSaveLabel(string meta, out string label)
        {
            label = string.Empty;
            if (string.IsNullOrWhiteSpace(meta))
                return NaniSaveMetaLabelState.None;

            string value = null;
            foreach (var pair in meta.Split(';'))
            {
                var eq = pair.IndexOf('=');
                var key = (eq < 0 ? pair : pair.Substring(0, eq)).Trim();
                if (!string.Equals(key, SaveKey, StringComparison.Ordinal))
                    continue;
                value = eq < 0 ? string.Empty : pair.Substring(eq + 1).Trim();
            }

            if (value == null)
                return NaniSaveMetaLabelState.None;
            if (value.Length == 0)
                return NaniSaveMetaLabelState.Empty;
            label = value;
            return NaniSaveMetaLabelState.Label;
        }

        /// <summary>
        /// Тела стабильных id (<c>|#id|</c> без разделителей) команды — из локализуемых параметров, как их выдаёт
        /// Naninovel. Ссылки (<c>&amp;</c>) и временные id (<c>~</c>) не входят. Повторы внутри команды сохраняются.
        /// </summary>
        public static IReadOnlyList<string> GetStableIds(Command command)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));

            var ids = new List<string>();
            foreach (var parameter in CommandParameter.Extract(command))
            {
                if (parameter.Instance is not LocalizableTextParameter text || text.RawValue == null)
                    continue;
                foreach (var part in text.RawValue.Value.Parts)
                {
                    if (part.Kind != ParameterValuePartKind.IdentifiedText)
                        continue;
                    var id = part.Id;
                    if (string.IsNullOrEmpty(id)
                        || id.StartsWith(LocalizableText.RefPrefix, StringComparison.Ordinal)
                        || id.StartsWith(LocalizableText.VolatilePrefix, StringComparison.Ordinal))
                        continue;
                    ids.Add(id);
                }
            }

            return ids;
        }

        /// <summary>
        /// Первичный стабильный id команды — якорь позиции: первая часть <c>|#id|</c> безымянного локализуемого
        /// параметра (у реплики — текст, у варианта выбора — его подпись; не имя автора <c>as:</c>). Первая такая часть
        /// — ссылка (<c>&amp;</c>), временный id (<c>~</c>) или пусто, либо параметра нет — <c>null</c>.
        /// </summary>
        public static string GetPrimaryStableId(Command command)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));

            foreach (var parameter in CommandParameter.Extract(command))
            {
                if (!parameter.Nameless || parameter.Instance is not LocalizableTextParameter text
                                        || text.RawValue == null)
                    continue;
                foreach (var part in text.RawValue.Value.Parts)
                {
                    if (part.Kind != ParameterValuePartKind.IdentifiedText)
                        continue;
                    var id = part.Id;
                    return string.IsNullOrEmpty(id)
                           || id.StartsWith(LocalizableText.RefPrefix, StringComparison.Ordinal)
                           || id.StartsWith(LocalizableText.VolatilePrefix, StringComparison.Ordinal)
                        ? null
                        : id;
                }

                return null;
            }

            return null;
        }

        /// <summary>
        /// Следующая команда того же уровня вложенности: первый индекс после <paramref name="index"/> с отступом не
        /// глубже <paramref name="level"/>. Отступ равен уровню — её индекс; меньше (выход из блока) или список
        /// кончился — −1. Команды глубже (вложенные блоки) пропускаются.
        /// </summary>
        public static int NextOnLevel(IReadOnlyList<Command> commands, int index, int level)
        {
            if (commands == null)
                throw new ArgumentNullException(nameof(commands));

            for (var k = index + 1; k < commands.Count; k++)
            {
                var indent = commands[k].Indent;
                if (indent > level)
                    continue;
                return indent == level ? k : -1;
            }

            return -1;
        }

        /// <summary>
        /// Набор вариантов выбора, в который входит <c>@choice</c> с индексом <paramref name="index"/>: варианты того же
        /// уровня, идущие подряд (между ними — только их вложенные блоки). <paramref name="firstIndex"/> и
        /// <paramref name="lastIndex"/> — первый и последний варианты; <paramref name="stopIndex"/> — следующая команда
        /// уровня набора, если это <c>@stop</c>, иначе −1. Не <c>@choice</c> или индекс вне списка — <c>false</c>, все
        /// индексы −1. Метки и комментарии в список команд не входят и набор не разрывают.
        /// </summary>
        public static bool TryGetChoiceSet(IReadOnlyList<Command> commands, int index, out int firstIndex,
            out int lastIndex, out int stopIndex)
        {
            if (commands == null)
                throw new ArgumentNullException(nameof(commands));

            firstIndex = lastIndex = stopIndex = -1;
            if (index < 0 || index >= commands.Count || commands[index] is not AddChoice)
                return false;

            var level = commands[index].Indent;
            firstIndex = index;
            for (var prev = PrevOnLevel(commands, firstIndex, level);
                 prev >= 0 && commands[prev] is AddChoice;
                 prev = PrevOnLevel(commands, prev, level))
                firstIndex = prev;

            lastIndex = index;
            for (var next = NextOnLevel(commands, lastIndex, level);
                 next >= 0 && commands[next] is AddChoice;
                 next = NextOnLevel(commands, next, level))
                lastIndex = next;

            var after = NextOnLevel(commands, lastIndex, level);
            stopIndex = after >= 0 && commands[after] is Stop ? after : -1;
            return true;
        }

        // Предыдущая команда того же уровня: назад, пропуская более глубокие; встретили мельче (начало блока) — −1
        private static int PrevOnLevel(IReadOnlyList<Command> commands, int index, int level)
        {
            for (var k = index - 1; k >= 0; k--)
            {
                var indent = commands[k].Indent;
                if (indent > level)
                    continue;
                return indent == level ? k : -1;
            }

            return -1;
        }
    }
}
