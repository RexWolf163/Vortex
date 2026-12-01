using System.Collections.Generic;
using Vortex.Core.MaskSystem;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Sdk.BannersSystem.Presets;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Контракт основной логики пакета: итоговый набор ротатора с фильтром, баннер одиночной вьюшки и освобождение
    /// объектов, созданных из записи.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Без состояния и без обращения к кэшу: строку записи передаёт шина (<c>null</c> — данных нет: кэш не
    /// готов, ключ записи пуст или записи нет). Наборы не кэшируются — каждый вызов строит заново (отказ пишется
    /// при каждом вызове, объекты — свои у каждой вьюшки).</item>
    /// <item>Владение: список <c>owned</c> держит вьюшка; операции добавляют в него текстуры и спрайты, созданные
    /// из записи и оставшиеся в результате; спрайты пресета в него не попадают. Освобождение —
    /// <see cref="Release"/>.</item>
    /// <item>Синхронно, главный поток.</item>
    /// </list>
    /// </remarks>
    internal interface IBannerSetController
    {
        /// <summary>
        /// Итоговый набор ротатора: годная запись, слитая с дефолтным набором по режиму пресета и упорядоченная,
        /// иначе — дефолтный набор; затем фильтр масок. Отказ записи — ошибка в лог с ключом записи и причиной.
        /// </summary>
        /// <param name="preset">Пресет пакета.</param>
        /// <param name="entry">Строка записи кэша; <c>null</c> — данных нет (дефолтный набор).</param>
        /// <param name="white">Белый список: непустой — остаются баннеры, ключ которых совпал хотя бы с одной
        /// маской; пустой — фильтр выключен.</param>
        /// <param name="black">Чёрный список: непустой — убираются совпавшие; сильнее белого; пустой — выключен.</param>
        /// <param name="owned">Список вьюшки: сюда добавляются объекты из записи, оставшиеся в результате.</param>
        IReadOnlyList<Banner> BuildSet(BannerSetPreset preset, string entry, IReadOnlyList<Mask> white,
            IReadOnlyList<Mask> black, List<Object> owned);

        /// <summary>
        /// Баннер одиночной вьюшки: ключ ищется в годной записи; иначе — по <paramref name="fallback"/> (скрыться
        /// или баннер пресета). Ключа нет и в пресете — скрыться и ошибка в лог.
        /// </summary>
        /// <remarks>
        /// Режим слияния не применяется: при «замене по ключу без новых» одиночная вьюшка может показать баннер,
        /// которого нет в наборе ротатора.
        /// </remarks>
        /// <param name="preset">Пресет пакета.</param>
        /// <param name="entry">Строка записи кэша; <c>null</c> — данных нет.</param>
        /// <param name="key">Ключ баннера вьюшки.</param>
        /// <param name="fallback">Поведение, если годная запись не даёт баннер ключа.</param>
        /// <param name="owned">Список вьюшки: сюда добавляются объекты из записи, оставшиеся в результате.</param>
        /// <param name="banner">Баннер; при <c>false</c> — <c>null</c>.</param>
        /// <returns><c>false</c> — скрыться.</returns>
        bool TryBuildSingle(BannerSetPreset preset, string entry, string key, BannerFallbackMode fallback,
            List<Object> owned, out Banner banner);

        /// <summary>Уничтожить объекты списка и очистить его.</summary>
        void Release(List<Object> owned);
    }
}
