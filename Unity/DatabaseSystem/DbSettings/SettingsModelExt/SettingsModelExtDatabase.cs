namespace Vortex.Core.SettingsSystem.Model
{
    public partial class SettingsModel
    {
        /// <summary>
        /// Лейблы ассетов относящихся к БД
        /// </summary>
        public string[] DatabaseLabels { get; private set; }

        /// <summary>
        /// GUID группы Addressables для записей БД (только редактор: правило пресета базы, пометка и перенос записей);
        /// не задана — пусто
        /// </summary>
        public string DatabaseGroup { get; private set; }
    }
}
