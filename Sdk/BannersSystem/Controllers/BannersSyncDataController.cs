using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.BannersSystem.Model;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Единственный писатель модуля <see cref="BannersSyncData"/>: операции изменения состояния синхронизации на
    /// месте, чтение ссылок на файлы и безопасная фиксация.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Операции — составные, а не поштучные сеттеры свойств: каждая держит инварианты модуля (ремарки
    /// <see cref="BannersSyncData"/>). Решения «когда» принимает оркестратор синхронизации.</item>
    /// <item>Операции не фиксируют: вызывающий вызывает <see cref="CommitSafe"/> после своего шага (одна фиксация на
    /// подтверждение).</item>
    /// <item>Предусловие — глобальное сохранение прочитано (цепочка: готовность сохранения → готовность кэша
    /// ResourceSync → итоги запусков). Фиксация до готовности отклоняется сохранением с ошибкой в лог.</item>
    /// <item>Словари правятся на месте; после <see cref="CommitSafe"/> ссылки на них не использовать: сохранение
    /// может подменить их откатом или сбросом. «Нет» у строк пишется только <c>null</c>.</item>
    /// <item>Нарушение предусловия операции — ошибка в лог и отказ без изменений (<c>false</c>).</item>
    /// <item>Синхронно, главный поток.</item>
    /// </list>
    /// </remarks>
    internal static class BannersSyncDataController
    {
        private const string LogTag = "[Banners]";

        /// <summary>Текущий экземпляр модуля (берётся при каждом обращении; словари не кэшировать).</summary>
        internal static BannersSyncData Data => GlobalSaveController.Get<BannersSyncData>();

        /// <summary>
        /// Принять новый манифест: <see cref="BannersSyncData.Pending"/> — строка манифеста; из
        /// <see cref="BannersSyncData.PendingFiles"/> удаляются ключи вне его файлов.
        /// </summary>
        /// <param name="data">Модуль.</param>
        /// <param name="manifest">Строка манифеста, прошедшая разбор записи; непуста.</param>
        /// <param name="fileKeys">Ключи файлов манифеста (F); набор с порядковым сравнением.</param>
        /// <returns><c>false</c> — пустой манифест или нет набора: ничего не изменено, ошибка в лог.</returns>
        internal static bool SetPending(this BannersSyncData data, string manifest, ISet<string> fileKeys)
        {
            if (string.IsNullOrEmpty(manifest) || fileKeys == null)
                return Refuse(nameof(SetPending), "пустой манифест или нет набора ключей файлов");

            data.Pending = manifest;
            RemoveOutside(data.PendingFiles, fileKeys);
            return true;
        }

        /// <summary>
        /// Запомнить скачанный файл нового манифеста: <see cref="BannersSyncData.PendingFiles"/>[ключ] — ссылка.
        /// </summary>
        /// <param name="data">Модуль.</param>
        /// <param name="fileKey">Ключ файла нового манифеста.</param>
        /// <param name="link">Ссылка <c>rsfile:</c> из итога запуска; непуста.</param>
        /// <returns>
        /// <c>false</c> — нет нового манифеста, пустой ключ или ссылка, или ключ уже среди файлов подтверждённого:
        /// ничего не изменено, ошибка в лог.
        /// </returns>
        internal static bool SetPendingFile(this BannersSyncData data, string fileKey, string link)
        {
            if (string.IsNullOrEmpty(data.Pending) || string.IsNullOrEmpty(fileKey) || string.IsNullOrEmpty(link))
                return Refuse(nameof(SetPendingFile), "нет нового манифеста, пустой ключ файла или ссылка");
            if (data.ConfirmedFiles.ContainsKey(fileKey))
                return Refuse(nameof(SetPendingFile), $"ключ файла «{fileKey}» уже среди файлов подтверждённого");

            data.PendingFiles[fileKey] = link;
            return true;
        }

        /// <summary>
        /// Подтвердить новый манифест: файлы нового переходят к подтверждённому, лишние файлы подтверждённого
        /// уходят, разрешённая строка становится подтверждённым манифестом, новый манифест сбрасывается.
        /// </summary>
        /// <param name="data">Модуль.</param>
        /// <param name="resolved">Разрешённая строка нового манифеста (адреса картинок → ссылки); непуста.</param>
        /// <param name="fileKeys">Ключи файлов нового манифеста (F); набор с порядковым сравнением.</param>
        /// <returns><c>false</c> — нет нового манифеста, пустая строка или нет набора: ничего не изменено, ошибка в лог.</returns>
        /// <remarks>
        /// Порядок (ни одна нужная ссылка не теряется при сбое посередине): объединение → удаление ключей вне набора
        /// → очистка файлов нового → строки.
        /// </remarks>
        internal static bool SetConfirmed(this BannersSyncData data, string resolved, ISet<string> fileKeys)
        {
            if (string.IsNullOrEmpty(data.Pending) || string.IsNullOrEmpty(resolved) || fileKeys == null)
                return Refuse(nameof(SetConfirmed), "нет нового манифеста, пустая разрешённая строка или нет набора");

            foreach (var pair in data.PendingFiles)
                data.ConfirmedFiles[pair.Key] = pair.Value;
            RemoveOutside(data.ConfirmedFiles, fileKeys);
            data.PendingFiles.Clear();
            data.Confirmed = resolved;
            data.Pending = null;
            return true;
        }

        /// <summary>Ссылка на файл по ключу: сначала среди файлов подтверждённого, затем нового.</summary>
        /// <param name="data">Модуль.</param>
        /// <param name="fileKey">Ключ файла.</param>
        /// <param name="link">Ссылка <c>rsfile:</c>; при <c>false</c> — <c>null</c>.</param>
        /// <returns><c>false</c> — файла нет (пустое значение тоже «нет»).</returns>
        internal static bool TryGetFileLink(this BannersSyncData data, string fileKey, out string link)
        {
            if ((data.ConfirmedFiles.TryGetValue(fileKey, out link) || data.PendingFiles.TryGetValue(fileKey, out link))
                && !string.IsNullOrEmpty(link))
                return true;

            link = null;
            return false;
        }

        /// <summary>
        /// Все ссылки на файлы подтверждённого и нового манифестов — копией, без пустых значений: тело источника
        /// ссылок хранилища файлов.
        /// </summary>
        internal static List<string> CollectLinks(this BannersSyncData data)
        {
            var links = new List<string>(data.ConfirmedFiles.Count + data.PendingFiles.Count);
            foreach (var link in data.ConfirmedFiles.Values)
                if (!string.IsNullOrEmpty(link))
                    links.Add(link);
            foreach (var link in data.PendingFiles.Values)
                if (!string.IsNullOrEmpty(link))
                    links.Add(link);
            return links;
        }

        /// <summary>
        /// Зафиксировать модуль. Запись в памяти уже итог: исключение подписчика изменений сохранения пишется в лог
        /// и шаг вызывающего не срывает.
        /// </summary>
        internal static void CommitSafe()
        {
            try
            {
                GlobalSaveController.Commit<BannersSyncData>();
            }
            catch (Exception exception)
            {
                Debug.LogError($"{LogTag} фиксация модуля синхронизации не удалась: {exception}");
            }
        }

        // Ключи на удаление сначала собираются в список: правка словаря во время перебора недопустима
        private static void RemoveOutside(Dictionary<string, string> files, ISet<string> keep)
        {
            var remove = new List<string>();
            foreach (var key in files.Keys)
                if (!keep.Contains(key))
                    remove.Add(key);
            foreach (var key in remove)
                files.Remove(key);
        }

        private static bool Refuse(string operation, string reason)
        {
            Debug.LogError($"{LogTag} {operation}: {reason} — состояние синхронизации не изменено.");
            return false;
        }
    }
}
