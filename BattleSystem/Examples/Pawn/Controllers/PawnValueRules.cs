using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Controllers;

namespace Vortex.BattleSystem.Examples.Pawn.Controllers
{
    /// <summary>
    /// Правила корректности значений пешки — одно место для входа рождения, входа загрузки и проверки при снятии
    /// состояния. Нарушение — ошибка в лог с именем пешки и результат «нет»; лишние ключи — предупреждение, на исход не
    /// влияют. Ничего не создают и не пишут: все проверки идут до первой записи вызывающего.
    /// </summary>
    /// <remarks>
    /// Отсутствующий вход или его часть обрывает проверку сразу; нарушения значений собираются все, затем результат
    /// «нет». Правила значений смотрят только на ключи карты; ключи и пары «ресурс → ограничитель» берутся из карты.
    /// Разрешение черт, стадии и занятость ImpactWave здесь не проверяются — это дело операций.
    /// </remarks>
    internal static class PawnValueRules
    {
        private const string BirthEntry = PawnTools.BirthEntry;
        private const string LoadEntry = PawnTools.LoadEntry;
        private const string SnapshotEntry = PawnTools.SnapshotEntry;
        private const int MinLevel = 1;

        /// <summary>Ключ класса пешки: пустой — null, «класс не задан»; отказа нет</summary>
        /// <param name="classKey">Ключ класса со входа</param>
        internal static string ClassKeyOrNull(string classKey) => string.IsNullOrEmpty(classKey) ? null : classKey;

        /// <summary>
        /// Проверить вход рождения: имя, уровень, значения всех ключей карты, все значения не ниже 0, hp.max выше 0,
        /// ресурс не выше значения своего ограничителя из входа. Список черт обязателен: пешка без черт — пустой список,
        /// null — отказ. Черты по существу не проверяются.
        /// </summary>
        /// <param name="data">Вход рождения</param>
        /// <returns>true — вход корректен</returns>
        internal static bool CheckBirth(PawnBirthData data)
        {
            if (data == null)
                return Refuse(BirthEntry, null, "вход не задан");

            var name = data.Core.Id;
            var values = data.Core.Values;
            if (values == null)
                return Refuse(BirthEntry, name, "нет значений параметров");
            if (data.Traits == null)
                return Refuse(BirthEntry, name, "нет списка черт (пешка без черт — пустой список)");

            var valid = CheckId(BirthEntry, data.Core.Id);
            valid &= CheckLevel(BirthEntry, name, data.Core.Level);
            valid &= CheckKeys(BirthEntry, name, "значениях", values, true);
            valid &= CheckNonNegative(BirthEntry, name, "значение", values, true);
            valid &= CheckHpMax(BirthEntry, name, "значение", values);
            valid &= CheckResources(BirthEntry, name, values);
            return valid;
        }

        /// <summary>
        /// Проверить вход загрузки: имя, уровень, значения всех ключей карты, чистые значения обычных параметров и
        /// ограничителей, чистые значения не ниже 0, чистое hp.max выше 0, ресурс не выше игрового значения своего
        /// ограничителя. Игровые значения и ресурсы в бою бывают ниже 0 и проверяются только ограничителем — так любое
        /// снятое состояние загружается. Список снимков черт обязателен; сами снимки проверяет восстановление черт.
        /// </summary>
        /// <param name="data">Сохранённое состояние</param>
        /// <returns>true — вход корректен</returns>
        internal static bool CheckLoad(PawnSaveData data)
        {
            if (data == null)
                return Refuse(LoadEntry, null, "вход не задан");
            if (data.Core == null)
                return Refuse(LoadEntry, null, "нет ядра состояния");

            var name = data.Core.Id;
            var values = data.Core.Values;
            var pureValues = data.PureValues;
            if (values == null)
                return Refuse(LoadEntry, name, "нет значений параметров");
            if (pureValues == null)
                return Refuse(LoadEntry, name, "нет чистых значений параметров");
            if (data.Traits == null)
                return Refuse(LoadEntry, name, "нет списка снимков черт (пешка без черт — пустой список)");

            var valid = CheckId(LoadEntry, data.Core.Id);
            valid &= CheckLevel(LoadEntry, name, data.Core.Level);
            valid &= CheckKeys(LoadEntry, name, "значениях", values, true);
            valid &= CheckKeys(LoadEntry, name, "чистых значениях", pureValues, false);
            valid &= CheckNonNegative(LoadEntry, name, "чистое значение", pureValues, false);
            valid &= CheckHpMax(LoadEntry, name, "чистое значение", pureValues);
            valid &= CheckResources(LoadEntry, name, values);
            return valid;
        }

        /// <summary>
        /// Проверить готовую пешку перед снятием состояния по настоящим значениям: ресурс не выше игрового значения своего
        /// ограничителя, все значения в моменте — 0.
        /// </summary>
        /// <remarks>
        /// Предусловие — ImpactWave свободен и накопители пусты (проверяет операция снятия): незавершённую цепочку состояние
        /// не хранит.
        /// </remarks>
        /// <param name="pawn">Пешка</param>
        /// <returns>true — состояние можно снимать</returns>
        internal static bool CheckSnapshot(ExamplePawn pawn)
        {
            var valid = true;
            foreach (var definition in ExamplePawnMap.Definitions)
            {
                if (!definition.IsResource)
                    continue;
                var value = pawn.GetParameter(definition.Key).Value.RealValue;
                var limit = pawn.GetParameter(definition.LimiterKey).Value.RealValue;
                if (value > limit)
                    valid &= Refuse(SnapshotEntry, pawn.Id,
                        $"«{definition.Key}» = {value} выше ограничителя «{definition.LimiterKey}» = {limit}");
            }

            foreach (var pair in pawn.Moments)
            {
                if (pair.Value != 0)
                    valid &= Refuse(SnapshotEntry, pawn.Id,
                        $"значение в моменте «{pair.Key}» = {pair.Value} вне способности (должно быть 0)");
            }

            return valid;
        }

        private static bool CheckId(string entry, string id) =>
            !string.IsNullOrEmpty(id) || Refuse(entry, id, "имя пешки пустое");

        private static bool CheckLevel(string entry, string name, int level) =>
            level >= MinLevel || Refuse(entry, name, $"уровень {level} меньше {MinLevel}");

        private static bool CheckKeys(string entry, string name, string where, IReadOnlyDictionary<string, long> values,
            bool withResources)
        {
            var valid = true;
            foreach (var definition in ExamplePawnMap.Definitions)
            {
                if (!Participates(definition, withResources))
                    continue;
                if (!values.ContainsKey(definition.Key))
                    valid &= Refuse(entry, name, $"нет ключа «{definition.Key}» в {where}");
            }

            foreach (var key in values.Keys)
            {
                if (!IsChecked(key, withResources))
                    PawnTools.Warning(entry, name, $"ключ «{key}» в {where} не используется — пропущен");
            }

            return valid;
        }

        private static bool CheckNonNegative(string entry, string name, string what,
            IReadOnlyDictionary<string, long> values, bool withResources)
        {
            var valid = true;
            foreach (var definition in ExamplePawnMap.Definitions)
            {
                if (!Participates(definition, withResources))
                    continue;
                if (values.TryGetValue(definition.Key, out var value) && value < 0)
                    valid &= Refuse(entry, name, $"{what} «{definition.Key}» = {value} ниже 0");
            }

            return valid;
        }

        private static bool CheckHpMax(string entry, string name, string what, IReadOnlyDictionary<string, long> values)
        {
            const string key = ExampleParameterKeys.HpMax;
            return !values.TryGetValue(key, out var value) || value > 0
                   || Refuse(entry, name, $"{what} «{key}» = {value}, а должно быть выше 0");
        }

        private static bool CheckResources(string entry, string name, IReadOnlyDictionary<string, long> values)
        {
            var valid = true;
            foreach (var definition in ExamplePawnMap.Definitions)
            {
                if (!definition.IsResource)
                    continue;
                if (values.TryGetValue(definition.Key, out var value)
                    && values.TryGetValue(definition.LimiterKey, out var limit) && value > limit)
                    valid &= Refuse(entry, name,
                        $"«{definition.Key}» = {value} выше ограничителя «{definition.LimiterKey}» = {limit}");
            }

            return valid;
        }

        private static bool IsChecked(string key, bool withResources)
        {
            foreach (var definition in ExamplePawnMap.Definitions)
            {
                if (definition.Key == key)
                    return Participates(definition, withResources);
            }

            return false;
        }

        /// <summary>Строка карты участвует в проверке: все строки — с ресурсами, иначе — только не ресурсы</summary>
        private static bool Participates(ParameterDefinition definition, bool withResources) =>
            withResources || !definition.IsResource;

        private static bool Refuse(string entry, string id, string problem)
        {
            PawnTools.Error(entry, id, problem);
            return false;
        }
    }
}
