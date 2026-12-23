using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Pawn.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.Traits.Bus;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.Pawn.Controllers
{
    /// <summary>
    /// Операции появления пешки в бою: создание и подготовка — при рождении и при загрузке. Пишут стадию жизни;
    /// значения проверяют правила значений пакета. Каждая операция — только при свободном ImpactWave.
    /// </summary>
    /// <remarks>
    /// Порядок в каждой операции: занятость ImpactWave, стадия, вход, затем записи. Отказ проверки — ошибка в лог с
    /// именем пешки и результат «нет» без частичных изменений; отказ основы посреди подготовки при рождении оставляет
    /// уже поставленные наложения — такую пешку выбрасывают. Исключения основы (подготовка основы, наложение,
    /// восстановление черт) не перехватываются и уходят вызывающему. Между созданием и подготовкой Battle регистрирует
    /// пешку в ростере. Подготовка не вызывается из оповещения ImpactWave о простое: подготовка основы там
    /// отклоняется. Имена операций не совпадают с командами основы: расширение на пешке образца перекрыло бы команду
    /// основы.
    /// </remarks>
    public static class PawnCreationController
    {
        private const string BirthEntry = PawnTools.BirthEntry;
        private const string LoadEntry = PawnTools.LoadEntry;

        /// <summary>
        /// Создание при рождении — создать пешку без черт из данных персонажа. Проверяет вход правилами значений,
        /// затем разрешает GUID черт в описания (одна выборка Database), собирает свой набор расширений и создаёт пешку
        /// со стартовыми значениями (чистая база и игровое — из входа; у ресурсов — из входа; значения в моменте — 0);
        /// стадия — «создана».
        /// </summary>
        /// <param name="data">Вход рождения</param>
        /// <param name="extensions">
        /// Список расширений: задаёт состав, экземпляры пешка получает свои; без расширений — пустой список, null — отказ.
        /// Расширение без списка волновых счётчиков — тоже отказ
        /// </param>
        /// <param name="traits">
        /// Описания черт в порядке входа (повторы сохраняются) — вход подготовки этой же пешки
        /// (<see cref="PrepareBirth"/>); Battle передаёт список без изменений. При отказе — null
        /// </param>
        /// <returns>Пешка; null — отказ (ошибка в лог), ничего не создано</returns>
        public static ExamplePawn CreateFromBirth(PawnBirthData data, IReadOnlyList<IPawnExtension> extensions,
            out IReadOnlyList<TraitDefinition> traits)
        {
            traits = null;
            if (ImpactWaveBus.IsBusy)
                return Fail(BirthEntry, data?.Core.Id, "ImpactWave занят");
            if (!PawnValueRules.CheckBirth(data))
                return null;
            if (!TryResolveTraits(data.Core.Id, data.Traits, out var resolved))
                return null;
            if (!PawnExtensionRules.TryCreate(BirthEntry, data.Core.Id, extensions, out var own))
                return null;
            if (!PawnExtensionRules.TryCollectCounters(BirthEntry, data.Core.Id, own, out var counters))
                return null;

            var pawn = new ExamplePawn(data.Core.Id, PawnValueRules.ClassKeyOrNull(data.Core.ClassKey), own, counters,
                data.Core.Values, data.Core.Values);
            traits = resolved;
            return pawn;
        }

        /// <summary>
        /// Подготовка при рождении — первый расчёт с пешкой (подготовка основы), затем по порядку наложить
        /// черты; стадия — «готова» сразу после постановки наложений. Наложения досчитываются в очереди ImpactWave;
        /// положение пересчитывает Battle на простое.
        /// </summary>
        /// <remarks>
        /// Только из стадии «создана» и только пешке без носителей. Предусловия (гарантирует Battle): пешка рождения в
        /// ростере, фаза ростера — «рождение», до подготовки чужих наложений на пешку не было, описания черт — из
        /// создания этой же пешки. Отказ подготовки основы или наложения — отказ операции: уже поставленные корни
        /// досчитываются, пешку выбрасывают. Повтор после отказа, оставившего носители, — отказ; отказ без следа
        /// (подготовка основы, первая черта, все наложения отклонены) неотличим от первого вызова — операция проходит
        /// целиком без задвоения.
        /// </remarks>
        /// <param name="pawn">Пешка, созданная <see cref="CreateFromBirth"/></param>
        /// <param name="traits">Описания черт, выданные созданием этой же пешки; null — отказ</param>
        /// <returns>true — пешка готова; false — отказ (ошибка в лог)</returns>
        /// <exception cref="InvalidOperationException">ImpactWave не готов (подготовка основы)</exception>
        /// <exception cref="Exception">Исключение логики синхронного корня подготовки или наложения — вызывающему</exception>
        public static bool PrepareBirth(this ExamplePawn pawn, IReadOnlyList<TraitDefinition> traits)
        {
            if (ImpactWaveBus.IsBusy)
                return Refuse(BirthEntry, pawn.Id, "подготовка при занятом ImpactWave");
            if (pawn.Lifecycle != PawnLifecycle.Created)
                return Refuse(BirthEntry, pawn.Id, $"подготовка из стадии «{pawn.Lifecycle}» — повтор");
            if (traits == null)
                return Refuse(BirthEntry, pawn.Id, "нет списка описаний черт из создания");
            if (pawn.Carriers.Count > 0)
                return Refuse(BirthEntry, pawn.Id,
                    "у пешки уже есть носители — повтор подготовки после отказа или наложение до подготовки");
            if (!PawnCommandController.Init(pawn))
                return Refuse(BirthEntry, pawn.Id, "подготовка основы отказала");

            for (var i = 0; i < traits.Count; i++)
            {
                if (TraitCommandController.AttachTrait(pawn, traits[i]) == null)
                    return Refuse(BirthEntry, pawn.Id,
                        $"наложение черты {i} («{traits[i]?.GuidPreset}») отказало");
            }

            pawn.SetLifecycle(PawnLifecycle.Ready);
            return true;
        }

        /// <summary>
        /// Создание при загрузке — создать пешку из сохранённого состояния: проверка правилами значений, стартовые
        /// значения (чистое и игровое — из входа; значения в моменте — 0), расширения — копии сохранённых, все черты сразу
        /// в сохранённом виде через восстановление Traits; стадия — «создана».
        /// </summary>
        /// <param name="data">Сохранённое состояние</param>
        /// <param name="extensions">
        /// Список расширений — состав, с которым сверяется сохранение: лишняя модель пропускается с предупреждением,
        /// недостающая — отказ; без расширений — пустой список, null — отказ. Расширение без списка волновых счётчиков —
        /// тоже отказ
        /// </param>
        /// <returns>Пешка; null — отказ (ошибка в лог), пешка не возвращается</returns>
        /// <exception cref="Exception">Исключение восстановления черт уходит вызывающему; пешку выбрасывают</exception>
        public static ExamplePawn CreateFromSave(PawnSaveData data, IReadOnlyList<IPawnExtension> extensions)
        {
            if (ImpactWaveBus.IsBusy)
                return Fail(LoadEntry, data?.Core?.Id, "ImpactWave занят");
            if (!PawnValueRules.CheckLoad(data))
                return null;
            if (!PawnExtensionRules.TryRestore(LoadEntry, data.Core.Id, extensions, data.Extensions, out var own))
                return null;
            if (!PawnExtensionRules.TryCollectCounters(LoadEntry, data.Core.Id, own, out var counters))
                return null;

            var pawn = new ExamplePawn(data.Core.Id, PawnValueRules.ClassKeyOrNull(data.Core.ClassKey), own, counters,
                data.Core.Values, data.PureValues);
            if (!TraitsBus.Restore(pawn, data.Traits))
                return Fail(LoadEntry, pawn.Id, "восстановление черт отказало");
            return pawn;
        }

        /// <summary>
        /// Подготовка при загрузке — первый расчёт с пешкой (подготовка основы); стадия — «готова»; затем
        /// положение пересчитывается сразу.
        /// </summary>
        /// <remarks>
        /// Только из стадии «создана»; повтор — отказ. Предусловия (гарантирует Battle): пешка загрузки в ростере,
        /// операция вызвана не из оповещения о простое и подписчики этого оповещения корней не ставят. Исключение
        /// после записи стадии (сбор модификаторов при пересчёте или подписчик смены положения) уходит вызывающему: стадия уже
        /// «готова», положение «не определено» (сбор) или записано (подписчик); повтор — отказ; пешку выбрасывают. Если
        /// после подготовки основы ImpactWave занят (предусловие нарушено), пересчёт отказывает с ошибкой в лог,
        /// операция возвращает true, положение остаётся «не определено» до пересчёта Battle на простое.
        /// </remarks>
        /// <param name="pawn">Пешка, созданная <see cref="CreateFromSave"/></param>
        /// <returns>true — пешка готова; false — отказ (ошибка в лог)</returns>
        /// <exception cref="InvalidOperationException">
        /// ImpactWave не готов (подготовка основы); сбор модификаторов при пересчёте положения отказал
        /// </exception>
        /// <exception cref="Exception">
        /// Исключение логики синхронного корня подготовки или подписчика смены положения — вызывающему
        /// </exception>
        public static bool PrepareLoad(this ExamplePawn pawn)
        {
            if (ImpactWaveBus.IsBusy)
                return Refuse(LoadEntry, pawn.Id, "подготовка при занятом ImpactWave");
            if (pawn.Lifecycle != PawnLifecycle.Created)
                return Refuse(LoadEntry, pawn.Id, $"подготовка из стадии «{pawn.Lifecycle}» — повтор");
            if (!PawnCommandController.Init(pawn))
                return Refuse(LoadEntry, pawn.Id, "подготовка основы отказала");

            pawn.SetLifecycle(PawnLifecycle.Ready);
            pawn.RecalculatePosition();
            return true;
        }

        /// <summary>
        /// Разрешить GUID черт рождения в описания по порядку входа: одна выборка Database; каждый отсутствующий —
        /// ошибка в лог, затем отказ
        /// </summary>
        private static bool TryResolveTraits(string id, IReadOnlyList<string> guids,
            out IReadOnlyList<TraitDefinition> definitions)
        {
            definitions = null;
            var resolved = new TraitDefinition[guids.Count];
            if (guids.Count > 0)
            {
                var byId = DefinitionsById();
                var valid = true;
                for (var i = 0; i < guids.Count; i++)
                {
                    if (byId.TryGetValue(guids[i] ?? string.Empty, out var definition))
                        resolved[i] = definition;
                    else
                        valid = Refuse(BirthEntry, id, $"черта {i}: нет описания с GUID «{guids[i]}» в Database");
                }

                if (!valid)
                    return false;
            }

            definitions = Array.AsReadOnly(resolved);
            return true;
        }

        /// <summary>Одна выборка Database на рождение: описания черт по id пресета</summary>
        private static Dictionary<string, TraitDefinition> DefinitionsById()
        {
            var records = Database.GetRecords<TraitDefinition>();
            var result = new Dictionary<string, TraitDefinition>(records.Length, StringComparer.Ordinal);
            foreach (var record in records)
                result[record.GuidPreset] = record;
            return result;
        }

        private static ExamplePawn Fail(string entry, string id, string problem)
        {
            Refuse(entry, id, problem);
            return null;
        }

        private static bool Refuse(string entry, string id, string problem)
        {
            PawnTools.Error(entry, id, problem);
            return false;
        }
    }
}
