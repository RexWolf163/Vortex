#if UNITY_EDITOR
using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>Редакторная часть: владение в редакторе и пояснение, что решит действующая настройка</summary>
    public sealed partial class PermanentsGoods
    {
        [SerializeField, ToggleButton]
        [Tooltip("Товар есть у игрока без оплаты, только в редакторе: в сборке этой настройки нет.\n" +
                 "Подмена издания заменяет ассет целиком, вместе с этим полем.")]
        private bool editorOwned;

        /// <summary>
        /// Товар есть у игрока в редакторе без оплаты; действует, только если <see cref="OverrideMode"/> не задан.
        /// Обращаться только под <c>UNITY_EDITOR</c>.
        /// </summary>
        internal bool EditorOwned => editorOwned;

        /// <summary>Что сейчас решит настройка: проверки идут по порядку, до первого ответа</summary>
        [OnInspectorGUI, InfoBox("$GetOwnershipNote"), PropertyOrder(0.5f)]
        private void DrawOwnershipNote()
        {
        }

        private string GetOwnershipNote()
        {
            var note = overrideMode switch
            {
                GoodsOverride.AlwaysOwned => "Товар есть у игрока всегда, и в сборке тоже. Оплата не нужна, купить его нельзя. " +
                                             "Editor Owned не действует.",
                GoodsOverride.AlwaysDenied => "Товара у игрока нет никогда, даже если он оплачен, и в сборке тоже. Купить его " +
                                              "нельзя. Editor Owned не действует.",
                GoodsOverride.None when editorOwned => "В редакторе товар есть у игрока. Купить его в редакторе нельзя: чтобы " +
                                                       "проверить покупку, выключите Editor Owned. В сборке решает оплата.",
                GoodsOverride.None => "Решает оплата.",
                _ => throw new ArgumentOutOfRangeException(nameof(overrideMode), overrideMode, "Неизвестная доступность.")
            };
            return note + "\nМеняйте до запуска игры: об изменении во время игры модуль не сообщает.";
        }
    }
}
#endif
