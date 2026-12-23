using System.Runtime.CompilerServices;

// Проверки данных (Editor-сборка) разбирают состав способности тем же контроллером, что и бой, — он internal
[assembly: InternalsVisibleTo("ru.vortex.battle.examples.abilitylogics.editor")]
