using System;
using Vortex.BattleSystem.BuffSystemV2.Model;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Операции пакета записи обёртки показанного экземпляра (ТЗ 1.2; И-В1, И-В2; отклонения О-31, О-55): назначение
    /// владельца, открытие пакета (глубина +1), заливка из экземпляра нейтральной копии по id, закрытие (на нуле —
    /// сброс глубины и «изменено», затем одно событие при изменениях) — каждая под ключом владельца.
    /// </summary>
    /// <remarks>
    /// Поля обёртки пишут только эти операции. Исключения подписчиков не ловятся (ТЗ 6б); если писатель упал посреди
    /// пакета, обёртка остаётся открытой — полузалитое показанное не публикуется, пересоздание — политика писателя
    /// (отклонение О-60, шов Battle v2). Создания обёрток и приведения состава показанного набора здесь нет. Ядро
    /// однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class BuffInstanceViewController
    {
        /// <summary>
        /// Назначить владельца пакетов записи — писателя показанного состояния, при создании обёртки
        /// </summary>
        /// <param name="view">Обёртка</param>
        /// <param name="key">Ключ владельца</param>
        /// <exception cref="ArgumentNullException">Ключ — null</exception>
        /// <exception cref="InvalidOperationException">Владелец уже назначен</exception>
        public static void SetOwner(this BuffInstanceView view, object key)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            if (view.Owner != null)
                throw new InvalidOperationException(
                    $"Обёртка экземпляра «{view.Instance.Id}»: владелец уже назначен.");
            view.Owner = key;
        }

        /// <summary>
        /// Открыть пакет записи (вложенные пакеты допустимы)
        /// </summary>
        /// <param name="view">Обёртка</param>
        /// <param name="key">Ключ владельца</param>
        /// <exception cref="InvalidOperationException">Владельца нет или ключ чужой</exception>
        public static void Open(this BuffInstanceView view, object key)
        {
            RequireOwner(view, key);
            view.Depth++;
        }

        /// <summary>
        /// Залить состояние экземпляра нейтральной копии в показанный экземпляр (по id, на месте)
        /// </summary>
        /// <param name="view">Обёртка</param>
        /// <param name="key">Ключ владельца</param>
        /// <param name="source">Экземпляр нейтральной копии с тем же id и пресетом</param>
        /// <exception cref="ArgumentNullException">Источник — null</exception>
        /// <exception cref="InvalidOperationException">Владельца нет или ключ чужой; пакет не открыт (И-В1); id или
        /// пресет различны; экземпляры не связаны с одним описанием</exception>
        public static void Fill(this BuffInstanceView view, object key, BuffInstance source)
        {
            RequireOwner(view, key);
            if (view.Depth == 0)
                throw new InvalidOperationException(
                    $"Обёртка экземпляра «{view.Instance.Id}»: запись вне пакета (И-В1).");
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (view.Instance.CopyStateFrom(source))
                view.Changed = true;
        }

        /// <summary>
        /// Закрыть пакет записи. На закрытии внешнего пакета — сброс глубины и «изменено», затем одно событие, если
        /// были изменения (И-В2)
        /// </summary>
        /// <param name="view">Обёртка</param>
        /// <param name="key">Ключ владельца</param>
        /// <exception cref="InvalidOperationException">Владельца нет или ключ чужой; пакет не открыт</exception>
        public static void Close(this BuffInstanceView view, object key)
        {
            RequireOwner(view, key);
            if (view.Depth == 0)
                throw new InvalidOperationException(
                    $"Обёртка экземпляра «{view.Instance.Id}»: закрытие без открытого пакета.");
            view.Depth--;
            if (view.Depth != 0)
                return;
            var changed = view.Changed;
            view.Changed = false;
            if (changed)
                view.CallOnUpdateData();
        }

        private static void RequireOwner(BuffInstanceView view, object key)
        {
            if (view.Owner == null || !ReferenceEquals(view.Owner, key))
                throw new InvalidOperationException(
                    $"Обёртка экземпляра «{view.Instance.Id}»: владелец не назначен или ключ чужой.");
        }
    }
}
