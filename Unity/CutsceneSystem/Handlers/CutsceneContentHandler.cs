using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.AudioSystem.Controllers;
using Vortex.Core.AudioSystem.Model;
using Vortex.Unity.CutsceneSystem.Bus;
using Vortex.Unity.StateGraphSystem.Views;

namespace Vortex.Unity.CutsceneSystem.Handlers
{
    /// <summary>
    /// Хэндлер контента катсцены: источник автоперехода. Стоит на корне префаба контента рядом со
    /// <see cref="StateGraphView"/>, который показывает граф катсцены.
    ///
    /// Узел с автопереходом сообщает о своём конце вызовом <see cref="Next"/> — из состояния свитчера
    /// (<c>EventFire</c>) либо из профильного хэндлера (для Spine — <c>SpineCutsceneAutoNext</c>). В графе у
    /// такого узла переход «по Next».
    ///
    /// Держит звуки контента, отданные ему на учёт (<see cref="AddSound"/>): на <c>OnDisable</c> — закрытие
    /// показа и выгрузка контента — недоигравшие звуки останавливаются. Пауза звуков —
    /// <see cref="PauseSounds"/> / <see cref="UnpauseSounds"/>: сам хэндлер паузу игры не отслеживает, вызовы
    /// приходят из вёрстки контента
    /// </summary>
    public class CutsceneContentHandler : MonoBehaviour
    {
        [SerializeField, Tooltip("Показ графа катсцены. Не задан — берётся с этого же объекта.")]
        private StateGraphView view;

        /// <summary>
        /// Звуки контента на учёте. Доигравшие вычищаются при добавлении нового
        /// </summary>
        private readonly List<AudioSampleWrapper> _sounds = new();

        /// <summary>
        /// Звуки на паузе (<see cref="PauseSounds"/>): новый звук встаёт на паузу сразу при взятии на учёт
        /// </summary>
        private bool _paused;

        private void Awake()
        {
            if (view == null)
                view = GetComponent<StateGraphView>();
        }

        private void OnDisable()
        {
            _paused = false;
            //Копия: останов поднимает OnFinished, и его обработчик не должен застать список посреди обхода
            var sounds = _sounds.ToArray();
            _sounds.Clear();
            foreach (var sound in sounds)
                sound.Stop();
        }

        /// <summary>
        /// Автопереход: сообщить шине, что показанный узел доиграл. Если показ
        /// с этого узла уже ушёл (игрок успел нажать «дальше», контент догоняет), шина сигнал отбросит.
        ///
        /// Выключенный контент сигнала не подаёт: его показ закрыт, а отложенный вызов (твин, таймер) иначе
        /// попал бы в следующую катсцену
        /// </summary>
        public void Next()
        {
            if (this == null || !isActiveAndEnabled || view == null)
                return;

            var node = view.ShownNodeId;
            if (node != null)
                CutsceneBus.Next(node);
        }

        /// <summary>
        /// Запереть «дальше» на время узла с автопереходом: команда сценария дождётся автоперехода, прежде
        /// чем подать свою, — вводную анимацию не прервать, и при промотке «дальше» не уведёт граф с этого
        /// узла вместо следующего. Замок держится, пока его не отпустят все держатели
        /// (<see cref="Unlock"/>); источник автоперехода берёт его на включении
        /// </summary>
        /// <param name="holder">Держатель замка — сам источник автоперехода</param>
        public void Lock(Object holder) => CutsceneBus.Lock(holder);

        /// <summary>
        /// Отпустить замок «дальше»: источник автоперехода сработал либо выключен
        /// </summary>
        /// <param name="holder">Держатель замка</param>
        public void Unlock(Object holder) => CutsceneBus.Unlock(holder);

        /// <summary>
        /// Взять звук контента на учёт: он доиграет сам либо будет остановлен, когда контент выключится.
        /// Выключенный контент звук не берёт — останавливает сразу: иначе звук пережил бы свой показ
        /// </summary>
        /// <param name="sound">Управление звуком (<c>AudioController.*WithControl</c>); <c>null</c> — ничего</param>
        public void AddSound(AudioSampleWrapper sound)
        {
            if (sound == null || sound.State == PlaybackState.Finished)
                return;

            if (this == null || !isActiveAndEnabled)
            {
                sound.Stop();
                return;
            }

            _sounds.RemoveAll(item => item.State == PlaybackState.Finished);
            if (!_sounds.Contains(sound))
                _sounds.Add(sound);

            if (_paused)
                sound.Pause();
        }

        /// <summary>
        /// Поставить звуки на учёте на паузу — например, на паузе игры. Звук, взятый на учёт во время паузы,
        /// встаёт на неё сразу. Выключенный контент вызов игнорирует: его звуки уже остановлены
        /// </summary>
        public void PauseSounds()
        {
            if (this == null || !isActiveAndEnabled)
                return;

            _paused = true;
            foreach (var sound in _sounds.ToArray())
                sound.Pause();
        }

        /// <summary>
        /// Снять звуки на учёте с паузы: продолжают с места остановки
        /// </summary>
        public void UnpauseSounds()
        {
            if (this == null || !isActiveAndEnabled)
                return;

            _paused = false;
            foreach (var sound in _sounds.ToArray())
                if (sound.State == PlaybackState.Paused)
                    sound.Play();
        }
    }
}
