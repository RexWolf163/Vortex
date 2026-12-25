using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Ведомая точка: пока включена, каждый кадр ставит свой объект в мировую позицию хозяина (<see cref="PointMaster"/>)
    /// — сразу, без твина. Хозяин — <see cref="PointMaster"/> в хранилище <see cref="source"/> (ищется при каждом опросе,
    /// так что подмена хозяина через <c>AddData</c> подхватывается без событий хранилища). Хозяина нет — объект стоит
    /// на месте.
    /// <list type="bullet">
    /// <item>Опрос — в LateUpdate (раскладки слотов к этому моменту применены прошлым кадром) и сразу при включении.
    /// Позиция пишется, только если отличается от текущей: стоящая пешка transform и канвас не трогает.</item>
    /// <item>Ставится на корень пешки: пешка живёт в общем слое, а не в слоте.</item>
    /// </list>
    /// </summary>
    public class PointSlave : MonoBehaviour
    {
        /// <summary>
        /// Хранилище, в котором лежит ссылка на хозяина
        /// </summary>
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour source;

        private IDataStorage _storage;
        private IDataStorage Storage => _storage ??= source as IDataStorage;

        private void OnEnable() => Follow();

        private void LateUpdate() => Follow();

        /// <summary>
        /// Встать в позицию хозяина; хозяина нет или объект уже на месте — ничего (transform не трогается)
        /// </summary>
        public void Follow()
        {
            var master = Storage?.GetData<PointMaster>();
            if (master == null)
                return;
            var position = master.Position;
            if (transform.position != position)
                transform.position = position;
        }
    }
}
