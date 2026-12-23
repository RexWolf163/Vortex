using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.Pawn.Controllers
{
    /// <summary>
    /// Правила набора расширений пешки: новый набор по списку, набор из сохранения со сверкой состава, сбор волновых
    /// счётчиков готового набора и копия модели.
    /// Нарушение — ошибка в лог с именем пешки и результат «нет»; пешку не создают и не пишут.
    /// </summary>
    internal static class PawnExtensionRules
    {
        /// <summary>
        /// Новый набор: на каждый элемент списка — свой экземпляр того же типа со значениями конструктора. Элемент
        /// списка задаёт только тип
        /// </summary>
        /// <param name="entry">Вход операции — для лога</param>
        /// <param name="id">Имя пешки — для лога</param>
        /// <param name="list">Список расширений; пешка без расширений — пустой список</param>
        /// <param name="result">Набор «точный тип → модель»; при отказе — null</param>
        /// <returns>true — набор собран; false — списка нет, элемент пуст или тип повторяется</returns>
        internal static bool TryCreate(string entry, string id, IReadOnlyList<IPawnExtension> list,
            out Dictionary<Type, IPawnExtension> result)
        {
            result = null;
            if (list == null)
                return Refuse(entry, id, "нет списка расширений (пешка без расширений — пустой список)");

            var created = new Dictionary<Type, IPawnExtension>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == null)
                    return Refuse(entry, id, $"расширение {i} в списке пустое");
                var type = list[i].GetType();
                if (created.ContainsKey(type))
                    return Refuse(entry, id, $"расширение {type.Name} повторяется в списке");
                created.Add(type, (IPawnExtension)Activator.CreateInstance(type));
            }

            result = created;
            return true;
        }

        /// <summary>
        /// Набор из сохранения: состав — по списку, модели — копии сохранённых. Модель вне списка и нераспознанная
        /// (её тип не найден) — предупреждение и пропуск; у типа из списка нет модели — отказ
        /// </summary>
        /// <param name="entry">Вход операции — для лога</param>
        /// <param name="id">Имя пешки — для лога</param>
        /// <param name="list">Список расширений; пешка без расширений — пустой список</param>
        /// <param name="saved">Сохранённые модели; элемент null — модель не распознана</param>
        /// <param name="result">Набор «точный тип → модель»; при отказе — null</param>
        /// <returns>true — набор собран; false — список недопустим или в сохранении не хватает моделей</returns>
        internal static bool TryRestore(string entry, string id, IReadOnlyList<IPawnExtension> list,
            IReadOnlyList<IPawnExtension> saved, out Dictionary<Type, IPawnExtension> result)
        {
            result = null;
            if (!TryCreate(entry, id, list, out var restored))
                return false;

            var missing = new HashSet<Type>(restored.Keys);
            foreach (var extension in saved)
            {
                if (extension == null)
                {
                    PawnTools.Warning(entry, id, "расширение в сохранении не распознано — пропущено");
                    continue;
                }

                var type = extension.GetType();
                if (!restored.ContainsKey(type))
                {
                    PawnTools.Warning(entry, id, $"расширения {type.Name} нет в списке — пропущено");
                    continue;
                }

                restored[type] = Copy(extension);
                missing.Remove(type);
            }

            foreach (var type in missing)
                Refuse(entry, id, $"в сохранении нет расширения {type.Name}");
            if (missing.Count > 0)
                return false;

            result = restored;
            return true;
        }

        /// <summary>
        /// Волновые счётчики готового набора — одним списком. Набор — тот, что получит пешка: при загрузке модели
        /// заменяются копиями, и счётчики, собранные раньше, принадлежали бы выброшенным моделям
        /// </summary>
        /// <param name="entry">Вход операции — для лога</param>
        /// <param name="id">Имя пешки — для лога</param>
        /// <param name="extensions">Готовый набор «точный тип → модель»</param>
        /// <param name="result">Счётчики всех расширений; при отказе — null</param>
        /// <returns>true — список собран; false — расширение вернуло null или пустой элемент</returns>
        internal static bool TryCollectCounters(string entry, string id, Dictionary<Type, IPawnExtension> extensions,
            out IReadOnlyList<ImpactCounter> result)
        {
            result = null;
            var collected = new List<ImpactCounter>();
            foreach (var (type, extension) in extensions)
            {
                var counters = extension.GetWaveCounters();
                if (FindCounterListProblem(counters) is { } problem)
                    return Refuse(entry, id, $"расширение {type.Name}: {problem}");
                collected.AddRange(counters);
            }

            result = collected.AsReadOnly();
            return true;
        }

        /// <summary>Чем список волновых счётчиков расширения негоден; null — годен</summary>
        /// <param name="counters">Список, который отдало расширение</param>
        internal static string FindCounterListProblem(IReadOnlyList<ImpactCounter> counters)
        {
            if (counters == null)
                return "вместо списка волновых счётчиков — null (нет счётчиков — пустой список)";
            for (var i = 0; i < counters.Count; i++)
                if (counters[i] == null)
                    return $"волновой счётчик {i} пустой";
            return null;
        }

        /// <summary>
        /// Независимая копия модели по правилам сериализатора: в копии ровно то, что переживает сохранение
        /// </summary>
        /// <param name="extension">Модель</param>
        internal static IPawnExtension Copy(IPawnExtension extension) =>
            extension.SerializeProperties().DeserializeProperties<IPawnExtension>();

        private static bool Refuse(string entry, string id, string problem)
        {
            PawnTools.Error(entry, id, problem);
            return false;
        }
    }
}
