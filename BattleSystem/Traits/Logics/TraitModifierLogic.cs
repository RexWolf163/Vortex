using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Logics
{
    /// <summary>
    /// Логика-модификатор списка поведения черты: точка вызова — дописать модификаторы параметра по ключу параметра и
    /// черте. Какие модификаторы отдать — решение конкретного наследника.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Держатель — пресет черты (список поведения); исполнитель — контроллер модификаторов пакета, когда основа
    /// спрашивает модификаторы у черты в статусе «действует». Изменяемого состояния и инициализации у логики нет.</item>
    /// <item>Логика отдаёт только данные: команды пешек и сбор модификаторов (в том числе через черту как источник
    /// модификаторов) ей запрещены — повторный вход отказывает весь сбор. Значения пешки читаются через владельца
    /// черты.</item>
    /// <item>Автор каждого модификатора — сама черта; ключ — запрошенный ключ параметра.</item>
    /// <item>Виды обращения у логики-модификатора не объявляются.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public abstract class TraitModifierLogic : SlotLogic
    {
        /// <summary>Дописать модификаторы параметра в буфер</summary>
        /// <param name="parameterKey">Ключ запрошенного параметра</param>
        /// <param name="trait">Черта (только чтение); она же автор модификаторов</param>
        /// <param name="buffer">Буфер вызывающего; только дописывать в конец</param>
        protected internal abstract void AddModifiers(string parameterKey, TraitInstance trait, List<Modifier> buffer);
    }
}
