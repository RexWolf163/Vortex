using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Наблюдатель — служебная пешка боя, источник обезличенных волн: корни систем боя, не связанные с конкретной
    /// пешкой. Параметров и счётчиков нет; носители — от зарегистрированных поставщиков. Не боец: вне основного
    /// индекса, сторон, исхода, изгнания, пересчёта положения, снимка и переноса. Один на бой.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Обезличенность видна логикам через маркер <see cref="IImpersonalSource"/>.</item>
    /// <item>Наблюдатель в списке доступных пешек, а основа ставит каждый корень на весь этот список: он участник
    /// каждого кадра каждой волны, и реакции его носителей срабатывают в каждом кадре, в том числе при ударе пешки по
    /// пешке. Капсулы его носителей работают только в его собственных корнях — по их фактическим целям.</item>
    /// <item>На шине боя пешка не открыта: корни от неё ставит операция шины, носители приходят от зарегистрированных
    /// поставщиков. Логикам она видна источником и участником кадра, а команды основы публичны: логика не вызывает над
    /// Наблюдателем команд основы — это контракт потребителей, бой его не проверяет.</item>
    /// </list>
    /// </remarks>
    internal sealed class ObserverPawn : BasePawn, IImpersonalSource
    {
        private static readonly ParameterDefinition[] NoParameters = new ParameterDefinition[0];
        private static readonly string[] NoCounters = new string[0];

        /// <summary>Пустая пешка: без параметров и счётчиков, без носителей</summary>
        internal ObserverPawn()
            : base(NoParameters, NoCounters)
        {
        }

        /// <inheritdoc />
        public override string ToString() => "Наблюдатель";
    }
}
