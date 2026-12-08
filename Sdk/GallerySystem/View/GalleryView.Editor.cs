#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Core.DatabaseSystem.Model;
using Vortex.Sdk.RecordMarksSystem.Config;

namespace Vortex.Sdk.GallerySystem.View
{
    /// <summary>
    /// Источники выпадающих списков инспектора галереи: имена меток из настроек меток, виды карточек — наследники
    /// записи базы, реализующие контракт карточки, и имена карточек. Сортировщик выбирается инспектором по полю
    /// <c>[SerializeReference]</c> без своего источника.
    /// </summary>
    public sealed partial class GalleryView
    {
        /// <summary>
        /// Метки из настроек меток (прохождения и аккаунта) без пустых, по алфавиту. Нет настроек — пустой список:
        /// выпадашка покажет ошибку.
        /// </summary>
        internal static string[] GetAvailableMarks()
        {
            var settings = Resources.Load<RecordMarksSettings>("Settings/" + nameof(RecordMarksSettings));
            if (settings == null)
                return Array.Empty<string>();

            var result = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var mark in settings.SlotMarks)
                if (!string.IsNullOrWhiteSpace(mark)) result.Add(mark);
            foreach (var mark in settings.GlobalMarks)
                if (!string.IsNullOrWhiteSpace(mark)) result.Add(mark);

            var array = new string[result.Count];
            result.CopyTo(array);
            return array;
        }

        /// <summary>
        /// Виды карточек: конкретные необобщённые наследники записи базы, реализующие контракт карточки. Ключ — короткое
        /// имя типа (при совпадении — полное), значение — полное имя.
        /// </summary>
        private Dictionary<string, string> GetCardTypes()
        {
            var result = new Dictionary<string, string>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<IGalleryCard>())
            {
                if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters) continue;
                if (type.FullName == null) continue;
                if (!typeof(Record).IsAssignableFrom(type)) continue;

                if (!result.ContainsKey(type.Name))
                    result[type.Name] = type.FullName;
                else
                    result[type.FullName] = type.FullName;
            }

            return result;
        }

        /// <summary>Имена карточек галереи в проекте (имена записей пресетов карточек), по алфавиту.</summary>
        private string[] GetCardNames() => GalleryCardPresets.GetNames();
    }
}
#endif
