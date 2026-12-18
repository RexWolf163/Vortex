using System;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Сырой вклад в накопитель поля: абсолютное изменение первичного значения, отложенное до закрытия кадра.
    /// Поле-адресата держит сам накопитель. Не сохраняется.
    /// </summary>
    public readonly struct Contribution
    {
        /// <summary>
        /// Вклад
        /// </summary>
        /// <param name="amount">Величина ×100 со знаком</param>
        /// <param name="author">Автор; <see cref="LogicAuthor.None"/> — вклад владельца расчёта</param>
        /// <param name="tag">Метка вида воздействия — непрозрачная непустая строка автора («урон:огненный», «лечение»)</param>
        /// <param name="clean">Чистый: коррекции и отмена к вкладу не применяются, реакции его видят</param>
        /// <exception cref="ArgumentException">Пустая метка</exception>
        public Contribution(int amount, LogicAuthor author, string tag, bool clean)
        {
            if (string.IsNullOrEmpty(tag))
                throw new ArgumentException("Метка вклада не задана.", nameof(tag));
            Amount = amount;
            Author = author;
            Tag = tag;
            Clean = clean;
        }

        /// <summary>Величина ×100 со знаком</summary>
        public int Amount { get; }

        /// <summary>Автор; <see cref="LogicAuthor.None"/> — вклад владельца расчёта</summary>
        public LogicAuthor Author { get; }

        /// <summary>Метка вида воздействия; ядро её не толкует</summary>
        public string Tag { get; }

        /// <summary>Чистый вклад: коррекции и отмена к нему не применяются</summary>
        public bool Clean { get; }
    }
}
