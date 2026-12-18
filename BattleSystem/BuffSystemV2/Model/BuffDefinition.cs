using System;
using System.Collections.Generic;
using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.BuffSystemV2.Model.Enums;
using Vortex.Core.DatabaseSystem.Model;

namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Описание баффа — неизменяемая рабочая копия пресета в базе данных (одиночная запись): логики слот-списка, правило
    /// стэкинга, поведение вне боя; после построения — несохраняемая ссылка на построенное описание. Логики — общие
    /// экземпляры для всех наложений баффа (копия из пресета делается один раз при загрузке базы).
    /// </summary>
    /// <remarks>
    /// Описание берут только через <c>Database.GetRecord</c>: новая копия записи (<c>GetNewRecord</c>) дала бы свои
    /// логики и ломала бы общность. Иконка, имя и текст описания — унаследованные свойства записи. Не сохраняется.
    /// Неизменяемо после построения; построение ведут правила баффов.
    /// </remarks>
    public sealed class BuffDefinition : Record
    {
        private BuiltBuffDefinition _built;

        /// <summary>Логики слот-списка в порядке слотов</summary>
        public IReadOnlyList<BuffLogic> Logics { get; private set; }

        /// <summary>Поведение при наложении того же пресета на носитель, где он уже висит</summary>
        public StackBehavior StackBehavior { get; private set; }

        /// <summary>Поведение вне боя; null — обнуление</summary>
        public BuffOutOfBattleLogic OutOfBattle { get; private set; }

        /// <summary>Описание построено</summary>
        public bool IsBuilt => _built != null;

        /// <summary>Построенное описание; до построения — null</summary>
        internal BuiltBuffDefinition Built => _built;

        /// <summary>
        /// Присвоить построенное описание целиком
        /// </summary>
        /// <exception cref="ArgumentNullException">Построенное — null</exception>
        /// <exception cref="InvalidOperationException">Описание уже построено</exception>
        internal void SetBuilt(BuiltBuffDefinition built)
        {
            if (built == null)
                throw new ArgumentNullException(nameof(built));
            if (_built != null)
                throw new InvalidOperationException($"Описание баффа «{Name}» уже построено.");
            _built = built;
        }

        /// <summary>Описание не сохраняется</summary>
        public override string GetDataForSave() => null;

        /// <summary>Описание не загружается из сохранения</summary>
        public override void LoadFromSaveData(string data)
        {
        }
    }
}
