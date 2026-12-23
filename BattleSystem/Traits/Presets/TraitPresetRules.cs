#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Abstractions;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Traits.Presets
{
    /// <summary>Роль слот-списка в пресете черты — что в нём допустимо</summary>
    internal enum TraitSlotRole
    {
        /// <summary>Поведение: логики основы по видам обращения и логики-модификаторы, без реакций</summary>
        Behaviour,

        /// <summary>Реакции: только реакции черты</summary>
        Reactions,

        /// <summary>Сверка новичка: только реакции черты на кадр «наложение»; список не пуст</summary>
        NewcomerCheck
    }

    /// <summary>Слот-список пресета с путём поля и ролью — вход правил пресета</summary>
    internal readonly struct RoledSlotList
    {
        /// <summary>Путь поля у пресета</summary>
        public readonly string Path;

        /// <summary>Слот-список</summary>
        public readonly SlotList List;

        /// <summary>Роль списка</summary>
        public readonly TraitSlotRole Role;

        public RoledSlotList(string path, SlotList list, TraitSlotRole role)
        {
            Path = path;
            List = list;
            Role = role;
        }
    }

    /// <summary>Обязательный слот стратегии пресета с путём поля — вход правил пресета</summary>
    internal readonly struct StrategySlot
    {
        /// <summary>Путь поля у пресета</summary>
        public readonly string Path;

        /// <summary>Стратегия слота</summary>
        public readonly AbilityStrategy Strategy;

        public StrategySlot(string path, AbilityStrategy strategy)
        {
            Path = path;
            Strategy = strategy;
        }
    }

    /// <summary>
    /// Правила самопроверки пресета черты: объявления полей (ключи непусты и не повторяются), роль каждого слота по
    /// списку, один экземпляр логики в двух списках, заявленные ключи полей логик и стратегий объявлены, обязательные
    /// списки и слоты заданы; сверка переноса пресета в рабочую копию. Пишет только замечания; данные не меняет и
    /// логики не вызывает — читает их геттеры.
    /// </summary>
    internal static class TraitPresetRules
    {
        private const string LostInTransfer =
            "перенос в рабочую копию его потерял — имена и типы свойств пресета и записи должны совпадать.";

        /// <summary>Правила состава пресета черты</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="declarationsPath">Путь поля объявлений</param>
        /// <param name="declarations">Объявления полей</param>
        /// <param name="lists">Слот-списки пресета с ролями</param>
        /// <param name="strategies">Обязательные слоты стратегий</param>
        internal static void CheckComposition(List<SelfCheckIssue> issues, string declarationsPath,
            IReadOnlyList<FieldDeclaration> declarations, IReadOnlyList<RoledSlotList> lists,
            IReadOnlyList<StrategySlot> strategies)
        {
            var declared = CheckDeclarations(issues, declarationsPath, declarations);
            var listOf = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
            for (var l = 0; l < lists.Count; l++)
            {
                var entry = lists[l];
                if (entry.List == null)
                {
                    issues.Add(Error(entry.Path, "Слот-список не задан (null)."));
                    continue;
                }

                issues.AddNested(entry.Path, entry.List);
                var slots = entry.List.Slots;
                if (entry.Role == TraitSlotRole.NewcomerCheck && slots.Count == 0)
                    issues.Add(Error(entry.Path, "Список сверки новичка пуст — бафф обязан сверять новичка."));

                for (var i = 0; i < slots.Count; i++)
                {
                    var logic = slots[i];
                    if (logic == null)
                        continue;
                    var path = SlotList.GetSlotPath(entry.Path, i);
                    if (listOf.TryGetValue(logic, out var other))
                    {
                        if (other != l)
                            issues.Add(Error(path,
                                $"Тот же экземпляр логики стоит в списке {lists[other].Path} (дублирование ссылки) — " +
                                "создайте логику заново."));
                        continue;
                    }

                    listOf.Add(logic, l);
                    CheckRole(issues, path, entry.Role, logic);
                    CheckKeys(issues, path, logic as IFieldKeyUser, declared);
                }
            }

            foreach (var slot in strategies)
            {
                if (slot.Strategy == null)
                {
                    issues.Add(Error(slot.Path, "Стратегия не задана — способности нужны проверка и план запуска."));
                    continue;
                }

                issues.AddNested(slot.Path, slot.Strategy);
                CheckKeys(issues, slot.Path, slot.Strategy as IFieldKeyUser, declared);
            }
        }

        /// <summary>Перенос слот-списка: в записи задан и с тем же числом слотов, если задан в пресете</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="path">Путь поля у пресета</param>
        /// <param name="preset">Слот-список пресета</param>
        /// <param name="record">Слот-список записи после переноса</param>
        internal static void CheckListTransfer(List<SelfCheckIssue> issues, string path, SlotList preset,
            SlotList record)
        {
            if (preset != null && (record == null || record.Slots.Count != preset.Slots.Count))
                issues.Add(Error(path, $"Слот-список: {LostInTransfer}"));
        }

        /// <summary>Перенос объявлений: в записи заданы и в том же числе, если заданы в пресете</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="path">Путь поля у пресета</param>
        /// <param name="preset">Объявления пресета</param>
        /// <param name="record">Объявления записи после переноса</param>
        internal static void CheckDeclarationsTransfer(List<SelfCheckIssue> issues, string path,
            IReadOnlyList<FieldDeclaration> preset, IReadOnlyList<FieldDeclaration> record)
        {
            if (preset != null && (record == null || record.Count != preset.Count))
                issues.Add(Error(path, $"Объявления полей: {LostInTransfer}"));
        }

        /// <summary>Перенос стратегии: в записи задана, если задана в пресете</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="path">Путь поля у пресета</param>
        /// <param name="preset">Стратегия пресета</param>
        /// <param name="record">Стратегия записи после переноса</param>
        internal static void CheckStrategyTransfer(List<SelfCheckIssue> issues, string path, AbilityStrategy preset,
            AbilityStrategy record)
        {
            if (preset != null && record == null)
                issues.Add(Error(path, $"Стратегия: {LostInTransfer}"));
        }

        /// <summary>Ключи объявлений непусты и не повторяются (порядково); результат — объявленные ключи</summary>
        private static HashSet<string> CheckDeclarations(List<SelfCheckIssue> issues, string path,
            IReadOnlyList<FieldDeclaration> declarations)
        {
            var declared = new HashSet<string>(StringComparer.Ordinal);
            if (declarations == null)
            {
                issues.Add(Error(path, "Объявления полей не заданы (null)."));
                return declared;
            }

            for (var i = 0; i < declarations.Count; i++)
            {
                var key = declarations[i].Key;
                if (string.IsNullOrEmpty(key))
                    issues.Add(Error($"{path}[{i}]", "Пустой ключ поля."));
                else if (!declared.Add(key))
                    issues.Add(Error($"{path}[{i}]", $"Ключ поля «{key}» объявлен повторно."));
            }

            return declared;
        }

        /// <summary>Логика допустима в списке своей роли</summary>
        private static void CheckRole(List<SelfCheckIssue> issues, string path, TraitSlotRole role, SlotLogic logic)
        {
            switch (role)
            {
                case TraitSlotRole.Behaviour:
                    if (logic is TraitReaction)
                        issues.Add(Error(path,
                            "Реакция черты в поведении — реакции собираются только из списков реакций и сверки."));
                    else if (logic is ValidatorLogic)
                        issues.Add(Error(path, "Валидатор в поведении — его место в настройках основы."));
                    else if (logic is TraitModifierLogic && logic.AnsweredKinds is { Count: > 0 })
                        issues.Add(Error(path,
                            "У логики-модификатора есть виды обращения — её опрашивает сбор модификаторов, не капсула."));
                    break;
                case TraitSlotRole.Reactions:
                case TraitSlotRole.NewcomerCheck:
                    if (logic is not TraitReaction reaction)
                        issues.Add(Error(path, "В списке допустимы только реакции черты."));
                    else if (role == TraitSlotRole.NewcomerCheck && reaction.FrameKinds != null &&
                             !OnlyApply(reaction.FrameKinds))
                        issues.Add(Error(path,
                            $"Реакция сверки отвечает только на кадр «наложение» — виды кадра: ровно «{CallKinds.Apply}»."));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(role), role, null);
            }
        }

        /// <summary>Заявленные ключи полей непусты и объявлены в пресете</summary>
        private static void CheckKeys(List<SelfCheckIssue> issues, string path, IFieldKeyUser user,
            HashSet<string> declared)
        {
            if (user == null)
                return;
            var keys = user.RequiredFieldKeys;
            if (keys == null)
            {
                issues.Add(Error(path, "Заявка ключей полей не задана (null)."));
                return;
            }

            foreach (var key in keys)
                if (string.IsNullOrEmpty(key))
                    issues.Add(Error(path, "Пустой ключ поля в заявке."));
                else if (!declared.Contains(key))
                    issues.Add(Error(path, $"Ключ поля «{key}» не объявлен в пресете."));
        }

        private static bool OnlyApply(IReadOnlyList<string> kinds) =>
            kinds.Count == 1 && string.Equals(kinds[0], CallKinds.Apply, StringComparison.Ordinal);

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
