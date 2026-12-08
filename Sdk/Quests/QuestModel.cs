using System;
using Vortex.Sdk.Quests.Conditions;
using Vortex.Sdk.Quests.Diagnostics;
using Vortex.Core.DatabaseSystem.Model;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Sdk.Quests.QuestRewardLogics;
using Vortex.Sdk.Quests.QuestsLogics;

namespace Vortex.Sdk.Quests
{
    [Serializable, POCO]
    public class QuestModel : Record
    {
        public event Action OnStateUpdated;

        /// <summary>
        /// Читаемое имя квеста — копия <see cref="Record.Name"/> пресета с тем же GUID. Нужно только для чтения
        /// человеком: <c>Record.Name</c> помечен <c>[NotPOCO]</c>, поэтому в сейве и окне данных
        /// (<c>Tools/Vortex/SaveData/Game Index</c>) квест иначе виден одним GUID. Проставляется при сборке индекса
        /// (<c>QuestModels</c>) и восстанавливается контроллером на новой игре и загрузке; логика квестов на него
        /// не опирается.
        /// </summary>
        public string QuestName { get; internal set; }

        /// <summary>
        /// Состояние квеста. Меняется только через <see cref="SetState"/> — единую точку смены с причиной.
        /// </summary>
        public QuestState State { get; private set; }

        public QuestConditions[] StartConditions { get; private set; }

        /// <summary>
        /// Условия прерывания квеста. Свёртка: OR между группами (сработала любая — квест блокируется),
        /// AND внутри группы. Пустой массив ⇒ квест непрерываем. POCO-сериализуемо, как StartConditions.
        /// Инициализирован пустым: старые сейвы без этого поля дают пустой набор, а не null.
        /// </summary>
        public QuestConditions[] InterruptConditions { get; private set; } = Array.Empty<QuestConditions>();

        /// <summary>
        /// Условия для запуска квеста
        /// </summary>
        public QuestLogic[] Logics { get; private set; }

        /// <summary>
        /// Квест запускает автоматически если все условия запуска выполнены
        /// </summary>
        [NotPOCO]
        public bool Autorun { get; private set; }

        /// <summary>
        /// Квест не может закончиться как Failed. В этом случае его состояние вернется в Locked
        /// </summary>
        [NotPOCO]
        public bool UnFailable { get; internal set; }

        /// <summary>
        /// Обратимость блокировки. false (по умолчанию) — Blocked навсегда до Reset/новой игры.
        /// true — квест выходит из Blocked обратно в Locked, когда условия прерывания перестали
        /// выполняться, и заново проходит турникет старта. Из пресета, в сейв не пишется — как Autorun.
        /// </summary>
        [NotPOCO]
        public bool BlockRemovable { get; private set; }

        /// <summary>
        /// Приоритет квеста — копия значения пресета. Больше — раньше в проходах контроллера (восстановление и автозапуск
        /// при загрузке, проверка условий старта, проходы прерываний); при равенстве сохраняется порядок индекса.
        /// Отрицательные значения допустимы. Из пресета, в рантайме не меняется и в сейв не пишется — как Autorun.
        /// </summary>
        [NotPOCO]
        public int Priority { get; private set; }

        /// <summary>
        /// Прогрев: квест временно идёт раньше всех приоритетов в проходах контроллера. Только в памяти, в сейв не
        /// пишется. Ставят и снимают сеттеры контроллера. Снимается сам при <see cref="Reset"/> и при переходе в
        /// Reward/Completed/Failed/Blocked (<see cref="SetState"/>); возврат в Locked прогрев сохраняет.
        /// </summary>
        [NotPOCO]
        public bool IsWarm { get; internal set; }

        /// <summary>
        /// Точка старта ближайшего восстановления: номер логики, с которой продолжится квест «в процессе» при загрузке.
        /// −1 — не задана, восстановление обычное (после SavePoint). Задаётся сеттером контроллера в событии подготовки
        /// при загрузке, применяется один раз. Только в памяти, в сейв не пишется. Начальное −1 обязательно: запись
        /// создаётся из пресета через <c>new T()</c>, а 0 означал бы «с логики 0».
        /// </summary>
        [NotPOCO]
        public int RestoreFrom { get; internal set; } = -1;

        /// <summary>
        /// Сохраненный этап квеста
        /// Если при загрузке квест уже запущен, то нужно запустить его повторно с точки сохранения
        /// которая задается этим параметром 
        /// </summary>
        public byte Step { get; internal set; } = 0;

        /// <summary>
        /// Награды за выполнение квеста
        /// </summary>
        public QuestRewardLogic[] Rewards { get; internal set; }

        public override string GetDataForSave() => this.SerializeProperties();

        public override void LoadFromSaveData(string data) => this.CopyFrom(data.DeserializeProperties<QuestModel>());

        internal void CallOnUpdated() => OnStateUpdated?.Invoke();

        /// <summary>
        /// Единая точка смены состояния. Каждая фактическая смена пишется в журнал монитора квестов (только
        /// редактор, INV-D2); причина, номер логики и детали в билде не используются.
        /// Здесь же самосброс прогрева: в Reward/Completed/Failed/Blocked <see cref="IsWarm"/> снимается.
        /// </summary>
        internal void SetState(QuestState state, TransitionReason reason, int logicIndex = -1, string detail = null)
        {
            if (State != state)
                QuestDiagnostics.RecordTransition(this, State, state, reason, logicIndex, detail);
            State = state;

            // Прогрев в конечных состояниях и в Blocked смысла не имеет. Сброс по целевому состоянию, вне проверки
            // «состояние сменилось» — повторная запись того же состояния тоже снимает. Только собственное поле: без
            // вызовов, событий и записей журнала. Locked/Unset/Ready/InProgress прогрев не трогают.
            if (state == QuestState.Reward || state == QuestState.Completed || state == QuestState.Failed ||
                state == QuestState.Blocked)
                IsWarm = false;
        }

        /// <summary>
        /// Очистка подписок квестов
        /// Перевод в состояние Unset, стирание прогрева и точки старта восстановления
        /// </summary>
        public void Reset()
        {
            SetState(QuestState.Unset, TransitionReason.GameStateReset);
            Step = 0;
            // Unset не входит в самосброс SetState — стираем явно
            IsWarm = false;
            RestoreFrom = -1;
            foreach (var condition in StartConditions)
                condition.DisposeListeners();
            foreach (var condition in InterruptConditions)
                condition.DisposeListeners();

            // Logics останавливаются по токену
        }
    }
}