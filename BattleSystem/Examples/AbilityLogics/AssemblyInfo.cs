using System.Runtime.CompilerServices;

// Проверки данных (Editor-сборка) разбирают состав способности тем же контроллером, что и бой, — он internal
[assembly: InternalsVisibleTo("ru.vortex.battle.examples.datatests")]
// Цена предметом — часть этого пакета в своей сборке: от инвентаря зависит только она
[assembly: InternalsVisibleTo("ru.vortex.battle.examples.abilitylogics.inventory")]
