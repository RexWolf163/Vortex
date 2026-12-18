using System;
using System.Collections.Generic;
using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Правила построения описания баффа (Б4; отклонения О-39, О-54, О-65, О-74): перечислитель нарушений над
    /// «логики основного списка + слот «вне боя»» (логики не null, один экземпляр — один слот, id слотов непусты и
    /// уникальны вместе со слотом «вне боя», объявления ключей заданы, свои ключи непусты, без разделителя, уникальны в
    /// пресете, у чужого ключа есть владелец, виды обращения логик основного списка непусты, логика «вне боя» не в
    /// основном списке, виды слота «вне боя» допустимы, его декларации совместимы), таблица имён ключей и карты
    /// «локальный номер → индекс» по позиции слота (основной список, затем «вне боя» — позиция <c>Logics.Count</c>),
    /// признак «модификаторы вне боя»; присвоение построенного описанию целиком.
    /// </summary>
    /// <remarks>
    /// Перечислитель общий с самопроверкой пресета (редакторная часть <c>BuffDefinitionPreset</c>): построение бросает
    /// исключение по первому нарушению, самопроверка выдаёт все с путём поля. Капсулу собирает механизм итерации 8 и
    /// передаёт готовым делегатом — здесь она не вызывается. Поиска записи (<c>Database.GetRecord</c>) и идемпотентной
    /// операции «дай построенное» здесь нет. Всё собирается в локальные и присваивается одной операцией (отклонение
    /// О-60): при исключении описание остаётся непостроенным. Не горячий путь; ядро однопоточно: построение — в Загрузке
    /// (прогрев, О-56).
    /// </remarks>
    internal static class BuffDefinitionBuildRules
    {
        /// <summary>
        /// Построить описание: проверить перечислителем, разложить ключи и присвоить построенное целиком
        /// </summary>
        /// <param name="def">Описание баффа (одиночная запись)</param>
        /// <param name="capsule">Капсула описания, собранная механизмом капсулы</param>
        /// <exception cref="ArgumentNullException">Описание или капсула — null</exception>
        /// <exception cref="InvalidOperationException">
        /// Нарушены правила построения (текст — по первому нарушению перечислителя); описание уже построено
        /// </exception>
        internal static void Build(BuffDefinition def, Capsule capsule)
        {
            if (def == null)
                throw new ArgumentNullException(nameof(def));
            if (capsule == null)
                throw new ArgumentNullException(nameof(capsule));

            var logics = def.Logics;
            var outOfBattle = def.OutOfBattle;
            var violations = new List<BuffDefinitionViolation>();
            CollectViolations(logics, outOfBattle, violations);
            if (violations.Count > 0)
                throw Fail(def, violations[0], logics, outOfBattle);

            var slots = ToSlots(logics, outOfBattle);
            var slotCount = slots.Length;

            var ownCount = 0;
            for (var i = 0; i < slotCount; i++)
                ownCount += slots[i].OwnKeys.Count;

            var keyNames = new string[ownCount];
            var ownMaps = new int[slotCount][];
            var next = 0;
            for (var i = 0; i < slotCount; i++)
            {
                var own = slots[i].OwnKeys;
                var map = new int[own.Count];
                for (var k = 0; k < own.Count; k++)
                {
                    keyNames[next] = own[k];
                    map[k] = next;
                    next++;
                }

                ownMaps[i] = map;
            }

            var foreignMaps = new int[slotCount][];
            for (var i = 0; i < slotCount; i++)
            {
                var foreign = slots[i].ForeignKeys;
                var map = new int[foreign.Count];
                for (var k = 0; k < foreign.Count; k++)
                {
                    var index = IndexOf(keyNames, foreign[k]);
                    if (index < 0)
                        throw new InvalidOperationException(
                            $"Построение описания баффа «{def.GuidPreset}»: перечислитель нарушений пропустил чужой " +
                            $"ключ «{foreign[k]}» без владельца (слот {i}).");
                    map[k] = index;
                }

                foreignMaps[i] = map;
            }

            var modifiersOutOfBattle = outOfBattle != null && outOfBattle.ModifiersOutOfBattle;
            def.SetBuilt(new BuiltBuffDefinition(keyNames, ownMaps, foreignMaps, modifiersOutOfBattle, capsule));
        }

        /// <summary>
        /// Перечислить все нарушения правил построения описания — общий источник правил рантайм-построения и
        /// самопроверки пресета (отклонение О-74). Порядок: список не задан (и выход); пустые слоты основного списка;
        /// по слотам — общий экземпляр (слот дальше не проверяется), id слота, объявления ключей (не заданы — ключи
        /// слота дальше не проверяются); свои ключи по слотам; чужие ключи; виды обращения основного списка и логика
        /// «вне боя» в нём; виды и декларации слота «вне боя»
        /// </summary>
        /// <remarks>
        /// Против каскада: владельцем имени считается любое непустое своё имя (даже с разделителем или повтором); слоты
        /// с общим экземпляром и с незаданными объявлениями в проверках ключей не участвуют. Дописывает в
        /// <paramref name="into"/>, не очищая. Только чтение; без LINQ и лямбд
        /// </remarks>
        /// <param name="logics">Логики основного списка; null — нарушение «список не задан»</param>
        /// <param name="outOfBattle">Логика слота «вне боя»; null — обнуление (не нарушение)</param>
        /// <param name="into">Список, куда дописываются нарушения</param>
        /// <exception cref="ArgumentNullException">Список нарушений — null</exception>
        internal static void CollectViolations(IReadOnlyList<BuffLogic> logics, BuffOutOfBattleLogic outOfBattle,
            List<BuffDefinitionViolation> into)
        {
            if (into == null)
                throw new ArgumentNullException(nameof(into));
            if (logics == null)
            {
                into.Add(BuffDefinitionViolation.ListMissing());
                return;
            }

            var count = logics.Count;
            var slots = ToSlots(logics, outOfBattle);
            var shared = new bool[slots.Length];
            var keyed = new bool[slots.Length];
            CollectEmptySlots(slots, count, into);
            CollectSlotIdentity(slots, shared, keyed, into);
            CollectOwnKeys(slots, keyed, into);
            CollectForeignKeys(slots, keyed, into);
            CollectMainListLogics(slots, count, shared, into);
            if (outOfBattle != null && !shared[count])
                CollectOutOfBattleSlot(outOfBattle, count, into);
        }

        /// <summary>
        /// Плоский список слотов описания: логики основного списка по порядку, затем логика «вне боя» (если задана) —
        /// позиция <c>logics.Count</c>. Пустые слоты основного списка остаются null
        /// </summary>
        private static BuffLogic[] ToSlots(IReadOnlyList<BuffLogic> logics, BuffOutOfBattleLogic outOfBattle)
        {
            var count = logics.Count;
            var slots = new BuffLogic[count + (outOfBattle == null ? 0 : 1)];
            for (var i = 0; i < count; i++)
                slots[i] = logics[i];
            if (outOfBattle != null)
                slots[count] = outOfBattle;
            return slots;
        }

        /// <summary>Пустые слоты основного списка — по позициям</summary>
        private static void CollectEmptySlots(BuffLogic[] slots, int count, List<BuffDefinitionViolation> into)
        {
            for (var i = 0; i < count; i++)
                if (slots[i] == null)
                    into.Add(BuffDefinitionViolation.EmptySlot(i));
        }

        /// <summary>
        /// Идентичность слотов: общий экземпляр логики (слот дальше не проверяется, отмечается в
        /// <paramref name="shared"/>), id слота пуст или повторён, объявления ключей не заданы (ключи слота дальше не
        /// проверяются); слоты с заданными объявлениями отмечаются в <paramref name="keyed"/>
        /// </summary>
        private static void CollectSlotIdentity(BuffLogic[] slots, bool[] shared, bool[] keyed,
            List<BuffDefinitionViolation> into)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot == null)
                    continue;
                var first = IndexOfInstance(slots, i, slot);
                if (first >= 0)
                {
                    shared[i] = true;
                    into.Add(BuffDefinitionViolation.SharedInstance(i, first));
                    continue;
                }

                if (!slot.HasSlotId)
                    into.Add(BuffDefinitionViolation.EmptySlotId(i));
                else
                {
                    first = IndexOfSlotId(slots, i, slot.SlotId);
                    if (first >= 0)
                        into.Add(BuffDefinitionViolation.RepeatedSlotId(i, first, slot.SlotId));
                }

                if (slot.OwnKeys == null || slot.ForeignKeys == null)
                {
                    into.Add(BuffDefinitionViolation.KeysNotDeclared(i));
                    continue;
                }

                keyed[i] = true;
            }
        }

        /// <summary>
        /// Свои ключи слотов с заданными объявлениями: имя пусто, содержит разделитель сохранения, повторяет имя
        /// предыдущего владельца в пресете
        /// </summary>
        private static void CollectOwnKeys(BuffLogic[] slots, bool[] keyed, List<BuffDefinitionViolation> into)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                if (!keyed[i])
                    continue;
                var own = slots[i].OwnKeys;
                for (var k = 0; k < own.Count; k++)
                {
                    var name = own[k];
                    if (string.IsNullOrEmpty(name))
                    {
                        into.Add(BuffDefinitionViolation.EmptyKeyName(i, k));
                        continue;
                    }

                    if (name.IndexOf(BuffMetadata.KeySeparator) >= 0)
                        into.Add(BuffDefinitionViolation.KeyHasSeparator(i, name));
                    var owner = IndexOfOwner(slots, keyed, i, k, name);
                    if (owner >= 0)
                        into.Add(BuffDefinitionViolation.RepeatedKeyName(i, owner, name));
                }
            }
        }

        /// <summary>Чужие ключи слотов с заданными объявлениями: у каждого есть владелец среди своих имён пресета</summary>
        private static void CollectForeignKeys(BuffLogic[] slots, bool[] keyed, List<BuffDefinitionViolation> into)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                if (!keyed[i])
                    continue;
                var foreign = slots[i].ForeignKeys;
                for (var k = 0; k < foreign.Count; k++)
                    if (string.IsNullOrEmpty(foreign[k]) || IndexOfOwner(slots, keyed, slots.Length, 0, foreign[k]) < 0)
                        into.Add(BuffDefinitionViolation.ForeignKeyWithoutOwner(i, foreign[k]));
            }
        }

        /// <summary>
        /// Логики основного списка (кроме пустых и общих экземпляров): логика «вне боя» не стоит в основном списке,
        /// виды обращения непусты
        /// </summary>
        private static void CollectMainListLogics(BuffLogic[] slots, int count, bool[] shared,
            List<BuffDefinitionViolation> into)
        {
            for (var i = 0; i < count; i++)
            {
                var slot = slots[i];
                if (slot == null || shared[i])
                    continue;
                if (slot is BuffOutOfBattleLogic)
                    into.Add(BuffDefinitionViolation.OutOfBattleInMainList(i, slot.GetType().Name));
                if (slot.CallKinds.IsEmpty)
                    into.Add(BuffDefinitionViolation.NoCallKinds(i));
            }
        }

        /// <summary>
        /// Слот «вне боя» (позиция <paramref name="position"/>): виды обращения — только допустимые
        /// (<see cref="IsOutOfBattleCallKind"/>), декларации «модификаторы вне боя» и «откладывает эффекты применения»
        /// не заданы одновременно
        /// </summary>
        private static void CollectOutOfBattleSlot(BuffOutOfBattleLogic outOfBattle, int position,
            List<BuffDefinitionViolation> into)
        {
            var kinds = outOfBattle.CallKinds;
            var allKinds = Enum.GetValues(typeof(CallKind));
            for (var i = 0; i < allKinds.Length; i++)
            {
                var kind = (CallKind)allKinds.GetValue(i);
                if (kinds.Contains(kind) && !IsOutOfBattleCallKind(kind))
                    into.Add(BuffDefinitionViolation.OutOfBattleCallKind(position, kind.ToString()));
            }

            if (outOfBattle.ModifiersOutOfBattle && outOfBattle.DefersApplyEffects)
                into.Add(BuffDefinitionViolation.OutOfBattleDeclarationConflict(position));
        }

        /// <summary>
        /// Вид обращения допустим для логики слота «вне боя»: вход в бой, выход из боя, такт Idle (отклонение О-75)
        /// </summary>
        /// <param name="kind">Вид обращения</param>
        internal static bool IsOutOfBattleCallKind(CallKind kind) =>
            kind == CallKind.BattleEnter || kind == CallKind.BattleExit || kind == CallKind.IdleTick;

        private static int IndexOfInstance(BuffLogic[] slots, int count, BuffLogic slot)
        {
            for (var i = 0; i < count; i++)
                if (ReferenceEquals(slots[i], slot))
                    return i;
            return -1;
        }

        private static int IndexOfSlotId(BuffLogic[] slots, int count, string slotId)
        {
            for (var i = 0; i < count; i++)
                if (slots[i] != null && string.Equals(slots[i].SlotId, slotId, StringComparison.Ordinal))
                    return i;
            return -1;
        }

        /// <summary>
        /// Позиция первого слота, владеющего непустым своим именем, — среди слотов до <paramref name="slotLimit"/> и
        /// ключей до <paramref name="keyLimit"/> в самом слоте <paramref name="slotLimit"/>; −1 — владельца нет
        /// </summary>
        private static int IndexOfOwner(BuffLogic[] slots, bool[] keyed, int slotLimit, int keyLimit, string name)
        {
            for (var i = 0; i <= slotLimit && i < slots.Length; i++)
            {
                if (!keyed[i])
                    continue;
                var own = slots[i].OwnKeys;
                var limit = i == slotLimit ? keyLimit : own.Count;
                for (var k = 0; k < limit; k++)
                    if (string.Equals(own[k], name, StringComparison.Ordinal))
                        return i;
            }

            return -1;
        }

        private static int IndexOf(string[] names, string name)
        {
            for (var i = 0; i < names.Length; i++)
                if (string.Equals(names[i], name, StringComparison.Ordinal))
                    return i;
            return -1;
        }

        private static InvalidOperationException Fail(BuffDefinition def, in BuffDefinitionViolation violation,
            IReadOnlyList<BuffLogic> logics, BuffOutOfBattleLogic outOfBattle)
        {
            if (violation.Slot < 0)
                return new InvalidOperationException(
                    $"Построение описания баффа «{def.GuidPreset}»: {violation.Reason(0)}.");
            var count = logics.Count;
            var slot = violation.Slot < count ? logics[violation.Slot] : outOfBattle;
            var place = violation.SlotName(count);
            var reason = violation.Reason(count);
            return slot != null && slot.HasSlotId
                ? new InvalidOperationException(
                    $"Построение описания баффа «{def.GuidPreset}», {place} «{slot.SlotId}»: {reason}.")
                : new InvalidOperationException($"Построение описания баффа «{def.GuidPreset}», {place}: {reason}.");
        }
    }
}
