using System;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Controllers;

namespace Vortex.BattleSystem.Traits.Controllers
{
    /// <summary>
    /// Канал записи логик в поля черты: дописать изменение в накопитель поля по ключу объявления с подписью кадра. Право на
    /// запись подтверждает вход текущего кадра — капсулы или реакции; вне кадра записи нет.
    /// </summary>
    /// <remarks>
    /// Правила ImpactWave действуют как есть: в фазе реакций запись в нулевой накопитель отклоняется (реакция дополняет
    /// начатое изменение, а не начинает его). Писать можно и в поля чужой черты. Поля призрака, подключённого в текущем
    /// кадре, в этом кадре ещё не участвуют — запись в них до его корня наложения теряется.
    /// </remarks>
    public static class TraitFieldController
    {
        /// <summary>Дописать изменение поля черты в фазе капсул</summary>
        /// <param name="trait">Черта пакета</param>
        /// <param name="key">Ключ объявления поля</param>
        /// <param name="delta">Изменение ×100</param>
        /// <param name="context">Вход текущего кадра капсулы</param>
        /// <returns>
        /// Записано (нулевое изменение — записывать нечего, тоже да); нет — вход не текущего кадра (ошибка пакета в лог)
        /// или ImpactWave отклонил запись (его ошибка в лог)
        /// </returns>
        /// <exception cref="ArgumentNullException">Черты нет</exception>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">Ключа нет среди объявлений</exception>
        public static bool AddToField(this TraitInstance trait, string key, long delta, in CapsuleContext context) =>
            Add(trait, key, delta, context.Metadata, context.Signature);

        /// <summary>Дописать изменение поля черты в фазе реакций — дополнение начатого изменения</summary>
        /// <param name="trait">Черта пакета</param>
        /// <param name="key">Ключ объявления поля</param>
        /// <param name="delta">Изменение ×100</param>
        /// <param name="context">Вход текущего кадра реакции</param>
        /// <returns>
        /// Записано (нулевое изменение — записывать нечего, тоже да); нет — вход не текущего кадра (ошибка пакета в лог)
        /// или ImpactWave отклонил запись — в фазе реакций накопитель поля нулевой (его ошибка в лог)
        /// </returns>
        /// <exception cref="ArgumentNullException">Черты нет</exception>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">Ключа нет среди объявлений</exception>
        public static bool AddToField(this TraitInstance trait, string key, long delta, in ReactionContext context) =>
            Add(trait, key, delta, context.Metadata, context.Signature);

        private static bool Add(TraitInstance instance, string key, long delta, CallMetadata metadata, object signature)
        {
            if (instance == null)
                throw new ArgumentNullException(nameof(instance));

            if (!CallMetadataController.TryGetCurrentFrame(out var current) || !ReferenceEquals(current, metadata))
            {
                TraitsTools.Error($"Запись в поле «{key}» черты {instance} не из текущего кадра.");
                return false;
            }

            var field = instance.GetTraitField(key).Field;
            return delta == 0 || field.AddAccumulator(delta, signature);
        }
    }
}
