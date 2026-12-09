using System;
using UnityEngine;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.SaveNameGeneratorSystem.Config;

namespace Vortex.Sdk.SaveNameGeneratorSystem
{
    /// <summary>
    /// Имя сейва — метаблок сводки с ключом из <see cref="SaveNameGeneratorSettings"/>. На каждом запросе
    /// сохранения (<c>SaveController.OnSaveRequest</c>) опрашивает логики настроек по порядку и записывает первую
    /// непустую строку; никто не ответил — имя по умолчанию. Имя — снимок момента запроса, даже если сохранение
    /// исполнится позже из очереди.
    ///
    /// Пустой итог (логики молчат, имя по умолчанию не задано) — метаблок не пишется.
    ///
    /// Ответственность: пакет отвечает за опрос логик по приоритету и запись итога в метаблок. За то, что логика
    /// вернёт, отвечает сама логика; за содержимое буфера — вёрстка (см. <c>SaveNameBuffer</c>); за отображение
    /// имени, в т.ч. вывод названия по типу сейва при имени по умолчанию, — читатель сводки.
    ///
    /// Граничные случаи:
    /// <list type="bullet">
    /// <item>нет ассета настроек или пустой ключ — ошибка в лог на каждом сохранении, сейв пишется без имени;</item>
    /// <item>пустая запись списка логик или исключение в логике — ошибка в лог, опрос идёт к следующей логике;</item>
    /// <item>слияние сохранений одного слота в очереди — имя берётся от последнего запроса, как у прочих метаблоков.</item>
    /// </list>
    /// </summary>
    public static class SaveNameGenerator
    {
        private const string SettingsResourcePath = "Settings/" + nameof(SaveNameGeneratorSettings);

        private static SaveNameGeneratorSettings _settings;

        /// <summary>
        /// Ключ метаблока имени; null — ассета настроек нет
        /// </summary>
        public static string MetaKey
        {
            get
            {
                var settings = GetSettings();
                return settings != null ? settings.MetaKey : null;
            }
        }

        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            SaveController.OnSaveRequest -= AddName;
            SaveController.OnSaveRequest += AddName;
        }

        /// <summary>
        /// Имя сейва для текущего момента: первая непустая строка от логик по порядку списка, иначе имя по
        /// умолчанию. Пустая запись списка и исключение в логике — ошибка в лог, логика считается не ответившей.
        /// null — ассета настроек нет.
        /// </summary>
        public static string Generate()
        {
            var settings = GetSettings();
            if (settings == null)
                return null;

            for (var i = 0; i < settings.Logics.Count; i++)
            {
                var logic = settings.Logics[i];
                if (logic == null)
                {
                    // Пустой слот или потерянный тип [SerializeReference] (выключен дефайн сборки логики)
                    Debug.LogError($"[SaveNameGenerator] Пустая запись логики №{i} — пропущена. Пустой слот или тип " +
                                   "логики не найден (выключена её сборка).", settings);
                    continue;
                }

                string name;
                try
                {
                    name = logic.GetName();
                }
                catch (Exception e)
                {
                    Debug.LogError($"[SaveNameGenerator] Исключение в логике {logic.GetType().Name}\n{e}", settings);
                    continue;
                }

                if (!string.IsNullOrEmpty(name))
                    return name;
            }

            return settings.DefaultName;
        }

        /// <summary>
        /// Имя сейва из сводки; null — метаблока нет (сейв записан без генератора) или нет ассета настроек.
        /// </summary>
        public static string GetName(SaveSummary summary)
        {
            var key = MetaKey;
            return string.IsNullOrEmpty(key) ? null : summary.GetMeta(key);
        }

        private static void AddName()
        {
            var settings = GetSettings();
            if (settings == null)
            {
                Debug.LogError($"[SaveNameGenerator] Нет ассета настроек Resources/{SettingsResourcePath} — имя сейва " +
                               "не записано. Создать: Tools → Vortex → Debug → Check Core Assets.");
                return;
            }

            if (string.IsNullOrEmpty(settings.MetaKey))
            {
                Debug.LogError("[SaveNameGenerator] Пустой ключ метаблока — имя сейва не записано.", settings);
                return;
            }

            var name = Generate();
            if (!string.IsNullOrEmpty(name))
                SaveController.AddMeta(settings.MetaKey, name);
        }

        private static SaveNameGeneratorSettings GetSettings()
        {
            if (_settings == null)
                _settings = Resources.Load<SaveNameGeneratorSettings>(SettingsResourcePath);
            return _settings;
        }
    }
}
