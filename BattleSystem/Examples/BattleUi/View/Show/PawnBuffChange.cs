namespace Vortex.BattleSystem.Examples.BattleUi.View.Show
{
    /// <summary>Что случилось с баффом пешки</summary>
    public enum PawnBuffChangeKind
    {
        /// <summary>Лёг на пешку, в том числе вместо такого же</summary>
        Applied,

        /// <summary>Не лёг: на пешке уже есть такой же сильнее, или наложение запрещено</summary>
        Rejected,

        /// <summary>Снят способностью</summary>
        Dispelled,

        /// <summary>Кончился срок</summary>
        Expired
    }

    /// <summary>
    /// Изменение с баффом пешки — для журнала боя. Замена баффа таким же и пропажа баффов вместе с погибшим изменениями
    /// не считаются. О баффе, который не сработал по шансу, расчёт не сообщает
    /// </summary>
    public readonly struct PawnBuffChange
    {
        /// <summary>Бафф — guid его записи</summary>
        public string BuffId { get; }

        /// <summary>Что случилось</summary>
        public PawnBuffChangeKind Kind { get; }

        internal PawnBuffChange(string buffId, PawnBuffChangeKind kind)
        {
            BuffId = buffId;
            Kind = kind;
        }
    }
}
