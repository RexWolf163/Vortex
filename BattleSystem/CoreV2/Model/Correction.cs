using System;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Коррекция накопителя, внесённая реакцией. Смысл величины задаёт тип: у аддитивной — сумма ×100, у
    /// мультипликативной — процент ×100, у отмены величины нет. Коэффициент ×100 (например, сила баффа) взвешивает
    /// величину при сведении — автор его не применяет сам, чтобы не было второго округления. Адресат — все метки
    /// накопителя или одна метка. Создаётся только фабриками. Не сохраняется.
    /// </summary>
    public readonly struct Correction
    {
        private Correction(CorrectionType type, int value, int coefficient, bool allTags, string tag,
            LogicAuthor author)
        {
            Type = type;
            Value = value;
            Coefficient = coefficient;
            AllTags = allTags;
            Tag = tag;
            Author = author;
        }

        /// <summary>Тип коррекции</summary>
        public CorrectionType Type { get; }

        /// <summary>Величина ×100: сумма (аддитивная), процент (мультипликативная), 0 (отмена)</summary>
        public int Value { get; }

        /// <summary>Коэффициент ×100, взвешивающий величину при сведении (100 = 1); у отмены — 100</summary>
        public int Coefficient { get; }

        /// <summary>Адресат — все метки накопителя</summary>
        public bool AllTags { get; }

        /// <summary>Метка-адресат; при <see cref="AllTags"/> — null</summary>
        public string Tag { get; }

        /// <summary>Автор коррекции</summary>
        public LogicAuthor Author { get; }

        /// <summary>Аддитивная коррекция одной метки</summary>
        /// <param name="amount">Сумма ×100</param>
        /// <param name="coefficient">Коэффициент ×100</param>
        /// <param name="tag">Метка-адресат</param>
        /// <param name="author">Автор</param>
        public static Correction Additive(int amount, int coefficient, string tag, LogicAuthor author) =>
            new(CorrectionType.Additive, amount, coefficient, false, RequireTag(tag), author);

        /// <summary>Аддитивная коррекция всех меток</summary>
        /// <param name="amount">Сумма ×100</param>
        /// <param name="coefficient">Коэффициент ×100</param>
        /// <param name="author">Автор</param>
        public static Correction AdditiveAll(int amount, int coefficient, LogicAuthor author) =>
            new(CorrectionType.Additive, amount, coefficient, true, null, author);

        /// <summary>Мультипликативная коррекция одной метки</summary>
        /// <param name="percent">Процент ×100</param>
        /// <param name="coefficient">Коэффициент ×100</param>
        /// <param name="tag">Метка-адресат</param>
        /// <param name="author">Автор</param>
        public static Correction Multiplicative(int percent, int coefficient, string tag, LogicAuthor author) =>
            new(CorrectionType.Multiplicative, percent, coefficient, false, RequireTag(tag), author);

        /// <summary>Мультипликативная коррекция всех меток</summary>
        /// <param name="percent">Процент ×100</param>
        /// <param name="coefficient">Коэффициент ×100</param>
        /// <param name="author">Автор</param>
        public static Correction MultiplicativeAll(int percent, int coefficient, LogicAuthor author) =>
            new(CorrectionType.Multiplicative, percent, coefficient, true, null, author);

        /// <summary>Отмена одной метки</summary>
        /// <param name="tag">Метка-адресат</param>
        /// <param name="author">Автор</param>
        public static Correction Cancel(string tag, LogicAuthor author) =>
            new(CorrectionType.Cancel, 0, FixedPoint.Scale, false, RequireTag(tag), author);

        /// <summary>Отмена всех меток</summary>
        /// <param name="author">Автор</param>
        public static Correction CancelAll(LogicAuthor author) =>
            new(CorrectionType.Cancel, 0, FixedPoint.Scale, true, null, author);

        private static string RequireTag(string tag) =>
            string.IsNullOrEmpty(tag) ? throw new ArgumentException("Метка-адресат не задана.", nameof(tag)) : tag;
    }
}
