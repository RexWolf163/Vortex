using System.Collections.Generic;

namespace Vortex.BattleSystem.Examples.Grammar
{
    /// <summary>Вид значения подстановки</summary>
    public enum PhraseValueKind
    {
        /// <summary>Ключ локализации — переводится при сборке</summary>
        Key,

        /// <summary>Число — выводится как есть</summary>
        Number,

        /// <summary>Список ключей локализации — каждый переводится, собираются через разделитель набора шаблонов</summary>
        KeyList,

        /// <summary>Готовый текст — выводится как есть</summary>
        Text
    }

    /// <summary>
    /// Одна подстановка в шаблон фразы: слот шаблона (<c>{Pawn.Name}</c> — слот <c>Pawn.Name</c>), значение и тег типа
    /// подстановки. По тегу набор шаблонов окрашивает подстановку (<see cref="PhraseTemplates"/>); пустой тег — без цвета
    /// </summary>
    public readonly struct PhraseParam
    {
        public string Slot { get; }

        public PhraseValueKind Kind { get; }

        /// <summary>
        /// Ключ локализации (<see cref="PhraseValueKind.Key"/>) или готовый текст (<see cref="PhraseValueKind.Text"/>)
        /// </summary>
        public string Key { get; }

        /// <summary>Число (<see cref="PhraseValueKind.Number"/>)</summary>
        public int Number { get; }

        /// <summary>Ключи локализации (<see cref="PhraseValueKind.KeyList"/>)</summary>
        public IReadOnlyList<string> Keys { get; }

        public string Tag { get; }

        private PhraseParam(string slot, PhraseValueKind kind, string key, int number, IReadOnlyList<string> keys,
            string tag)
        {
            Slot = slot;
            Kind = kind;
            Key = key;
            Number = number;
            Keys = keys;
            Tag = tag;
        }

        public static PhraseParam OfKey(string slot, string key, string tag = null) =>
            new(slot, PhraseValueKind.Key, key, 0, null, tag);

        public static PhraseParam OfText(string slot, string text, string tag = null) =>
            new(slot, PhraseValueKind.Text, text, 0, null, tag);

        public static PhraseParam OfNumber(string slot, int number, string tag = null) =>
            new(slot, PhraseValueKind.Number, null, number, null, tag);

        public static PhraseParam OfKeys(string slot, IReadOnlyList<string> keys, string tag = null) =>
            new(slot, PhraseValueKind.KeyList, null, 0, keys, tag);
    }
}
