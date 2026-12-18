#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Sirenix.OdinInspector;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.CoreV2.Logics
{
    /// <summary>
    /// Редакторная часть базы логики слота: невиртуальная самопроверка класса с хуком параметров наследника, выдача
    /// нового id слота, заголовок «тип — описание» и подсказка логикам вида Update в инспекторе.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Самопроверка — шаблонный метод (отклонение О-75): у класса свой <c>[Serializable]</c> и конструктор без
    /// параметров, затем хук <see cref="SelfCheckParameters"/>. Id слота, ключи метаданных и виды обращения здесь не
    /// проверяются — их проверяет перечислитель нарушений пресета-владельца (одно правило <see cref="HasSlotId"/>,
    /// отклонение О-74). Состояния нет: только чтение, без кэша.
    /// </para>
    /// <para>
    /// Наследник, повторно объявивший реализацию <see cref="ISelfCheck"/>, подменяет этот метод при вызове через
    /// интерфейс и обходит общие проверки — так не делать: свои проверки — только в хуке.
    /// </para>
    /// </remarks>
    public abstract partial class SlotLogic : ISelfCheck
    {
        /// <summary>
        /// Самопроверка логики слота: класс без собственного <c>[Serializable]</c> или без конструктора без параметров
        /// — ошибка (путь — пусто, логика целиком); затем замечания хука параметров наследника
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            var type = GetType();
            if (!type.IsSerializable)
                issues.Add(new SelfCheckIssue(string.Empty, SelfCheckIssueKind.Error,
                    $"Класс {type.Name} без собственного [Serializable] — слот-список [SerializeReference] его не " +
                    "сохранит (атрибут не наследуется)."));
            if (type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                    Type.EmptyTypes, null) == null)
                issues.Add(new SelfCheckIssue(string.Empty, SelfCheckIssueKind.Error,
                    $"Классу {type.Name} нужен конструктор без параметров (иначе выбор типа в инспекторе не создаст " +
                    "логику)."));
            SelfCheckParameters(issues);
            return issues;
        }

        /// <summary>
        /// Хук самопроверки параметров конкретного класса; по умолчанию пусто. Ключи метаданных и виды обращения здесь
        /// не проверять — это правила пресета-владельца. Наследник в другой сборке пишет <c>protected override</c> под
        /// <c>#if UNITY_EDITOR</c>; его сборке нужна ссылка на <c>ru.vortex.unity.datatests.selfcheck</c>
        /// </summary>
        /// <param name="issues">Замечания логики; путь поля — относительно логики</param>
        protected virtual void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
        }

        /// <summary>
        /// Выдать слоту новый id (<c>Crypto.GetNewGuid</c>, канон <c>RecordPreset.ResetGuid</c>; отклонение О-38).
        /// Зовут <c>OnValidate</c> пресета (пустой id), кнопка «Новый id» пресета (повтор) и импорт: новому слоту
        /// импорта — обязательно, слоту, найденному по ключу, — нет. Пометку ассета изменённым (<c>SetDirty</c>) и
        /// запись отмены ставит вызывающий: логика — не объект Unity
        /// </summary>
        public void ResetSlotId() => slotId = Crypto.GetNewGuid();

        /// <summary>Заголовок слота в инспекторе: «ИмяТипа — описание» (отклонение О-77)</summary>
        [ShowInInspector, DisplayAsString, HideLabel, PropertyOrder(-100),
         InfoBox("Update: логика видит накопитель до закрытия кадра — без коррекций, которые выполнят логики после неё.",
             nameof(IsUpdateLogic))]
        private string InspectorTitle => $"{GetType().Name} — {Description}";

        /// <summary>Логика отвечает на реакцию в кадре (Update) — показать подсказку о чтении накопителя</summary>
        private bool IsUpdateLogic() => CallKinds.Contains(CallKind.Update);
    }
}
#endif
