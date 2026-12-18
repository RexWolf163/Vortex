using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.BuffSystemV2.Model.Enums;
using Vortex.Unity.DatabaseSystem.Presets;

namespace Vortex.BattleSystem.BuffSystemV2.Presets
{
    /// <summary>
    /// Пресет баффа — описание вида баффа от дизайнера: стандартные поля записи (из базы), слот-список логик, правило
    /// стэкинга и слот «поведение вне боя». Рабочая копия — одиночная запись <see cref="BuffDefinition"/>.
    /// </summary>
    /// <remarks>
    /// Перенос в запись — <c>CopyFrom</c> по совпадению имён публичных свойств без учёта регистра: свойства
    /// <see cref="Logics"/>, <see cref="StackBehavior"/>, <see cref="OutOfBattle"/> переименовывать только вместе с
    /// одноимёнными свойствами записи и с тем же типом; других публичных свойств у пресета нет (иначе совпадение имени
    /// с записью молча её перезапишет). Имена полей <c>logics</c>, <c>stackBehavior</c>, <c>outOfBattle</c> заморожены —
    /// по ним работает импорт баланса. Тип записи — одиночная (логики описания общие для экземпляров). Самопроверка и
    /// её показ в инспекторе, подсказки стэкинга и поведения вне боя, принуждение одиночности и выдача id слотов — в
    /// редакторной части пресета (<c>BuffDefinitionPreset.SelfCheck.cs</c>); имена её методов в атрибутах полей —
    /// строками.
    /// </remarks>
    [CreateAssetMenu(fileName = "BuffDefinition", menuName = "Database/Battle/Buff Definition")]
    public sealed partial class BuffDefinitionPreset : RecordPreset<BuffDefinition>
    {
        [SerializeReference, HideReferenceObjectPicker]
        private BuffLogic[] logics = new BuffLogic[0];

        [SerializeField, InfoBox("$StackBehaviorHint")]
        private StackBehavior stackBehavior = StackBehavior.Stack;

        [SerializeReference, HideLabel, InfoBox("$OutOfBattleHint")]
        private BuffOutOfBattleLogic outOfBattle;

        /// <summary>Логики слот-списка в порядке слотов — сам сериализуемый массив (переносится глубокой копией)</summary>
        public IReadOnlyList<BuffLogic> Logics => logics;

        /// <summary>Поведение при наложении того же пресета на носитель, где он уже висит</summary>
        public StackBehavior StackBehavior => stackBehavior;

        /// <summary>Поведение вне боя; null — обнуление</summary>
        public BuffOutOfBattleLogic OutOfBattle => outOfBattle;
    }
}
