namespace Vortex.NaniExtensions.Core
{
    /// <summary>
    /// Сброс Naninovel-стороны при загрузке сейва — один раз за загрузку, на переходе состояния Loading → Play: он
    /// строго раньше подписчиков <c>GameController.OnLoadGame</c> (восстановление квестов, координатор) и после
    /// готовности движка, поэтому не зависит от порядка подписки и не стирает выставленное восстановлением.
    /// </summary>
    /// <remarks>
    /// Новая игра тоже проходит Loading → Play: сброс выполнится и там, затем <c>OnNewGame</c> повторит его —
    /// безвредно.
    /// </remarks>
    public static partial class NaniWrapper
    {
        /// <summary>Загрузка ждёт сброса: ставится на переходе в Loading, снимается сбросом</summary>
        private static bool _loadResetPending;

        /// <summary>
        /// Сбросить плеер и состояние цепочки, если с перехода в Loading ещё не сбрасывали. Предусловие: движок
        /// готов (переход в Play).
        /// </summary>
        private static void EnsureLoadReset()
        {
            if (!_loadResetPending)
                return;
            // Флаг — до работы: исключение не повторит сброс поверх выставленного восстановлением
            _loadResetPending = false;
            EndSession();
            ResetChain();
            ScriptPlayer.Stop();
            // Чистый baseline плеера ТОЛЬКО на загрузке (не в общем ResetNani — там валилось на teardown-путях).
            // Dynamic-выгруженный скрипт корректно перезагрузится следующим Load — фикс «script not loaded»
            // на сценарии «проиграл → Нани выгрузила → загрузка сейва без рестарта движка». Паттерн Stop()+ResetService()
            // — как в GalleryController.StopCutscene.
            ScriptPlayer.ResetService();
            // ResetService стек возвратов @gosub не трогает — точка прошлой сессии попала бы в снимок позиции
            ScriptPlayer.GosubReturnSpots.Clear();
            ResetNani();
            ClearPlayingFlags();
        }
    }
}
