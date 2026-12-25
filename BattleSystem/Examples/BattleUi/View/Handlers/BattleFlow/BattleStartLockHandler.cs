using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.AI.Bus;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.BattleFlow
{
    /// <summary>
    /// Держатель замка ожидания боя (<see cref="AiBus.WaitLock"/>) для вёрстки: пока держит, в бою никто не действует —
    /// ни ИИ, ни игрок (например, туториал, интро-анимация, заставка).
    /// <list type="bullet">
    /// <item><see cref="Lock"/> / <see cref="Unlock"/> — бинд на UnityEvent'ы (начало и конец туториала, анимации).</item>
    /// <item><see cref="lockOnEnable"/> — включение объекта само берёт замок.</item>
    /// <item>Выключение объекта всегда отпускает замок — не утащить закрытый замок в следующий бой.</item>
    /// <item>Держит замок сам за себя: другие держатели (сборка поля, показ удара) на него не влияют. Повторный
    /// <see cref="Lock"/> ничего не меняет.</item>
    /// </list>
    /// Сам ход при этом начинается: замок останавливает действия в нём, а не расчёт
    /// </summary>
    public class BattleStartLockHandler : MonoBehaviour
    {
        [SerializeField, InfoBox("$GetInfo")]
        [Tooltip("Брать замок при включении объекта. Выключено — только по вызову Lock().")]
        private bool lockOnEnable;

        private void OnEnable()
        {
            if (lockOnEnable)
                Lock();
        }

        private void OnDisable() => Unlock();

        /// <summary>Взять замок: действия в бою ждут, пока он не отпущен</summary>
        public void Lock() => AiBus.WaitLock.Lock(this);

        /// <summary>Отпустить замок (не брал — ничего)</summary>
        public void Unlock() => AiBus.WaitLock.Unlock(this);

#if UNITY_EDITOR
        private string GetInfo() => lockOnEnable
            ? "Включение объекта берёт замок боя; отпускает Unlock() или выключение объекта. Пока держит — " +
              "ни ИИ, ни игрок не действуют."
            : "Замок берёт Lock(), отпускает Unlock() или выключение объекта (бинд на события туториала, анимации). " +
              "Пока держит — ни ИИ, ни игрок не действуют.";

        [ShowInInspector, ReadOnly, HideInEditorMode, LabelText("Держателей замка")]
        private int HoldersDebug => AiBus.WaitLock.Count;
#endif
    }
}
