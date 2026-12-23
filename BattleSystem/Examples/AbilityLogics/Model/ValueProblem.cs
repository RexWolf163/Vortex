namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Негодное значение в настройке логики: какое поле и чем плохо</summary>
    internal readonly struct ValueProblem
    {
        /// <summary>Расхождение по одному полю</summary>
        /// <param name="field">Имя сериализуемого поля</param>
        /// <param name="text">Чем плохо и что нужно, предложением</param>
        internal ValueProblem(string field, string text)
        {
            Field = field;
            Text = text;
        }

        /// <summary>Имя сериализуемого поля — по нему самопроверка находит строку инспектора</summary>
        internal string Field { get; }

        /// <summary>Чем плохо и что нужно</summary>
        internal string Text { get; }
    }
}
