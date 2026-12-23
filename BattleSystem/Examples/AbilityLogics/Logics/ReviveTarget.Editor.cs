#if UNITY_EDITOR
namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть воскрешения: предупреждение о виде цели без павших. Данные не меняет.</summary>
    public sealed partial class ReviveTarget
    {
        /// <summary>Вид цели павших не отдаёт</summary>
        private protected override string GetTargetKindWarning() =>
            TargetKind.AllowsDead
                ? null
                : $"Вид цели {TargetKind.GetType().Name} не берёт павших: поднимется только цель, павшая уже во время " +
                  "применения. Если задумано именно так, оставьте.";
    }
}
#endif
