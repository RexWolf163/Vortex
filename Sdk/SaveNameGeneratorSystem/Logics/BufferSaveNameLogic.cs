using System;
using Vortex.Sdk.SaveNameGeneratorSystem.Buffer;

namespace Vortex.Sdk.SaveNameGeneratorSystem.Logics
{
    /// <summary>
    /// Имя из буфера (<see cref="SaveNameBuffer"/>): строка, заданная вёрсткой или кодом. Буфер пуст — правило
    /// не применимо.
    /// </summary>
    [Serializable]
    public sealed class BufferSaveNameLogic : SaveNameLogic
    {
        public override string GetName() => SaveNameBuffer.Value;
    }
}
