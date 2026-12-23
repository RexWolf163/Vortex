namespace Vortex.Core.ImpactWaveSystem.Model.Runtime
{
    /// <summary>
    /// Неизменяемый список подписей инициаторов ветки от корня в виде узла «подпись + родитель».
    /// <see cref="Empty"/> — цепочка корневого кадра.
    /// </summary>
    internal sealed class ImpactChain
    {
        /// <summary>Пустая цепочка — у корневого кадра.</summary>
        internal static readonly ImpactChain Empty = new ImpactChain(null, null, 0);

        /// <summary>Подпись последнего инициатора ветки; у <see cref="Empty"/> — <c>null</c>.</summary>
        internal object Signature { get; }

        /// <summary>Цепочка без последнего инициатора; у <see cref="Empty"/> — <c>null</c>.</summary>
        internal ImpactChain Parent { get; }

        /// <summary>Число инициаторов — она же глубина кадра; у <see cref="Empty"/> — 0.</summary>
        internal int Length { get; }

        private ImpactChain(object signature, ImpactChain parent, int length)
        {
            Signature = signature;
            Parent = parent;
            Length = length;
        }

        /// <summary>Цепочка, продлённая подписью нового инициатора.</summary>
        internal ImpactChain With(object signature) => new ImpactChain(signature, this, Length + 1);

        /// <summary>
        /// Есть ли подпись среди инициаторов ветки. Сравнение — <see cref="object.Equals(object, object)"/>;
        /// подпись пустой цепочки не сравнивается.
        /// </summary>
        internal bool Contains(object signature)
        {
            for (var node = this; !ReferenceEquals(node, Empty); node = node.Parent)
                if (Equals(node.Signature, signature))
                    return true;
            return false;
        }
    }
}
