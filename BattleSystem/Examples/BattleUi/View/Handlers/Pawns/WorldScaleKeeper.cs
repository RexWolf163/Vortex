using UnityEngine;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Держит мировой масштаб объекта равным (1, 1, 1), каким бы ни был масштаб родителей: локальный масштаб — обратный
    /// мировому масштабу родителя по каждой оси.
    /// <list type="bullet">
    /// <item>Опрос — каждый кадр (Update). Масштаб пишется, только если отличается от текущего.</item>
    /// <item>Нулевой масштаб родителя по оси — эта ось не меняется (обратного нет).</item>
    /// <item>Знак масштаба родителя (отражение) компенсируется — объект не отражается.</item>
    /// <item>Под повёрнутым родителем с неравномерным масштабом мировой масштаб Unity — приближение
    /// (<see cref="Transform.lossyScale"/>), единица держится по нему.</item>
    /// </list>
    /// </summary>
    public class WorldScaleKeeper : MonoBehaviour
    {
        private void Update() => Apply();

        /// <summary>
        /// Выставить мировой масштаб (1, 1, 1)
        /// </summary>
        public void Apply()
        {
            var parent = transform.parent;
            var parentScale = parent != null ? parent.lossyScale : Vector3.one;
            var local = transform.localScale;
            var next = new Vector3(Inverse(parentScale.x, local.x), Inverse(parentScale.y, local.y),
                Inverse(parentScale.z, local.z));
            // Масштаб не изменился — transform не трогается
            if (next != local)
                transform.localScale = next;
        }

        private static float Inverse(float parent, float current) =>
            Mathf.Approximately(parent, 0f) ? current : 1f / parent;
    }
}
