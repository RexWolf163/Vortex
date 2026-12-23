using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.Core.DatabaseSystem.Model;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Описание черты — неизменяемая рабочая копия пресета в Database (одиночная запись): слот-список поведения,
    /// слот-список реакций и объявления полей. Логики — общие экземпляры для всех экземпляров черты: копия из пресета
    /// делается один раз при загрузке базы.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Описание берут только одиночной записью (<c>Database.GetRecord</c> / <c>GetRecords</c>): новая копия записи
    /// (<c>GetNewRecord</c>) дала бы свои логики и ломала бы общность.</item>
    /// <item>Свойства заполняет только перенос из пресета по одноимённым свойствам; имена и типы свойств пресета и записи
    /// меняются только вместе. Сеттеры базы — <c>protected</c>: закрытый сеттер базового класса перенос через наследника
    /// не видит и молча пропускает.</item>
    /// <item>Описание держит логики, но не вызывает их: выдачу логик основе ведёт экземпляр черты, модификаторы опрашивает
    /// контроллер модификаторов. Не сохраняется.</item>
    /// </list>
    /// </remarks>
    public abstract class TraitDefinition : Record
    {
        /// <summary>Слот-список поведения: логики основы и логики-модификаторы, в порядке слотов</summary>
        public SlotList Behaviour { get; protected set; }

        /// <summary>Слот-список реакций черты, в порядке слотов</summary>
        public SlotList Reactions { get; protected set; }

        /// <summary>Объявления управляемых полей черты</summary>
        public IReadOnlyList<FieldDeclaration> FieldDeclarations { get; protected set; }

        /// <summary>Описание не сохраняется</summary>
        public sealed override string GetDataForSave() => null;

        /// <summary>Описание не загружается из сохранения</summary>
        public sealed override void LoadFromSaveData(string data)
        {
        }
    }
}
