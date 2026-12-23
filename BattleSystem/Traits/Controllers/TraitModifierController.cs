using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Опрос логик-модификаторов черты по запросу основы: логики списка поведения в порядке слотов, каждой — свой буфер;
    /// у каждого дописанного модификатора автор — эта черта, ключ — запрошенный. Отдаёт всё или ничего.
    /// </summary>
    /// <remarks>
    /// Нарушение контракта логикой — вложенный сбор (через автора или другую черту), чужой автор или ключ — ошибка в лог
    /// и отказ черты: основа отбрасывает весь сбор (буфер вызывающего не тронут), и логика-сборщик прекращает операцию.
    /// Исключения логик не перехватываются.
    /// </remarks>
    internal static class TraitModifierController
    {
        /// <summary>Буфер одного вызова логики</summary>
        private static readonly List<Modifier> LogicBuffer = new();

        /// <summary>Собранное у черты до отдачи основе</summary>
        private static readonly List<Modifier> Collected = new();

        /// <summary>Черта, чьи логики опрашиваются сейчас; null — опроса нет</summary>
        private static TraitInstance _polling;

        /// <summary>Во время опроса нарушен контракт</summary>
        private static bool _violated;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            LogicBuffer.Clear();
            Collected.Clear();
            _polling = null;
            _violated = false;
        }

        /// <summary>Модификаторы черты по параметру</summary>
        /// <param name="trait">Черта — автор модификаторов</param>
        /// <param name="parameterKey">Ключ запрошенного параметра</param>
        /// <param name="buffer">Буфер источника от основы; только дописывать, при отказе не тронут</param>
        /// <returns>Отдано всё; нет — логика нарушила контракт, ошибка в лог</returns>
        internal static bool Collect(TraitInstance trait, string parameterKey, List<Modifier> buffer)
        {
            if (_polling != null)
            {
                TraitsTools.Error($"Сбор модификаторов черты {trait} во время опроса логик черты {_polling}: " +
                                  "логика-модификатор отдаёт только данные.");
                _violated = true;
                return false;
            }

            _polling = trait;
            try
            {
                foreach (var slot in trait.Definition.Behaviour.Slots)
                {
                    if (slot is not TraitModifierLogic logic)
                        continue;

                    LogicBuffer.Clear();
                    logic.AddModifiers(parameterKey, trait, LogicBuffer);
                    if (_violated || !Accept(trait, parameterKey, logic))
                        return false;
                }

                buffer.AddRange(Collected);
                return true;
            }
            finally
            {
                _polling = null;
                _violated = false;
                LogicBuffer.Clear();
                Collected.Clear();
            }
        }

        /// <summary>Принять дописанное логикой: автор — черта, ключ — запрошенный; иначе ошибка в лог</summary>
        private static bool Accept(TraitInstance trait, string parameterKey, TraitModifierLogic logic)
        {
            foreach (var modifier in LogicBuffer)
            {
                if (!ReferenceEquals(modifier.Author, trait) ||
                    !string.Equals(modifier.ParameterKey, parameterKey, StringComparison.Ordinal))
                {
                    TraitsTools.Error($"Логика-модификатор {logic.GetType().Name} черты {trait} отдала модификатор " +
                                      $"с чужим автором или ключом «{modifier.ParameterKey}» вместо «{parameterKey}».");
                    return false;
                }

                Collected.Add(modifier);
            }

            return true;
        }
    }
}
