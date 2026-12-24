using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Хранитель сохранения: снимок набора черт пешки и восстановление набора на пешку. Открытый вход — фасады шины
    /// пакета; где и какие наборы сохранять, решает владелец сохранения.
    /// </summary>
    /// <remarks>
    /// Носители пешки, которые не черты пакета, в снимок не попадают; восстановление требует пустого набора целиком —
    /// при носителях других пакетов черты восстанавливают первыми (правило владельца сохранения).
    /// </remarks>
    internal static class TraitSaveController
    {
        /// <summary>
        /// Снимок черт пешки: только при пустой очереди ImpactWave (иначе ошибка в лог и null); проход по набору пешки в
        /// порядке подключения, призраки не попадают; значения — настоящие значения полей, и при поднятом признаке превью
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <returns>Новый список снимков; null — отказ</returns>
        internal static IReadOnlyList<TraitSnapshot> TakeSnapshot(BasePawn pawn)
        {
            if (pawn == null)
            {
                TraitsTools.Error("Снимок черт: пустая пешка.");
                return null;
            }

            if (ImpactWaveBus.IsBusy)
            {
                TraitsTools.Error($"Снимок черт пешки {pawn} во время расчёта.");
                return null;
            }

            var snapshots = new List<TraitSnapshot>();
            var carriers = pawn.Carriers;
            for (var i = 0; i < carriers.Count; i++)
            {
                var entry = carriers[i];
                if (entry.Carrier is TraitInstance trait && TraitSnapshot.IsSavable(entry.Status))
                    snapshots.Add(Snap(trait, entry.Status));
            }

            return snapshots;
        }

        /// <summary>
        /// Восстановление черт: отказ (ошибка в лог, false) — до любых изменений набора: расчёт идёт, поднят признак
        /// превью, набор пешки не пуст, снимки битые (список или элемент null, статус не «действует» и не «отключён», пустой или повторный id,
        /// значения отсутствуют — тихая ветка стартовых значений для них не применяется; все снимки проверяются до
        /// первого заполнения); иначе по порядку снимков — пресета нет в Database: черта пропущена с предупреждением; экземпляр с id из снимка,
        /// значения объявленных ключей — из снимка, лишние ключи — отброшены с предупреждением, недостающие — стартовые
        /// значения; заполнение основы сразу в сохранённом статусе — после того, как созданы все экземпляры (исключение
        /// битого описания уходит вызывающему до любых изменений набора). Исключение основы посреди заполнения уходит
        /// вызывающему (громкий отказ): основа убирает только запись, на которой упала, уже заполненные черты остаются —
        /// пешку восстановления выбросить (её создают заново для загрузки)
        /// </summary>
        /// <param name="pawn">Пешка без черт</param>
        /// <param name="snapshots">Снимки</param>
        /// <returns>false — отказ</returns>
        /// <exception cref="InvalidOperationException">
        /// Основа отказала в заполнении после всех проверок — нарушение её контракта; пешку восстановления выбросить
        /// </exception>
        internal static bool Restore(BasePawn pawn, IReadOnlyList<TraitSnapshot> snapshots)
        {
            if (pawn == null)
            {
                TraitsTools.Error("Восстановление черт: пустая пешка.");
                return false;
            }

            if (ImpactWaveBus.IsBusy)
            {
                TraitsTools.Error($"Восстановление черт пешки {pawn} во время расчёта.");
                return false;
            }

            if (ImpactWaveBus.IsPreview)
            {
                TraitsTools.Error($"Восстановление черт пешки {pawn} при поднятом признаке превью.");
                return false;
            }

            if (pawn.Carriers.Count > 0)
            {
                TraitsTools.Error($"Восстановление черт на пешку {pawn} с непустым набором носителей: порядок разошёлся " +
                                  "бы со снимком — пешку для загрузки создают заново.");
                return false;
            }

            if (!AreValid(pawn, snapshots))
                return false;

            // Сначала все экземпляры и их значения — исключение битого описания уходит до любых изменений набора.
            var definitions = DefinitionsById();
            var restored = new List<(TraitInstance Trait, CarrierStatus Status)>(snapshots.Count);
            for (var i = 0; i < snapshots.Count; i++)
            {
                var snapshot = snapshots[i];
                if (!definitions.TryGetValue(snapshot.PresetId ?? string.Empty, out var definition))
                {
                    TraitsTools.Warning($"Восстановление черт пешки {pawn}: описания «{snapshot.PresetId}» нет в Database " +
                                        $"— черта {snapshot.InstanceId} пропущена.");
                    continue;
                }

                var trait = TraitInstanceController.CreateRestored(definition, pawn, snapshot.InstanceId,
                    SelectValues(definition, snapshot.Values));
                WarnUnknownKeys(trait, snapshot.Values);
                restored.Add((trait, snapshot.Status));
            }

            foreach (var (trait, status) in restored)
            {
                if (!pawn.FillCarrier(trait, status))
                    throw new InvalidOperationException(
                        $"Основа отказала в заполнении черты {trait} пешки {pawn} после всех проверок: пешку " +
                        "восстановления выбросить.");
            }

            return true;
        }

        /// <summary>Снимок одной черты: настоящие значения полей на момент снимка</summary>
        private static TraitSnapshot Snap(TraitInstance trait, CarrierStatus status)
        {
            var fields = trait.Fields;
            var values = new Dictionary<string, long>(fields.Count, StringComparer.Ordinal);
            for (var i = 0; i < fields.Count; i++)
                values.Add(fields[i].Key, fields[i].Field.RealValue);
            return new TraitSnapshot(trait.PresetId, trait.Id, status, values);
        }

        /// <summary>Проверка всех снимков до первого заполнения; нарушение — ошибка в лог</summary>
        private static bool AreValid(BasePawn pawn, IReadOnlyList<TraitSnapshot> snapshots)
        {
            if (snapshots == null)
            {
                TraitsTools.Error($"Восстановление черт пешки {pawn}: нет списка снимков.");
                return false;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < snapshots.Count; i++)
            {
                var snapshot = snapshots[i];
                string problem = null;
                if (snapshot == null)
                    problem = "пустой снимок";
                else if (!TraitSnapshot.IsSavable(snapshot.Status))
                    problem = $"статус «{snapshot.Status}»";
                else if (string.IsNullOrEmpty(snapshot.InstanceId))
                    problem = "пустой id";
                else if (!ids.Add(snapshot.InstanceId))
                    problem = $"повторный id {snapshot.InstanceId}";
                else if (snapshot.Values == null)
                    problem = "значения отсутствуют";

                if (problem == null)
                    continue;

                TraitsTools.Error($"Восстановление черт пешки {pawn}: снимок {i} битый — {problem}.");
                return false;
            }

            return true;
        }

        /// <summary>Одна выборка Database на восстановление: описания черт по id пресета</summary>
        private static Dictionary<string, TraitDefinition> DefinitionsById()
        {
            var records = Database.GetRecords<TraitDefinition>();
            var result = new Dictionary<string, TraitDefinition>(records.Length, StringComparer.Ordinal);
            foreach (var record in records)
                result[record.GuidPreset] = record;
            return result;
        }

        /// <summary>
        /// Значения полей восстанавливаемой черты: объявленный ключ — из снимка, нет в снимке — стартовое значение
        /// объявления
        /// </summary>
        private static IReadOnlyDictionary<string, long> SelectValues(TraitDefinition definition,
            IReadOnlyDictionary<string, long> values)
        {
            var declarations = definition.FieldDeclarations;
            var result = new Dictionary<string, long>(declarations.Count, StringComparer.Ordinal);
            for (var i = 0; i < declarations.Count; i++)
            {
                var declaration = declarations[i];
                result[declaration.Key] =
                    values.TryGetValue(declaration.Key, out var value) ? value : declaration.StartValue;
            }

            return result;
        }

        /// <summary>Ключ снимка не из объявлений — предупреждение: его значение отброшено</summary>
        private static void WarnUnknownKeys(TraitInstance trait, IReadOnlyDictionary<string, long> values)
        {
            foreach (var pair in values)
            {
                if (trait.HasField(pair.Key))
                    continue;
                TraitsTools.Warning($"Восстановление черты {trait}: ключа «{pair.Key}» нет среди объявлений — значение " +
                                    "отброшено.");
            }
        }
    }
}
