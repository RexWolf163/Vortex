namespace Vortex.BattleSystem.ImpactRules.Model.Enums
{
    /// <summary>
    /// Вид параметра пешки: какие значения у параметра есть. Сохраняется в карте параметров наследника числом — имена и
    /// значения не менять, новые — только в конец.
    /// </summary>
    public enum ParameterKind
    {
        /// <summary>Обычный: чистое и игровое значения (атака)</summary>
        Ordinary = 0,

        /// <summary>Ограничитель ресурса: чистое и игровое значения (максимум HP)</summary>
        Limiter = 1,

        /// <summary>Ресурс: одно текущее значение, не выше игрового значения своего ограничителя (HP)</summary>
        Resource = 2
    }
}
