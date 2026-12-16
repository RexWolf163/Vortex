using Vortex.Sdk.Choreography.Model;

namespace Vortex.Sdk.Choreography.Controllers
{
    /// <summary>
    /// Точка записи данных хореографии: ключ владельца, фабрики прогона и канала времени,
    /// запись позиции и закрытие прогона, захват и отпуск готовности, запись и очистка времени канала.
    /// </summary>
    /// <remarks>
    /// Состояния, кроме ключа, нет; расчётов (максимум двух сеттеров, поиск команды), логов и проверок аргументов нет —
    /// это забота вызывающего. Канал защищён ключом; прогон — только видимостью модели (<c>MultiLock</c> ключа не имеет).
    /// Ключ один на все хореографы. Оповещения подписчиков рассылаются из этих сеттеров — свойства моделей немые.
    /// </remarks>
    internal static partial class ChoreographyController
    {
        /// <summary>Ключ владельца реактивов хореографии.</summary>
        private static readonly object Key = new();

        /// <summary>
        /// Создаёт прогон. Запирать нечего (индексы — простые поля, замок ключа не имеет): фабрика — единая точка создания.
        /// Вызывается один раз за жизнь хореографа, не на каждую команду.
        /// </summary>
        internal static ChoreographyRun CreateRun() => new();

        /// <summary>
        /// Создаёт канал времени и сразу запирает его ключом — до выдачи ссылки.
        /// Вызывается один раз за жизнь хореографа.
        /// </summary>
        internal static ChoreographyTimeChannel CreateTimeChannel()
        {
            var channel = new ChoreographyTimeChannel();
            channel.Time.SetOwner(Key);
            return channel;
        }

        /// <summary>
        /// Записывает позицию прогона парой. Предусловие: оба индекса ≥ 0; сброс — только <see cref="Close"/>.
        /// </summary>
        /// <param name="run">Прогон.</param>
        /// <param name="chainIndex">Индекс цепочки в схеме.</param>
        /// <param name="step">Номер шага в точках цепочки.</param>
        internal static void SetPosition(this ChoreographyRun run, int chainIndex, int step)
        {
            run.ChainIndex = chainIndex;
            run.Step = step;
        }

        /// <summary>
        /// Закрывает прогон: сперва индексы −1, затем снятие всех держателей готовности.
        /// Порядок фиксирован: <c>Clear</c> оповещает (если замок был заперт) уже при закрытом прогоне.
        /// </summary>
        internal static void Close(this ChoreographyRun run)
        {
            run.ChainIndex = -1;
            run.Step = -1;
            run.Readiness.Clear();
        }

        /// <summary>
        /// Держатель берёт замок готовности. Сигнал перехода — проверка <c>Count == 0</c> писателем
        /// после <see cref="UnlockReadiness"/>, не оповещение замка.
        /// </summary>
        /// <param name="run">Прогон.</param>
        /// <param name="holder">Держатель — компонент слоя, страж входа или минимальная длительность точки.</param>
        internal static void LockReadiness(this ChoreographyRun run, object holder) => run.Readiness.Lock(holder);

        /// <summary>Снять всех держателей готовности — этап закрыт клапаном; прогон не закрывается.</summary>
        /// <param name="run">Прогон.</param>
        internal static void ClearReadiness(this ChoreographyRun run) => run.Readiness.Clear();

        /// <summary>Держатель отпускает замок готовности.</summary>
        /// <param name="run">Прогон.</param>
        /// <param name="holder">Держатель, отпускающий этап.</param>
        internal static void UnlockReadiness(this ChoreographyRun run, object holder) => run.Readiness.Unlock(holder);

        /// <summary>
        /// Пишет время точки как есть; максимум двух сеттеров считает вызывающий.
        /// </summary>
        /// <param name="channel">Канал времени.</param>
        /// <param name="seconds">Время точки, игровые секунды.</param>
        internal static void SetTime(this ChoreographyTimeChannel channel, float seconds) =>
            channel.Time.Set(seconds, Key);

        /// <summary>
        /// Очищает канал: время не объявлено. Повторная очистка оповещения не даёт.
        /// </summary>
        internal static void ClearTime(this ChoreographyTimeChannel channel) =>
            channel.Time.Set(ChoreographyTime.NotDeclared, Key);
    }
}
