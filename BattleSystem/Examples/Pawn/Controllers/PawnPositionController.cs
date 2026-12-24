using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Pawn.Model.Enums;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.Pawn.Controllers
{
    /// <summary>
    /// Боевое положение пешки: предикаты «мертва» и «заблокирована» — единственное место их вычисления — и пересчёт
    /// положения с событием смены.
    /// </summary>
    /// <remarks>
    /// Предикаты верны только для подготовленной пешки: до подготовки не наложены её черты; защиты у них нет —
    /// внутри кадров подготовки их зовут законно. Внутри волны решения принимаются по предикатам, а не по положению.
    /// Пересчёт отказывает для неготовой пешки и при занятом ImpactWave.
    /// <para>У каждого предиката два ответа: ожидаемый — по <c>Value</c>, при поднятом признаке превью это итог превью —
    /// и настоящий — по <c>RealValue</c>. Логики и правила боя спрашивают ожидаемый, положение считается по
    /// настоящему.</para>
    /// </remarks>
    public static class PawnPositionController
    {
        private const string RecalculationEntry = PawnTools.RecalculationEntry;

        /// <summary>Рабочий буфер сбора модификаторов блокировки; пуст вне вызова</summary>
        private static readonly List<Modifier> BlockedBuffer = new();

        /// <summary>
        /// «Мертва»: значение hp с накопителем текущего кадра не выше 0. Внутри кадра — ожидаемое значение, вне кадра —
        /// записанное; при поднятом признаке превью — итог превью.
        /// </summary>
        /// <param name="pawn">Подготовленная пешка</param>
        public static bool IsDead(this ExamplePawn pawn) =>
            pawn.GetParameter(ExampleParameterKeys.Hp).ValueInFrame() <= 0;

        /// <summary>
        /// «Мертва по-настоящему»: настоящее записанное значение hp не выше 0. Признак превью и накопитель кадра на ответ
        /// не влияют
        /// </summary>
        /// <param name="pawn">Подготовленная пешка</param>
        public static bool IsReallyDead(this ExamplePawn pawn) =>
            pawn.GetParameter(ExampleParameterKeys.Hp).Value.RealValue <= 0;

        /// <summary>
        /// «Заблокирована»: пешка не мертва и сбор модификаторов основы по ключу признака блокировки вернул хотя бы один
        /// модификатор. У мёртвой пешки сбор не вызывается.
        /// </summary>
        /// <remarks>
        /// Вызов из источника модификаторов запрещён основой: сбор не вкладывается. Исключения логик-источников уходят
        /// вызывающему.
        /// <para>Ответ — по действующим носителям. Наложение, снятие, отключение и включение блокировки меняют их после
        /// завершения своего корня: внутри этого корня ответ ещё прежний, без ошибки. Решение, которому нужна новая
        /// блокировка, принимают в продолжении корня или позже.</para>
        /// </remarks>
        /// <param name="pawn">Подготовленная пешка</param>
        /// <exception cref="InvalidOperationException">
        /// Сбор модификаторов отказал (источник нарушил контракт; ошибка уже в логе) — ответить «нет» значило бы выпустить
        /// заблокированную пешку
        /// </exception>
        public static bool IsBlocked(this ExamplePawn pawn) => !pawn.IsDead() && HasBlockModifiers(pawn);

        /// <summary>
        /// «Заблокирована по-настоящему»: пешка не мертва по-настоящему, и модификатор блокировки есть. Носители превью не
        /// меняет, поэтому от <see cref="IsBlocked"/> ответ отличает только смерть
        /// </summary>
        /// <remarks>
        /// Правила вызова — как у <see cref="IsBlocked"/>. Источник модификаторов, который сам смотрит на значения
        /// параметров, при поднятом признаке превью видит в них итог превью
        /// </remarks>
        /// <param name="pawn">Подготовленная пешка</param>
        /// <exception cref="InvalidOperationException">Сбор модификаторов отказал</exception>
        public static bool IsReallyBlocked(this ExamplePawn pawn) => !pawn.IsReallyDead() && HasBlockModifiers(pawn);

        /// <summary>
        /// Пересчитать положение по настоящим значениям: «мертва», иначе «заблокирована», иначе «активна». Изменилось —
        /// запись, затем событие смены. Первый пересчёт — установка из «не определено».
        /// </summary>
        /// <remarks>
        /// Вызывают Battle на простое ImpactWave (стадию пешки Battle опрашивает сам и зовёт пересчёт только для готовых)
        /// и подготовка при загрузке после стадии «готова». Пешка не «готова» или ImpactWave занят — отказ: ошибка в
        /// лог, положение не пишется, события нет. Исключения подписчиков события уходят вызывающему; положение к этому
        /// моменту уже записано. Подписчик, синхронно меняющий значения пешки, получит вложенный пересчёт раньше, чем
        /// остальные подписчики — прежнюю смену; так делать нельзя.
        /// </remarks>
        /// <param name="pawn">Готовая пешка</param>
        /// <exception cref="InvalidOperationException">Сбор модификаторов отказал</exception>
        public static void RecalculatePosition(this ExamplePawn pawn)
        {
            if (pawn.Lifecycle != PawnLifecycle.Ready)
            {
                PawnTools.Error(RecalculationEntry, pawn.Id, $"пешка в стадии «{pawn.Lifecycle}», а нужна «готова»");
                return;
            }

            if (ImpactWaveBus.IsBusy)
            {
                PawnTools.Error(RecalculationEntry, pawn.Id, "ImpactWave занят — положение пересчитывается на простое");
                return;
            }

            var position = pawn.IsReallyDead() ? PawnPosition.Dead
                : HasBlockModifiers(pawn) ? PawnPosition.Blocked
                : PawnPosition.Active;
            if (position == pawn.Position)
                return;

            var previous = pawn.Position;
            pawn.SetPosition(position);
            pawn.CallOnPositionChanged(previous);
        }

        /// <summary>Сбор модификаторов по ключу блокировки; отказ сбора — исключение</summary>
        private static bool HasBlockModifiers(ExamplePawn pawn)
        {
            BlockedBuffer.Clear();
            try
            {
                if (!ModifierController.CollectModifiers(pawn, ExampleModifierKeys.ActionBlocked, BlockedBuffer))
                    throw new InvalidOperationException(
                        $"Пешка {pawn.Id}: сбор модификаторов «{ExampleModifierKeys.ActionBlocked}» отказал — " +
                        "блокировка неизвестна.");
                return BlockedBuffer.Count > 0;
            }
            finally
            {
                BlockedBuffer.Clear();
            }
        }
    }
}
