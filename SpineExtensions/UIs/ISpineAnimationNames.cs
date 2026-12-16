#if UNITY_EDITOR
namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Владелец шагов и веток цепочки Spine (<see cref="SpineSequenceStep"/>, <see cref="SpineSequenceBranch"/>) —
    /// источник имён анимаций скелета для выпадашек инспектора.
    /// </summary>
    internal interface ISpineAnimationNames
    {
        /// <summary>Имена анимаций скелета; данных нет — пустой массив.</summary>
        string[] GetListAnimations();
    }
}
#endif
