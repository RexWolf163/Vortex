using System;
using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.Core.Extensions.LogicExtensions;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Операции жизненного цикла экземпляра баффа (ТЗ 1.2; И-Б1; отклонения О-30, О-49, О-55): создание при наложении
    /// (новый id, пустые метаданные, привязка к построенному описанию), связывание после загрузки, снимок, заливка
    /// состояния с признаком «изменено», запись «отключён», выдача состояния доступа логики к слоту.
    /// </summary>
    /// <remarks>
    /// Правил клапана и силы, «действует» группы и стэкинга здесь нет — это свои правила; правило клапана (в том числе
    /// «сила 0 — открыть») — в <see cref="BuffValveController"/>, создание экземпляра его вызывает. Публичная
    /// операция потребителя «отключить/включить бафф» — <see cref="BuffOwnerController.SetBuffDisabled"/> (контекст,
    /// «действует», отметка пересчёта). Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    internal static class BuffInstanceController
    {
        /// <summary>
        /// Создать экземпляр при наложении: новый id, пустые метаданные, привязка к построенному описанию; «действует»
        /// — нет (ставят правила «действует»); клапан — по правилу силы 0 (<see cref="BuffValveController"/>): при
        /// силе 0 открыт без автора (И-Б5), иначе закрыт
        /// </summary>
        /// <param name="built">Построенное описание</param>
        /// <param name="presetId">Id пресета</param>
        /// <param name="power">Сила ×100, не меньше 0</param>
        /// <param name="innate">Врождённый</param>
        /// <remarks>
        /// Id (<c>Crypto.GetNewGuid</c>) — только идентичность: в порядке, сортировке и сравнениях расчёта не
        /// участвует. Источник id — статический счётчик, не потокобезопасен (прогноз ИИ в другом потоке — шов).
        /// </remarks>
        /// <exception cref="ArgumentNullException">Построенное описание — null</exception>
        /// <exception cref="ArgumentException">Пустой id пресета</exception>
        /// <exception cref="ArgumentOutOfRangeException">Сила меньше 0</exception>
        internal static BuffInstance Create(BuiltBuffDefinition built, string presetId, int power, bool innate)
        {
            if (built == null)
                throw new ArgumentNullException(nameof(built));
            if (!HasPresetId(presetId))
                throw new ArgumentException("Id пресета не задан.", nameof(presetId));
            if (!IsValidPower(power))
                throw new ArgumentOutOfRangeException(nameof(power), power, "Сила баффа не может быть меньше 0.");
            var instance = new BuffInstance
            {
                Id = Crypto.GetNewGuid(),
                PresetId = presetId,
                Power = power,
                Innate = innate
            };
            instance.Metadata.BindEmpty(built.KeyNames);
            instance.BindBuilt(built);
            instance.OpenIfZeroPower();
            return instance;
        }

        /// <summary>Сила допустима: не меньше 0 (И-Б5). Исключение бросает вызывающий по своему контракту</summary>
        /// <param name="power">Сила ×100</param>
        internal static bool IsValidPower(int power) => power >= 0;

        /// <summary>Id пресета задан: не null и не пустой. Исключение бросает вызывающий по своему контракту</summary>
        /// <param name="presetId">Id пресета</param>
        internal static bool HasPresetId(string presetId) => !string.IsNullOrEmpty(presetId);

        /// <summary>
        /// Связать экземпляр с построенным описанием (после загрузки или из полусостояния): по шагам — привязка к
        /// другому описанию — исключение; метаданных нет — исключение (битое сохранение); метаданные не связаны —
        /// связывание по сырью, связаны с другой таблицей имён — исключение; привязка. Повтор на связанном — без
        /// эффекта
        /// </summary>
        /// <param name="instance">Экземпляр</param>
        /// <param name="built">Построенное описание его пресета</param>
        /// <exception cref="ArgumentNullException">Построенное описание — null</exception>
        /// <exception cref="InvalidOperationException">Привязан к другому описанию; битое сохранение (пустой id или id
        /// пресета, сила меньше 0, метаданных нет); метаданные связаны с другой таблицей имён; ошибки связывания
        /// метаданных</exception>
        internal static void Bind(this BuffInstance instance, BuiltBuffDefinition built)
        {
            if (built == null)
                throw new ArgumentNullException(nameof(built));
            if (instance.Built != null && !ReferenceEquals(instance.Built, built))
                throw new InvalidOperationException(
                    $"Экземпляр баффа «{instance.Id}» уже привязан к другому описанию.");
            var metadata = instance.Metadata;
            if (string.IsNullOrEmpty(instance.Id) || !HasPresetId(instance.PresetId) || !IsValidPower(instance.Power) ||
                metadata == null)
                throw new InvalidOperationException(
                    $"Битое сохранение экземпляра баффа «{instance.Id}» (пресет «{instance.PresetId}», " +
                    $"сила {instance.Power}, метаданные {(metadata == null ? "отсутствуют" : "есть")}).");
            if (!metadata.IsBound)
                metadata.BindFromRaw(built.KeyNames, instance.Id);
            else if (!ReferenceEquals(metadata.KeyNames, built.KeyNames))
                throw new InvalidOperationException(
                    $"Метаданные экземпляра баффа «{instance.Id}» связаны с другим описанием.");
            instance.BindBuilt(built);
        }

        /// <summary>
        /// Снимок экземпляра для нейтральной копии: id, пресет, сила, «врождённый», «отключён», «действует»,
        /// метаданные новым массивом, общая привязка к построенному; клапан в копии закрыт всегда (не копируется:
        /// снимок делается вне вызова, а экземпляр с силой 0 снимается в конце того же вызова)
        /// </summary>
        /// <param name="instance">Экземпляр</param>
        /// <exception cref="InvalidOperationException">Экземпляр не связан (О-49)</exception>
        internal static BuffInstance Snapshot(this BuffInstance instance)
        {
            var built = RequireBound(instance);
            var copy = new BuffInstance
            {
                Id = instance.Id,
                PresetId = instance.PresetId,
                Power = instance.Power,
                Innate = instance.Innate,
                Disabled = instance.Disabled,
                Metadata = instance.Metadata.Snapshot(built.KeyNames)
            };
            copy.SetActive(instance.IsActive);
            copy.BindBuilt(built);
            return copy;
        }

        /// <summary>
        /// Залить состояние экземпляра-источника в экземпляр-приёмник на месте: сила, «врождённый», «отключён»,
        /// «действует», значения метаданных. Клапан не переносится (вне вызова он закрыт)
        /// </summary>
        /// <param name="target">Приёмник (показанный экземпляр)</param>
        /// <param name="source">Источник (экземпляр нейтральной копии)</param>
        /// <returns>Хотя бы одно значение изменилось</returns>
        /// <exception cref="InvalidOperationException">Id или id пресета различны; экземпляры не связаны с одним
        /// описанием</exception>
        internal static bool CopyStateFrom(this BuffInstance target, BuffInstance source)
        {
            if (!string.Equals(target.Id, source.Id, StringComparison.Ordinal) ||
                !string.Equals(target.PresetId, source.PresetId, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"Заливка экземпляра «{target.Id}» из «{source.Id}»: id или пресет различны.");
            var changed = target.Metadata.CopyValues(source.Metadata);
            if (target.Power != source.Power)
            {
                target.Power = source.Power;
                changed = true;
            }

            if (target.Innate != source.Innate)
            {
                target.Innate = source.Innate;
                changed = true;
            }

            if (target.Disabled != source.Disabled)
            {
                target.Disabled = source.Disabled;
                changed = true;
            }

            if (target.IsActive != source.IsActive)
            {
                target.SetActive(source.IsActive);
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// Записать «отключён». Отметку пересчёта и «действует» группы ведёт вызывающий (итерация 8)
        /// </summary>
        /// <param name="instance">Экземпляр</param>
        /// <param name="disabled">Отключён</param>
        internal static void SetDisabled(this BuffInstance instance, bool disabled) => instance.Disabled = disabled;

        /// <summary>
        /// Состояние доступа логики слота к экземпляру на время вызова: карты своих и чужих ключей по позиции слота
        /// </summary>
        /// <param name="instance">Экземпляр</param>
        /// <param name="slotPosition">Позиция слота: основной список — <c>0..Logics.Count-1</c>, «вне боя» —
        /// <c>Logics.Count</c></param>
        /// <exception cref="InvalidOperationException">Экземпляр не связан (О-49)</exception>
        /// <exception cref="ArgumentOutOfRangeException">Позиция вне построенных карт</exception>
        internal static BuffLogicState StateFor(this BuffInstance instance, int slotPosition)
        {
            var built = RequireBound(instance);
            if (slotPosition < 0 || slotPosition >= built.OwnKeyMaps.Length)
                throw new ArgumentOutOfRangeException(nameof(slotPosition), slotPosition,
                    "Позиция слота вне построенного описания.");
            return new BuffLogicState(instance, built.OwnKeyMaps[slotPosition], built.ForeignKeyMaps[slotPosition]);
        }

        /// <summary>
        /// Экземпляр связан (<see cref="BuffInstance.IsBound"/>) — единая проверка «связан» для правил баффов
        /// </summary>
        /// <param name="instance">Экземпляр</param>
        /// <returns>Построенное описание экземпляра</returns>
        /// <exception cref="InvalidOperationException">Экземпляр не связан (О-49)</exception>
        internal static BuiltBuffDefinition RequireBound(BuffInstance instance)
        {
            if (!instance.IsBound)
                throw new InvalidOperationException(
                    $"Экземпляр баффа «{instance.Id}» (пресет «{instance.PresetId}») не связан с описанием (О-49).");
            return instance.Built;
        }
    }
}
