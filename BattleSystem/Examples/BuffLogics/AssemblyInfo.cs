using System.Runtime.CompilerServices;

// Проверки данных (Editor-сборка) спрашивают правила состава баффа у этого пакета, а контроллер правил — internal
[assembly: InternalsVisibleTo("ru.vortex.battle.examples.datatests")]
