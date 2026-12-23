using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Sdk.ShopSystem.Model.Logics;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Товар, общее для обоих видов: guid, название, описание, иконка, компоненты, скрыт ли с витрины, вид. Компонент —
    /// логика выдачи магазина. Отдельный ассет, в игре не меняется и в сейв не входит.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Видов ровно два: <see cref="PermanentsGoods"/> и <see cref="ConsumeGoods"/>.</item>
    /// <item>В <c>Database</c> не входит: параметры товара зависят от издания, и ассет подменяется через
    /// <c>AssetSwapSystem</c>. Товар лежит в любой папке <c>Resources</c> и находится поиском по типу, варианты изданий —
    /// в папке <c>Editor</c>, вне <c>Resources</c>.</item>
    /// <item>Guid одинаков во всех вариантах товара: по нему записаны права игроков и составлена таблица провайдера. Имя
    /// файла тоже одинаково: по нему подмена находит пару.</item>
    /// <item>Guid и вид товара, который уже продавался, не менять, сам ассет не удалять — скрывать с витрины: от вида
    /// зависит, как закрывается оплата на площадке.</item>
    /// <item>Товар держит компоненты, но не вызывает их. Экземпляры компонентов — из самого ассета, общие для всех
    /// обращений: логика выдачи не должна менять свои поля.</item>
    /// </list>
    /// </remarks>
    public abstract partial class OnlineGoods : ScriptableObject
    {
        private protected OnlineGoods()
        {
        }

        [SerializeField, DisplayAsString]
        [Tooltip("По guid записаны права игроков. У варианта издания он тот же, что у оригинала; у копии, которая станет " +
                 "новым товаром, нужен новый. Товар, который уже продавался, не сбрасывать (Reset) и guid ему не менять: " +
                 "купившие потеряют права.")]
        private string guid = Crypto.GetNewGuid();

        /// <summary>Guid товара; создаётся вместе с ассетом. Пустой — ошибка настройки</summary>
        public string Guid => guid;

        [SerializeField, OnValueChanged("OnNameChanged"), LabelText("Name")]
        [Tooltip("Название для игрока. Через секунду после ввода файл ассета получает то же имя, без знаков препинания. " +
                 "Файл варианта издания не переименовывается: имя у него от оригинала.")]
        private string nameGoods = string.Empty;

        /// <summary>Название товара для игрока; имя файла — <c>name</c></summary>
        public string Name => nameGoods;

        [SerializeField]
        private string description = string.Empty;

        /// <summary>Описание товара</summary>
        public string Description => description;

        [SerializeField, PreviewField]
        private Sprite icon;

        /// <summary>Иконка товара; <c>null</c> — не задана</summary>
        public Sprite Icon => icon;

        [SerializeReference]
        [Tooltip("Что получает игрок, по порядку. Расходнику нужен хотя бы один компонент, у постоянного товара список " +
                 "может быть пустым. Незаданный компонент — ошибка.")]
        private DeliveryLogic[] components = new DeliveryLogic[0];

        /// <summary>
        /// Компоненты товара в порядке выдачи. У постоянного товара список может быть пустым, у расходника — не меньше одного.
        /// Незаданный компонент (<c>null</c>) — ошибка настройки: логику не выбрали или её класс удалён.
        /// </summary>
        public IReadOnlyList<DeliveryLogic> Components => components;

        [SerializeField]
        [Tooltip("Снять с продажи: на витрине не показывается. Товар, который уже продавался, не удалять и вид ему не " +
                 "менять — иначе купившие потеряют права.")]
        private bool hiddenInShowcase;

        /// <summary>Снят с продажи: на витрине не показывается, но остаётся в каталоге</summary>
        public bool HiddenInShowcase => hiddenInShowcase;

        /// <summary>Вид товара; задаёт класс, в ассете не настраивается</summary>
        public abstract GoodsKind Kind { get; }
    }
}
