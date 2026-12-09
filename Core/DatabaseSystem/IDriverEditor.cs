using System;

namespace Vortex.Core.DatabaseSystem
{
    public interface IDriverEditor
    {
        /// <summary>
        /// Возвращает пресет по GUID
        /// ВНИМАНИЕ! Применять только в редакторе!
        /// </summary>
        /// <param name="guid"></param>
        /// <returns></returns>
        public Object GetPresetForRecord(string guid);

        /// <summary>
        /// Перезаполнить базу данных из пресетов
        /// ВНИМАНИЕ! Применять только в редакторе!
        /// </summary>
        public void ReloadDatabase();

        /// <summary>
        /// Состав базы в редакторе мог измениться так, что общие события проекта этого не покажут (например, запись
        /// Addressables добавлена или перемечена, а на диск ещё не сохранена): потребителям, кэширующим содержимое
        /// базы, — перечитать её. Поднимает драйвер; сама база при этом не перезагружается.
        /// ВНИМАНИЕ! Только в редакторе!
        /// </summary>
        public event Action OnEditorDatabaseChanged;
    }
}