namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Зарезервированные ключи видов обращения основы. Вид обращения — открытый строковый ключ: потребители добавляют
    /// свои виды в каталог видов настроек основы, основа сравнивает виды только на равенство, порядково (Ordinal).
    /// Значения сохраняются в пресетах — не менять.
    /// </summary>
    public static class CallKinds
    {
        /// <summary>
        /// Наложение: призрак — исполнитель; +1 к «наложено баффов» в счётчиках действия и запись «переход исполнен» в
        /// журнал кадра
        /// </summary>
        public const string Apply = "base.apply";

        /// <summary>Эффекты наложения: дочерний кадр после неотменённого наложения</summary>
        public const string ApplyEffects = "base.apply.effects";

        /// <summary>
        /// Снятие: уходящий — исполнитель; +1 к «снято баффов» в счётчиках действия и запись «переход исполнен» в журнал
        /// кадра
        /// </summary>
        public const string Remove = "base.remove";

        /// <summary>Эффекты снятия: дочерний кадр после неотменённого снятия</summary>
        public const string RemoveEffects = "base.remove.effects";

        /// <summary>Отключение действующего носителя: его логики снимают свой вклад</summary>
        public const string Disable = "base.disable";

        /// <summary>Включение отключённого носителя: его логики возвращают свой вклад</summary>
        public const string Enable = "base.enable";

        /// <summary>Подготовка пешки: корень на себя с логикой-болванкой основы, значений не пишет</summary>
        public const string Init = "base.init";

        /// <summary>Реакция: вид в подписи реакций носителя — одна подпись на все его реакции</summary>
        public const string Reaction = "base.reaction";

        /// <summary>Виды резерва, которые основа ставит корнем — своими командами</summary>
        public static readonly System.Collections.Generic.IReadOnlyList<string> RootKinds =
            System.Array.AsReadOnly(new[] { Apply, Remove, Disable, Enable, Init });

        /// <summary>Виды резерва, которые основа ставит дочерним кадром — реакцией эффектов</summary>
        public static readonly System.Collections.Generic.IReadOnlyList<string> FrameKinds =
            System.Array.AsReadOnly(new[] { ApplyEffects, RemoveEffects });

        /// <summary>
        /// Резерв основы: виды корня, виды кадра и вид подписи реакций — их ставит только сама основа; потребители их
        /// не ставят. Объявлен после видов корня и кадра: статические поля инициализируются в порядке текста
        /// </summary>
        public static readonly System.Collections.Generic.IReadOnlyList<string> Reserved = BuildReserved();

        /// <summary>Вид входит в резерв основы (порядковое сравнение)</summary>
        /// <param name="callKind">Вид обращения</param>
        public static bool IsReserved(string callKind) => Contains(Reserved, callKind);

        /// <summary>Вид — корень основы (порядковое сравнение)</summary>
        /// <param name="callKind">Вид обращения</param>
        public static bool IsBaseRootKind(string callKind) => Contains(RootKinds, callKind);

        /// <summary>Вид — дочерний кадр основы (порядковое сравнение)</summary>
        /// <param name="callKind">Вид обращения</param>
        public static bool IsBaseFrameKind(string callKind) => Contains(FrameKinds, callKind);

        private static System.Collections.Generic.IReadOnlyList<string> BuildReserved()
        {
            var kinds = new System.Collections.Generic.List<string>(RootKinds);
            kinds.AddRange(FrameKinds);
            kinds.Add(Reaction);
            return kinds.AsReadOnly();
        }

        private static bool Contains(System.Collections.Generic.IReadOnlyList<string> kinds, string callKind)
        {
            foreach (var kind in kinds)
                if (string.Equals(kind, callKind, System.StringComparison.Ordinal))
                    return true;
            return false;
        }
    }
}
