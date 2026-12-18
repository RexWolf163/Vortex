using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vortex.Core.Extensions.LogicExtensions
{
    public static partial class StringExtFile
    {
        private const string LogTag = "[StringExtFile]";

        /// <summary>
        /// Реестр источников ссылок: имя владельца → функция, отдающая в момент чистки все действующие значения
        /// владельца. Пишет только <see cref="RegisterLinkSource"/>; сброс — при входе в игру.
        /// </summary>
        private static readonly Dictionary<string, Func<IEnumerable<string>>> LinkSources =
            new(StringComparer.Ordinal);

        /// <summary>
        /// Зарегистрировать источник ссылок: при каждой <see cref="CleanFiles()"/> он отдаёт все действующие значения
        /// владельца — строки, внутри которых ищутся ссылки <c>rsfile:</c>.
        /// </summary>
        /// <param name="owner">Имя владельца для текста ошибки; уникально (порядковое сравнение).</param>
        /// <param name="source">Функция только чтения. <c>null</c> вместо набора или исключение — сбой источника
        /// при чистке.</param>
        /// <exception cref="InvalidOperationException">Владелец уже зарегистрирован.</exception>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Регистрироваться в <c>BeforeSceneLoad</c> (не в <c>SubsystemRegistration</c> — там реестр
        /// сбрасывается) и до первой чистки: источник, зарегистрированный после неё, свои файлы уже потерял.</item>
        /// <item>Источник только читает: методы хранилища из него не вызывать (<see cref="CleanFiles()"/> из
        /// источника — бесконечная рекурсия).</item>
        /// <item>Снятия регистрации нет. Синхронно, главный поток.</item>
        /// </list>
        /// </remarks>
        public static void RegisterLinkSource(string owner, Func<IEnumerable<string>> source)
        {
            if (LinkSources.ContainsKey(owner))
                throw Fail($"источник ссылок «{owner}» уже зарегистрирован.");
            LinkSources.Add(owner, source);
        }

        /// <summary>
        /// Удалить из хранилища файлы, на которые не ссылается ни один зарегистрированный источник.
        /// </summary>
        /// <returns>Сколько файлов удалено; при сбое источника — 0.</returns>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Каждый источник вызывается и перебирается целиком в своём <c>try</c>. Исключение или <c>null</c>
        /// вместо набора — сбой источника: ошибка в лог с владельцем, чистка не выполняется, остальные источники
        /// не опрашиваются.</item>
        /// <item>Предусловие: данные всех источников читаемы; момент выбирает вызывающий (ResourceSync — готовность
        /// кэша). Пустой реестр — удаляется всё.</item>
        /// <item>Сбои удаления файлов идут вызывающему, как у <see cref="CleanFiles(IEnumerable{string})"/>.</item>
        /// </list>
        /// </remarks>
        /// <exception cref="System.IO.IOException">Сбой удаления.</exception>
        public static int CleanFiles()
        {
            var values = new List<string>();
            foreach (var pair in LinkSources)
            {
                try
                {
                    var collected = pair.Value();
                    if (collected == null)
                    {
                        Debug.LogError($"{LogTag} источник ссылок «{pair.Key}» вернул null — чистка хранилища не выполнена.");
                        return 0;
                    }

                    // Перебор внутри try: ленивый источник бросает при переборе, а не при вызове
                    values.AddRange(collected);
                }
                catch (Exception exception)
                {
                    Debug.LogError($"{LogTag} сбой источника ссылок «{pair.Key}» — чистка хранилища не выполнена: {exception}");
                    return 0;
                }
            }

            return CleanFiles(values);
        }

        // Лог Unity, а не Log.Print: драйвер логгера Vortex подключается после загрузки сцены, а регистрация идёт
        // в BeforeSceneLoad
        private static Exception Fail(string message)
        {
            var text = $"{LogTag} {message}";
            Debug.LogError(text);
            return new InvalidOperationException(text);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLinkSources() => LinkSources.Clear();
    }
}
