using System.Collections.Generic;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Core.SaveSystem.Abstraction;

namespace Vortex.Sdk.BannersSystem.Model
{
    /// <summary>
    /// Модуль глобального сохранения пакета баннеров: состояние синхронизации манифеста (записи вида
    /// <see cref="Content.BannerSetContent"/>) между запусками — подтверждённый манифест, новый манифест и ссылки
    /// <c>rsfile:</c> на скачанные файлы каждого.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Ключ модуля и имена свойств <see cref="Confirmed"/>, <see cref="Pending"/>, <see cref="ConfirmedFiles"/>,
    /// <see cref="PendingFiles"/> — формат сохранения: после релиза их не менять, иначе состояние потеряется.
    /// Переименование класса безопасно.
    /// </para>
    /// <para>
    /// Пишет только контроллер пакета, остальные читают. Исключение — инструменты сохранения: сброс модуля и окно
    /// глобального индекса могут очистить или изменить данные; после сброса показывается дефолтный набор до новой
    /// докачки.
    /// </para>
    /// <para>
    /// Правила для кода пакета: ссылку на словари не держать — сохранение заменяет их при загрузке, сбросе и откате
    /// (ссылку на сам модуль держать можно); словари править на месте; <c>null</c> в значения словарей не писать;
    /// фиксировать изменения — только после готовности глобального сохранения. Отсутствие строки — <c>null</c>;
    /// читатели считают «нет» и <c>null</c>, и пустую строку.
    /// </para>
    /// <para>
    /// Инварианты писателя: ключи <see cref="ConfirmedFiles"/> и <see cref="PendingFiles"/> не пересекаются; нет
    /// <see cref="Pending"/> — пуст <see cref="PendingFiles"/>; нет <see cref="Confirmed"/> — пуст
    /// <see cref="ConfirmedFiles"/>; каждая ссылка <c>rsfile:</c> внутри <see cref="Confirmed"/> есть среди значений
    /// <see cref="ConfirmedFiles"/>, и оба меняются в одной фиксации.
    /// </para>
    /// <para>
    /// Значения <see cref="ConfirmedFiles"/> и <see cref="PendingFiles"/> — единственное, что удерживает эти файлы
    /// от чистки хранилища: ключ убран — файл удаляется на следующем старте.
    /// </para>
    /// <para>
    /// Строки модуля содержат только переводы строк <c>\n</c> и символы, допустимые в XML 1.0: манифест приходит
    /// приведённым и проверенным ResourceSync, разрешённая копия собирается сериализатором Vortex из тех же значений,
    /// ссылки <c>rsfile:</c> — ASCII.
    /// </para>
    /// <para>
    /// Тип существует только при включённом пакете баннеров (<c>USING_VORTEX_BANNERS</c>): при выключенном данные
    /// модуля отбрасываются при следующей записи сохранения, а файлы удаляет чистка. Нужен публичный конструктор без
    /// параметров (неявный) — по нему сохранение находит и сбрасывает модуль.
    /// </para>
    /// </remarks>
    internal sealed class BannersSyncData : IGlobalData
    {
        /// <summary>
        /// Подтверждённый манифест в разрешённой форме: строка формата <see cref="Content.BannerSetContent"/>, где
        /// значения <c>.sprite</c>/<c>.hover</c> заменены ссылками <c>rsfile:</c>; остальные поля, в том числе
        /// <c>.version</c>, — как в принятом манифесте. <c>null</c> — нет.
        /// </summary>
        [IsPOCO]
        internal string Confirmed { get; set; }

        /// <summary>
        /// Новый манифест — запись вида <see cref="Content.BannerSetContent"/> как прочитана (адреса картинок),
        /// прошедшая разбор записи. <c>null</c> — нет.
        /// </summary>
        [IsPOCO]
        internal string Pending { get; set; }

        /// <summary>Ссылки на файлы подтверждённого манифеста: ключ файла → <c>rsfile:</c>.</summary>
        [IsPOCO]
        internal Dictionary<string, string> ConfirmedFiles { get; private set; } = new();

        /// <summary>
        /// Ссылки на скачанные файлы нового манифеста, которых нет в <see cref="ConfirmedFiles"/>: ключ файла →
        /// <c>rsfile:</c>.
        /// </summary>
        [IsPOCO]
        internal Dictionary<string, string> PendingFiles { get; private set; } = new();

        /// <summary>Постоянный ключ модуля в глобальном сохранении. Не менять после релиза.</summary>
        public string GetGlobalKey() => "Vortex.Banners";
    }
}
