using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Предрасчёт способности для интерфейса и ИИ: можно ли её применить, сколько это стоит, кого выбирать и с какими
    /// шансами. Что получится при выбранных целях, показывает проба (<see cref="AbilityTrial"/>), её просят отдельно.
    /// Снаружи только чтение; событий в модели нет, в сохранение она не входит.
    /// </summary>
    /// <remarks>
    /// Объект один на способность: пересчёт меняет содержимое, а не ссылку. Запуск предрасчёту не верит — цену и ответ он
    /// считает заново.
    /// </remarks>
    public sealed class AbilityForecast
    {
        /// <summary>Незаполненный предрасчёт: неактуален, ответа нет, наборы пусты. Читателю таким не отдаётся</summary>
        /// <param name="ability">Способность</param>
        /// <exception cref="ArgumentNullException">Нет способности</exception>
        internal AbilityForecast(TraitInstance ability)
        {
            Ability = ability ?? throw new ArgumentNullException(nameof(ability));
            SelectableTargets = new ReadOnlyCollection<TargetSelection>(new TargetSelection[0]);
            Numbers = new ReadOnlyCollection<ImpactNumber>(new ImpactNumber[0]);
        }

        /// <summary>Способность</summary>
        public TraitInstance Ability { get; }

        /// <summary>
        /// После расчёта в бою не начинался запуск способности, никого не изгнали, ход не кончился и бой не вышел из
        /// «боя». Иначе содержимое — от прошлого расчёта: показывать можно, решать по нему нельзя
        /// </summary>
        /// <remarks>
        /// Других изменений признак не видит: волна, поставленная не запуском способности, снятая между пересчётами
        /// черта и принятая заявка конца хода оставляют его прежним. Заявку показывает текущий ход боя
        /// </remarks>
        public bool IsActual { get; internal set; }

        /// <summary>
        /// Можно ли применить; причина отказа и цена по ресурсам. Ответ — без учёта выбранной цели: при этой цели он
        /// бывает другим, см. <see cref="AbilityTrial.Answer"/>
        /// </summary>
        public AvailabilityAnswer Answer { get; internal set; }

        /// <summary>
        /// Кого можно выбрать: не больше чем по одному выбору на сторону боя, и в каждом указывают одну пешку. Выбор без
        /// пешек — указать некого; выборов нет — способность цель не выбирает. Пешка, применение к которой запретила черта,
        /// здесь остаётся: запрет показывает ответ пробы, а запуск на такую цель закончится, ничего не сделав
        /// </summary>
        public IReadOnlyList<TargetSelection> SelectableTargets { get; internal set; }

        /// <summary>
        /// Числа запроса: удары, цели и шансы; при ответе «нельзя» без расчёта — пусто. Есть проба — шансы читать в ней
        /// </summary>
        public IReadOnlyList<ImpactNumber> Numbers { get; internal set; }
    }
}
