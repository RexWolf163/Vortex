using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.Examples.CombatMath.Abstractions;
using Vortex.BattleSystem.Examples.CombatMath.Logics;

namespace Vortex.BattleSystem.Examples.CombatMath.Settings
{
    /// <summary>
    /// «Математика боя» — элемент слота расширений настроек боя: список типов урона проекта, базовый множитель крита,
    /// выбранные правила (урон, шанс уклонения, шанс крита, проверка шанса) и допустимость этих данных.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Содержимое закрыто: другим пакетам доступны только операции математики боя.</item>
    /// <item>Правит инспектор; в бою настройки не меняются.</item>
    /// <item>Правила элемент только хранит и отдаёт, но не вызывает — ни их расчёт, ни перечень их нарушений.</item>
    /// <item>Имена типа и полей заморожены данными ассета: перенос и переименование — только с <c>[MovedFrom]</c> и
    /// <c>[FormerlySerializedAs]</c>.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    internal sealed partial class CombatMathSettings : BattleConfigExtension
    {
        /// <summary>
        /// Наименьший множитель крита, целые проценты: крит не слабее обычного удара. Граница и для базового множителя,
        /// и для множителя с прибавками
        /// </summary>
        internal const int MinCritMultiplierPercent = 100;

        [SerializeField, Tooltip("Типы урона проекта. Непустой список без пустых строк и повторов; регистр важен. " +
                                 "Переименованный тип нужно выбрать заново в способностях и баффах. Порядок важен для " +
                                 "сохранений: действующие баффы помнят тип по номеру строки.")]
        private List<string> damageTypes = new() { "kinetic" };

        [SerializeReference, InlineProperty, Tooltip("Формула урона; ровно одна, обязательна.")]
        private DamageFormula damageFormula = new DefaultDamageFormula();

        [SerializeReference, InlineProperty, Tooltip("Формула шанса уклонения; ровно одна, обязательна.")]
        private DodgeChanceFormula dodgeChanceFormula = new DefaultDodgeChanceFormula();

        [SerializeReference, InlineProperty, Tooltip("Формула шанса крита; ровно одна, обязательна.")]
        private CritChanceFormula critChanceFormula = new DefaultCritChanceFormula();

        [SerializeField, Tooltip("Множитель крита без прибавок, целые проценты: 150 — это ×1,5. Не меньше 100.")]
        private int critMultiplierPercent = 150;

        [SerializeReference, InlineProperty, Tooltip("Проверка шанса броском; ровно одна, обязательна.")]
        private ChanceCheck chanceCheck = new DefaultChanceCheck();

        /// <summary>Что настраивает математика боя</summary>
        public override string Description =>
            "Математика боя: типы урона, формулы урона, уклонения и крита, множитель крита и проверка шанса броском.";

        /// <summary>Формула урона; <c>null</c> — слот пуст или тип не найден</summary>
        internal DamageFormula DamageFormula => damageFormula;

        /// <summary>Формула шанса уклонения; <c>null</c> — слот пуст или тип не найден</summary>
        internal DodgeChanceFormula DodgeChanceFormula => dodgeChanceFormula;

        /// <summary>Формула шанса крита; <c>null</c> — слот пуст или тип не найден</summary>
        internal CritChanceFormula CritChanceFormula => critChanceFormula;

        /// <summary>Множитель крита без прибавок, целые проценты: ×1,5 = 150</summary>
        internal int CritMultiplierPercent => critMultiplierPercent;

        /// <summary>Проверка шанса; <c>null</c> — слот пуст или тип не найден</summary>
        internal ChanceCheck ChanceCheck => chanceCheck;

        /// <summary>Ключ есть в списке типов урона: порядково, с учётом регистра; пустой ключ — нет</summary>
        /// <param name="key">Ключ типа урона</param>
        internal bool HasDamageType(string key) => FindDamageType(key) > 0;

        /// <summary>Сколько типов урона в списке</summary>
        internal int DamageTypeCount => damageTypes.Count;

        /// <summary>Номер типа — место ключа в списке, от 1: порядково, с учётом регистра</summary>
        /// <param name="key">Ключ типа урона</param>
        /// <returns>0 — ключ пуст или его в списке нет</returns>
        internal int FindDamageType(string key) => string.IsNullOrEmpty(key) ? 0 : damageTypes.IndexOf(key) + 1;

        /// <summary>Ключ типа по номеру</summary>
        /// <param name="number">Номер, от 1 до <see cref="DamageTypeCount"/></param>
        /// <returns><c>null</c> — такого номера нет</returns>
        internal string FindDamageTypeKey(int number) =>
            number >= 1 && number <= damageTypes.Count ? damageTypes[number - 1] : null;

        /// <summary>
        /// Нарушения списка типов, множителя крита и слотов: имя поля (у строки списка — с номером) и сообщение; пусто —
        /// нарушений нет. Один перечень для самопроверки в редакторе и для проверки настроек перед первым расчётом сессии.
        /// </summary>
        /// <remarks>
        /// Параметры самих правил сюда не входят: их перечисляет каждое правило
        /// (<see cref="CombatRule.Violations"/>), а опрашивает тот, кто проверяет настройки.
        /// </remarks>
        internal IEnumerable<(string Field, string Message)> Violations()
        {
            if (damageTypes.Count == 0)
                yield return (nameof(damageTypes), "Список типов урона пуст.");

            for (var i = 0; i < damageTypes.Count; i++)
            {
                var problem = DamageTypeProblem(i);
                if (problem != null)
                    yield return ($"{nameof(damageTypes)}[{i}]", problem);
            }

            if (damageFormula == null)
                yield return (nameof(damageFormula), EmptySlot("Формула урона"));
            if (dodgeChanceFormula == null)
                yield return (nameof(dodgeChanceFormula), EmptySlot("Формула шанса уклонения"));
            if (critChanceFormula == null)
                yield return (nameof(critChanceFormula), EmptySlot("Формула шанса крита"));
            if (critMultiplierPercent < MinCritMultiplierPercent)
                yield return (nameof(critMultiplierPercent),
                    $"Множитель крита {critMultiplierPercent} % — должен быть не меньше {MinCritMultiplierPercent}.");
            if (chanceCheck == null)
                yield return (nameof(chanceCheck), EmptySlot("Проверка шанса"));
        }

        /// <summary>
        /// Чем негодна строка списка типов: пуста или повторяет одну из предыдущих (порядково); <c>null</c> — годна.
        /// Единственное решение о строке — для перечня нарушений и для списка выбора в редакторе
        /// </summary>
        /// <param name="index">Номер строки</param>
        private string DamageTypeProblem(int index)
        {
            var type = damageTypes[index];
            if (string.IsNullOrWhiteSpace(type))
                return "Тип урона пуст или состоит из одних пробелов.";
            return damageTypes.IndexOf(type) < index ? $"Тип урона «{type}» повторяется." : null;
        }

        private static string EmptySlot(string rule) =>
            $"{rule}: правило не выбрано или его тип не найден (класс перенесён без [MovedFrom] или выключена сборка).";
    }
}
