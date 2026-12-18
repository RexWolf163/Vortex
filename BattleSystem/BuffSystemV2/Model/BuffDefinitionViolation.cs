using System;
using Vortex.BattleSystem.BuffSystemV2.Model.Enums;

namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Одно нарушение правил построения описания баффа — нейтральный результат общего перечислителя (отклонение О-74):
    /// причина, позиция слота, позиция первого вхождения (для повторов), номер своего ключа, имя (id слота, имя ключа,
    /// тип логики или вид обращения — по причине). Текст причины — один на рантайм-исключение и замечание самопроверки.
    /// Создаётся только фабриками перечислителя. Не сохраняется.
    /// </summary>
    /// <remarks>
    /// Позиция слота: основной список — <c>0..Logics.Count-1</c>, слот «вне боя» — <c>Logics.Count</c>; −1 — список
    /// целиком. В тексте слот «вне боя» называется по имени, поэтому методы текста принимают длину основного списка.
    /// Пути поля инспектора, вида замечания, id пресета и исключения здесь нет.
    /// </remarks>
    internal readonly struct BuffDefinitionViolation
    {
        private BuffDefinitionViolation(BuffDefinitionViolationKind kind, int slot, int firstSlot, int keyIndex,
            string name)
        {
            Kind = kind;
            Slot = slot;
            FirstSlot = firstSlot;
            KeyIndex = keyIndex;
            Name = name;
        }

        /// <summary>Причина нарушения</summary>
        internal BuffDefinitionViolationKind Kind { get; }

        /// <summary>Позиция слота: основной список, затем «вне боя» (<c>Logics.Count</c>); −1 — список целиком</summary>
        internal int Slot { get; }

        /// <summary>Позиция первого вхождения (повтор экземпляра, id слота, имени ключа); −1 — нет</summary>
        internal int FirstSlot { get; }

        /// <summary>Номер своего ключа в объявлениях слота (пустое имя); −1 — нет</summary>
        internal int KeyIndex { get; }

        /// <summary>Id слота, имя ключа, имя типа логики или вида обращения — по причине; null — нет</summary>
        internal string Name { get; }

        /// <summary>Список логик не задан</summary>
        internal static BuffDefinitionViolation ListMissing() =>
            new(BuffDefinitionViolationKind.ListMissing, -1, -1, -1, null);

        /// <summary>Пустой слот основного списка</summary>
        /// <param name="slot">Позиция слота</param>
        internal static BuffDefinitionViolation EmptySlot(int slot) =>
            new(BuffDefinitionViolationKind.EmptySlot, slot, -1, -1, null);

        /// <summary>Тот же экземпляр логики, что в более раннем слоте</summary>
        /// <param name="slot">Позиция слота</param>
        /// <param name="firstSlot">Позиция первого вхождения экземпляра</param>
        internal static BuffDefinitionViolation SharedInstance(int slot, int firstSlot) =>
            new(BuffDefinitionViolationKind.SharedInstance, slot, firstSlot, -1, null);

        /// <summary>Id слота не задан</summary>
        /// <param name="slot">Позиция слота</param>
        internal static BuffDefinitionViolation EmptySlotId(int slot) =>
            new(BuffDefinitionViolationKind.EmptySlotId, slot, -1, -1, null);

        /// <summary>Id слота повторяет более ранний слот</summary>
        /// <param name="slot">Позиция слота-повтора</param>
        /// <param name="firstSlot">Позиция первого вхождения id</param>
        /// <param name="id">Id слота</param>
        internal static BuffDefinitionViolation RepeatedSlotId(int slot, int firstSlot, string id) =>
            new(BuffDefinitionViolationKind.RepeatedSlotId, slot, firstSlot, -1, id);

        /// <summary>Объявления ключей метаданных не заданы</summary>
        /// <param name="slot">Позиция слота</param>
        internal static BuffDefinitionViolation KeysNotDeclared(int slot) =>
            new(BuffDefinitionViolationKind.KeysNotDeclared, slot, -1, -1, null);

        /// <summary>Пустое имя своего ключа</summary>
        /// <param name="slot">Позиция слота</param>
        /// <param name="keyIndex">Номер ключа в объявлениях слота</param>
        internal static BuffDefinitionViolation EmptyKeyName(int slot, int keyIndex) =>
            new(BuffDefinitionViolationKind.EmptyKeyName, slot, -1, keyIndex, null);

        /// <summary>Имя своего ключа содержит разделитель</summary>
        /// <param name="slot">Позиция слота</param>
        /// <param name="name">Имя ключа</param>
        internal static BuffDefinitionViolation KeyHasSeparator(int slot, string name) =>
            new(BuffDefinitionViolationKind.KeyHasSeparator, slot, -1, -1, name);

        /// <summary>Имя своего ключа повторяет ключ более раннего владельца</summary>
        /// <param name="slot">Позиция слота</param>
        /// <param name="firstSlot">Позиция слота первого владельца имени</param>
        /// <param name="name">Имя ключа</param>
        internal static BuffDefinitionViolation RepeatedKeyName(int slot, int firstSlot, string name) =>
            new(BuffDefinitionViolationKind.RepeatedKeyName, slot, firstSlot, -1, name);

        /// <summary>У читаемого чужого ключа нет владельца</summary>
        /// <param name="slot">Позиция слота</param>
        /// <param name="name">Имя чужого ключа (может быть null)</param>
        internal static BuffDefinitionViolation ForeignKeyWithoutOwner(int slot, string name) =>
            new(BuffDefinitionViolationKind.ForeignKeyWithoutOwner, slot, -1, -1, name);

        /// <summary>Логика «вне боя» стоит в основном списке</summary>
        /// <param name="slot">Позиция слота</param>
        /// <param name="typeName">Имя типа логики</param>
        internal static BuffDefinitionViolation OutOfBattleInMainList(int slot, string typeName) =>
            new(BuffDefinitionViolationKind.OutOfBattleInMainList, slot, -1, -1, typeName);

        /// <summary>Логика основного списка не объявляет видов обращения</summary>
        /// <param name="slot">Позиция слота</param>
        internal static BuffDefinitionViolation NoCallKinds(int slot) =>
            new(BuffDefinitionViolationKind.NoCallKinds, slot, -1, -1, null);

        /// <summary>Логика слота «вне боя» объявляет недопустимый там вид обращения</summary>
        /// <param name="slot">Позиция слота «вне боя»</param>
        /// <param name="callKind">Имя вида обращения</param>
        internal static BuffDefinitionViolation OutOfBattleCallKind(int slot, string callKind) =>
            new(BuffDefinitionViolationKind.OutOfBattleCallKind, slot, -1, -1, callKind);

        /// <summary>Логика слота «вне боя» объявляет и «модификаторы вне боя», и «откладывает эффекты применения»</summary>
        /// <param name="slot">Позиция слота «вне боя»</param>
        internal static BuffDefinitionViolation OutOfBattleDeclarationConflict(int slot) =>
            new(BuffDefinitionViolationKind.OutOfBattleDeclarationConflict, slot, -1, -1, null);

        /// <summary>
        /// Название слота нарушения: «слот N» или «слот «вне боя»»; у нарушения списка целиком — null
        /// </summary>
        /// <param name="mainCount">Длина основного списка (позиция слота «вне боя»)</param>
        internal string SlotName(int mainCount) => Slot < 0 ? null : $"слот {SlotRef(Slot, mainCount)}";

        /// <summary>
        /// Текст причины без названия слота — общий для рантайм-исключения и замечания самопроверки
        /// </summary>
        /// <param name="mainCount">Длина основного списка (позиция слота «вне боя»)</param>
        /// <exception cref="InvalidOperationException">Неизвестная причина</exception>
        internal string Reason(int mainCount) => Kind switch
        {
            BuffDefinitionViolationKind.ListMissing => "список логик не задан",
            BuffDefinitionViolationKind.EmptySlot => "пустой слот логики",
            BuffDefinitionViolationKind.SharedInstance =>
                $"та же логика, что в слоте {SlotRef(FirstSlot, mainCount)}",
            BuffDefinitionViolationKind.EmptySlotId => "не задан id слота",
            BuffDefinitionViolationKind.RepeatedSlotId =>
                $"id слота «{Name}» повторяет слот {SlotRef(FirstSlot, mainCount)}",
            BuffDefinitionViolationKind.KeysNotDeclared => "объявления ключей метаданных не заданы",
            BuffDefinitionViolationKind.EmptyKeyName => $"пустое имя своего ключа метаданных (номер {KeyIndex})",
            BuffDefinitionViolationKind.KeyHasSeparator =>
                $"имя ключа «{Name}» содержит разделитель «{BuffMetadata.KeySeparator}»",
            BuffDefinitionViolationKind.RepeatedKeyName =>
                $"ключ метаданных «{Name}» повторяет ключ слота {SlotRef(FirstSlot, mainCount)}; для двух логик " +
                "одного класса нужен суффикс из параметров",
            BuffDefinitionViolationKind.ForeignKeyWithoutOwner =>
                $"у читаемого чужого ключа «{Name}» нет владельца в пресете",
            BuffDefinitionViolationKind.OutOfBattleInMainList =>
                $"логика «вне боя» ({Name}) стоит в основном списке — её место в слоте «Поведение вне боя»",
            BuffDefinitionViolationKind.NoCallKinds =>
                "логика не объявляет ни одного вида обращения — капсула её не вызовет",
            BuffDefinitionViolationKind.OutOfBattleCallKind =>
                $"логика объявляет вид обращения «{Name}» — слот «вне боя» отвечает только на вход в бой, выход " +
                "из боя и такт Idle",
            BuffDefinitionViolationKind.OutOfBattleDeclarationConflict =>
                "логика объявляет и «модификаторы вне боя», и «откладывает эффекты применения»: при индикации " +
                "модификаторы вне боя не действуют",
            _ => throw new InvalidOperationException($"Неизвестная причина нарушения описания баффа «{Kind}».")
        };

        /// <summary>
        /// Полный текст нарушения: «слот N: причина» / «слот «вне боя»: причина»; у нарушения списка целиком — причина
        /// </summary>
        /// <param name="mainCount">Длина основного списка (позиция слота «вне боя»)</param>
        /// <exception cref="InvalidOperationException">Неизвестная причина</exception>
        internal string Describe(int mainCount) =>
            Slot < 0 ? Reason(mainCount) : $"{SlotName(mainCount)}: {Reason(mainCount)}";

        private static string SlotRef(int slot, int mainCount) => slot == mainCount ? "«вне боя»" : slot.ToString();
    }
}
