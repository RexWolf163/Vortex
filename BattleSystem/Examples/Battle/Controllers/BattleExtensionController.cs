using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Правила набора расширений боя: набор для старта из состава, набор из снимка и копии для снимка. Состав всегда
    /// равен списку из настроек боя. Модель боя не пишет.
    /// </summary>
    /// <remarks>
    /// Список из настроек приходит проверенным: без пустых элементов и повторов типа. Копия снимается сериализатором
    /// Vortex: в ней ровно то, что переживает сохранение.
    /// </remarks>
    internal static class BattleExtensionController
    {
        /// <summary>
        /// Набор для старта из состава: на каждый тип списка — копия переданной модели, а если её не передали, новая со
        /// значениями конструктора
        /// </summary>
        /// <param name="list">Список расширений из настроек боя</param>
        /// <param name="given">Модели из состава боя</param>
        /// <param name="problem">Почему набор не собран; null — собран</param>
        /// <returns>
        /// Набор «точный тип → модель»; null — среди переданных пустая, повтор типа, тип вне списка или модель, которую
        /// не удалось скопировать
        /// </returns>
        internal static Dictionary<Type, IBattleExtension> Create(IReadOnlyList<IBattleExtension> list,
            IReadOnlyList<IBattleExtension> given, out string problem)
        {
            var result = CreateDefault(list);
            var filled = new HashSet<Type>();
            for (var i = 0; i < given.Count; i++)
            {
                IBattleExtension copy;
                var type = given[i]?.GetType();
                if (type == null)
                    problem = $"расширение {i} в составе боя пустое";
                else if (!result.ContainsKey(type))
                    problem = $"расширения {type.Name} нет в списке расширений боя — добавьте его в настройки боя";
                else if (!filled.Add(type))
                    problem = $"расширение {type.Name} повторяется в составе боя";
                else if ((copy = Copy(given[i])) == null)
                    problem = $"расширение {type.Name} не скопировано, причина выше в логе";
                else
                {
                    result[type] = copy;
                    continue;
                }

                return null;
            }

            problem = null;
            return result;
        }

        /// <summary>
        /// Набор из снимка: копии сохранённых моделей. Модель вне списка и нераспознанная (её тип не найден) —
        /// предупреждение и пропуск
        /// </summary>
        /// <param name="list">Список расширений из настроек боя</param>
        /// <param name="saved">Модели из снимка; элемент null — модель не распознана</param>
        /// <param name="problem">Почему набор не собран; null — собран</param>
        /// <returns>
        /// Набор «точный тип → модель»; null — в снимке нет модели для типа из списка или её не удалось скопировать
        /// </returns>
        internal static Dictionary<Type, IBattleExtension> Restore(IReadOnlyList<IBattleExtension> list,
            IReadOnlyList<IBattleExtension> saved, out string problem)
        {
            var result = CreateDefault(list);
            var missing = new HashSet<Type>(result.Keys);
            foreach (var extension in saved)
            {
                if (extension == null)
                {
                    BattleTools.Warning("Загрузка боя из снимка: расширение боя не распознано — пропущено.");
                    continue;
                }

                var type = extension.GetType();
                if (!result.ContainsKey(type))
                {
                    BattleTools.Warning(
                        $"Загрузка боя из снимка: расширения {type.Name} нет в списке расширений боя — пропущено.");
                    continue;
                }

                var copy = Copy(extension);
                if (copy == null)
                {
                    problem = $"расширение {type.Name} из снимка не скопировано, причина выше в логе";
                    return null;
                }

                result[type] = copy;
                missing.Remove(type);
            }

            problem = missing.Count == 0
                ? null
                : $"в снимке нет расширений боя: {string.Join(", ", GetNames(missing))}";
            return problem == null ? result : null;
        }

        /// <summary>Копии расширений для снимка</summary>
        /// <param name="extensions">Набор модели боя</param>
        internal static IBattleExtension[] CopyAll(IReadOnlyDictionary<Type, IBattleExtension> extensions)
        {
            var result = new IBattleExtension[extensions.Count];
            var i = 0;
            foreach (var extension in extensions.Values)
                result[i++] = Copy(extension);
            return result;
        }

        private static Dictionary<Type, IBattleExtension> CreateDefault(IReadOnlyList<IBattleExtension> list)
        {
            var result = new Dictionary<Type, IBattleExtension>(list.Count);
            foreach (var sample in list)
                result.Add(sample.GetType(), (IBattleExtension)Activator.CreateInstance(sample.GetType()));
            return result;
        }

        private static IBattleExtension Copy(IBattleExtension extension) =>
            extension.SerializeProperties().DeserializeProperties<IBattleExtension>();

        private static IEnumerable<string> GetNames(IEnumerable<Type> types)
        {
            foreach (var type in types)
                yield return type.Name;
        }
    }
}
