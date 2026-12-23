using System;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Вклад в игровое значение параметра: тип, величина (×100; у мультипликативного — процент ×100, 20 % = 2000), ключ
    /// параметра-адресата и автор — источник модификаторов. Порядка сведения и силы баффа здесь нет.
    /// </summary>
    public readonly struct Modifier
    {
        /// <summary>Модификатор</summary>
        /// <param name="type">Тип</param>
        /// <param name="value">Величина ×100</param>
        /// <param name="parameterKey">Ключ параметра-адресата</param>
        /// <param name="author">Источник модификаторов</param>
        /// <exception cref="ArgumentException">Пустой ключ параметра</exception>
        /// <exception cref="ArgumentNullException">Нет автора</exception>
        public Modifier(ModifierType type, long value, string parameterKey, IModifierSource author)
        {
            if (string.IsNullOrEmpty(parameterKey))
                throw new ArgumentException("Ключ параметра модификатора не задан.", nameof(parameterKey));
            Type = type;
            Value = value;
            ParameterKey = parameterKey;
            Author = author ?? throw new ArgumentNullException(nameof(author));
        }

        /// <summary>Тип</summary>
        public ModifierType Type { get; }

        /// <summary>Величина ×100</summary>
        public long Value { get; }

        /// <summary>Ключ параметра-адресата</summary>
        public string ParameterKey { get; }

        /// <summary>Источник модификаторов</summary>
        public IModifierSource Author { get; }
    }
}
