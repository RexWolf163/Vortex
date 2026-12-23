using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Сбор модификаторов пешки по параметру: от действующих носителей, реализующих источник модификаторов, в порядке
    /// подключения; призраков и отключённых основа не спрашивает.
    /// Что отдать — решает источник (периферия); как сводить и как разрешать зависимости — логики.
    /// </summary>
    /// <remarks>
    /// Сбор плоский: источник отдаёт данные и сбор не вызывает. Вызов сбора изнутри источника — ошибка в лог, и весь
    /// сбор отказывает. Для вызывающего сбор атомарен: дописано всё или ничего.
    /// </remarks>
    public static class ModifierController
    {
        /// <summary>Рабочий буфер сбора; безопасен, потому что вложенного сбора нет</summary>
        private static readonly List<Modifier> Scratch = new();

        /// <summary>
        /// Буфер одного вызова источника: источник не видит уже собранного, поэтому не может его испортить
        /// </summary>
        private static readonly List<Modifier> SourceBuffer = new();

        /// <summary>Идёт вызов источника</summary>
        private static bool _inSource;

        /// <summary>Источник вызвал сбор во время своего вызова</summary>
        private static bool _reentered;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            Scratch.Clear();
            SourceBuffer.Clear();
            _inSource = false;
            _reentered = false;
        }

        /// <summary>Модификаторы параметра от источников носителей пешки</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="parameterKey">Ключ параметра (порядково)</param>
        /// <param name="buffer">Буфер вызывающего; дописываются в конец</param>
        /// <returns>
        /// Собрано; нет — источник отказал (причину в лог пишет он сам) или нарушил контракт (вызвал сбор, отдал
        /// модификатор без автора или ключа — ошибка в лог): буфер вызывающего не тронут, логика прекращает операцию
        /// </returns>
        public static bool CollectModifiers(this BasePawn pawn, string parameterKey, List<Modifier> buffer)
        {
            if (_inSource)
            {
                BattleBaseTools.Error(
                    $"Источник модификаторов вызвал сбор параметра «{parameterKey}» пешки {pawn}: источник отдаёт " +
                    "только данные.");
                _reentered = true;
                return false;
            }

            Scratch.Clear();
            try
            {
                foreach (var entry in pawn.Carriers)
                {
                    if (entry.Status != CarrierStatus.Active || entry.Carrier is not IModifierSource source)
                        continue;
                    if (!CollectFrom(source, parameterKey))
                        return false;
                }

                buffer.AddRange(Scratch);
                return true;
            }
            finally
            {
                Scratch.Clear();
                _reentered = false;
            }
        }

        private static bool CollectFrom(IModifierSource source, string parameterKey)
        {
            SourceBuffer.Clear();
            try
            {
                bool given;
                _inSource = true;
                try
                {
                    using (BaseState.EnterCollecting())
                        given = source.CollectModifiers(parameterKey, SourceBuffer);
                }
                finally
                {
                    _inSource = false;
                }

                if (!given || _reentered)
                    return false;

                foreach (var modifier in SourceBuffer)
                {
                    if (modifier.Author == null || string.IsNullOrEmpty(modifier.ParameterKey))
                    {
                        BattleBaseTools.Error($"Источник {source} отдал модификатор без автора или ключа параметра.");
                        return false;
                    }

                    if (string.Equals(modifier.ParameterKey, parameterKey, StringComparison.Ordinal))
                        Scratch.Add(modifier);
                }

                return true;
            }
            finally
            {
                SourceBuffer.Clear();
            }
        }
    }
}
