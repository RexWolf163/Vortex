using System.Collections.Generic;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.System.Abstractions;

namespace Vortex.Core.SaveSystem
{
    public interface IDriver : ISystemDriver
    {
        /// <summary>
        /// Сохранить строки в сейв
        /// </summary>
        /// <param name="name">Название для сейва</param>
        /// <param name="guid"></param>
        /// <returns><c>false</c> — запись не удалась (подробности — в лог драйвера)</returns>
        public bool Save(string name, string guid);

        /// <summary>
        /// Загрузить сейв
        /// </summary>
        /// <param name="guid"></param>
        /// <returns><c>false</c> — сейв не прочитан (подробности — в лог драйвера)</returns>
        public bool Load(string guid);

        /// <summary>
        /// Удалить сейв по ID
        /// </summary>
        /// <param name="guid"></param>
        public void Remove(string guid);

        /// <summary>
        /// Передать линк на индекс
        /// </summary>
        public void SetIndexLink(Dictionary<string, Dictionary<string, string>> index);

        /// <summary>
        /// Возвращает все существующие сейвы. Словарь — копия: высвобождение сводок его не меняет.
        /// </summary>
        /// <param name="keysOnly"><c>true</c> — только ключи: сводки в словаре пустые, файлы сейвов не читаются</param>
        public Dictionary<string, SaveSummary> GetIndex(bool keysOnly = false);

        /// <summary>
        /// Прочитать сводку одного сейва; тело не читается. Прочитанная остаётся в памяти до
        /// <see cref="ReleaseSummaries"/>.
        /// </summary>
        /// <param name="guid"></param>
        /// <param name="summary"></param>
        /// <returns><c>false</c> — сейва нет или сводка не прочитана (подробности — в лог драйвера)</returns>
        public bool TryGetSummary(string guid, out SaveSummary summary);

        /// <summary>
        /// Отпустить прочитанные сводки; ключи сейвов остаются, сводка по запросу прочитается снова. Драйвер, у
        /// которого сводки читаются только на старте, ничего не делает.
        /// </summary>
        public void ReleaseSummaries();

        /// <summary>
        /// Возвращает номер-инкремент последнего сейва
        /// Индексация идет непрерывно
        /// </summary>
        /// <returns></returns>
        public int GetNumberLastSave();

        /// <summary>
        /// Начало цикла сохранения: драйвер заводит новую сводку с пустыми метаданными. Вызывается
        /// <c>SaveController</c> перед событием начала сохранения — метаданные прошлого цикла (в т.ч. неудачного)
        /// в новый не переносятся. Новая сводка, а не очистка старой: копия прошлой сводки в индексе сейвов
        /// ссылается на тот же список метаданных.
        /// Необязательно: драйвер без поддержки метаданных пишет сейвы как раньше.
        /// </summary>
        public void BeginSummary()
        {
        }

        /// <summary>
        /// Записать метаблок в сводку текущего цикла сохранения (<see cref="SaveSummary.Meta"/>). Действует от
        /// <see cref="BeginSummary"/> до <see cref="Save"/>; вне окна запись уйдёт в черновик и будет сброшена
        /// следующим циклом. Повторный ключ перезаписывает значение.
        /// Необязательно: драйвер без поддержки метаданных вызов игнорирует.
        /// </summary>
        /// <param name="key">Ключ метаблока</param>
        /// <param name="metadata">Значение</param>
        public void AddMeta(string key, string metadata)
        {
        }
    }
}