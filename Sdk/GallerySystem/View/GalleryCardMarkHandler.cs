using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.RecordMarksSystem.Bus;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.GallerySystem.View
{
    /// <summary>
    /// Хэндлер расстановки метки карточки галереи: при включении объекта берёт карточку из хранилища данных и ставит на
    /// её имя метку <see cref="mark"/>.
    /// </summary>
    /// <remarks>
    /// Метка ставится на <see cref="IGalleryCard.Name"/> — идентификатор карточки в галерее. Повторная постановка ничего
    /// не меняет. Хранилище не задано или в нём нет карточки, метка не выбрана — ошибка в лог, метка не ставится.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class GalleryCardMarkHandler : MonoBehaviour
    {
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink,
         Tooltip("Хранилище данных, из которого берётся карточка галереи.")]
        private MonoBehaviour storage;

        [SerializeField, ValueSelector("$GetAvailableMarks"),
         Tooltip("Метка из RecordMarksSettings, которая ставится на имя карточки.")]
        private string mark;

        private void OnEnable()
        {
            if (storage is not IDataStorage source)
            {
                Debug.LogError($"[GalleryCardMarkHandler] '{name}': хранилище не реализует IDataStorage.", this);
                return;
            }

            if (string.IsNullOrWhiteSpace(mark))
            {
                Debug.LogError($"[GalleryCardMarkHandler] '{name}': метка не выбрана.", this);
                return;
            }

            var card = source.GetData<IGalleryCard>();
            if (card == null)
            {
                Debug.LogError($"[GalleryCardMarkHandler] '{name}': в хранилище нет карточки галереи.", this);
                return;
            }

            RecordMarksBus.Mark(mark, card.Name);
        }

#if UNITY_EDITOR
        private string[] GetAvailableMarks() => GalleryView.GetAvailableMarks();
#endif
    }
}
