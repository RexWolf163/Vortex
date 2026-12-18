using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Model;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Правило свёртки набора множителей (шкала 10⁶) в одно произведение: нижняя граница 0 каждого множителя
    /// (отклонение О-51), сортировка вставками по значению на месте в заимствованном буфере, последовательное
    /// нормализованное умножение (отклонения О-3, О-52). Итог не зависит от порядка поступления множителей (И-П3).
    /// </summary>
    /// <remarks>
    /// Откуда множители (накопитель или лист пересчёта) и округления до шага цели здесь нет. Без выделений памяти и
    /// без лямбд. Переполнение — <see cref="System.OverflowException"/>.
    /// </remarks>
    internal static class MultiplierFold
    {
        /// <summary>
        /// Свернуть все множители буфера в произведение. Буфер переставляется и множители меньше 0 заменяются на 0 — на
        /// месте
        /// </summary>
        /// <param name="buffer">Заимствованный буфер множителей в шкале 10⁶</param>
        /// <returns>Произведение в шкале 10⁶; пустой буфер — <see cref="FixedPoint.IdentityProduct"/></returns>
        internal static long Fold(List<long> buffer)
        {
            var count = buffer.Count;
            for (var i = 0; i < count; i++)
                if (buffer[i] < 0)
                    buffer[i] = 0;

            for (var i = 1; i < count; i++)
            {
                var value = buffer[i];
                var j = i - 1;
                while (j >= 0 && buffer[j] > value)
                {
                    buffer[j + 1] = buffer[j];
                    j--;
                }

                buffer[j + 1] = value;
            }

            var product = FixedPoint.IdentityProduct;
            for (var i = 0; i < count; i++)
                product = FixedPoint.MultiplyProduct(product, buffer[i]);
            return product;
        }
    }
}
