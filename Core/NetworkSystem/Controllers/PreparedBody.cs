using System.Collections.Generic;
using Vortex.Core.NetworkSystem.Driver;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Итог подготовки тела запроса: сегменты в порядке отправки, <c>Content-Type</c>, размер в памяти.
    /// </summary>
    internal sealed class PreparedBody
    {
        private static readonly BodySegment[] NoSegments = new BodySegment[0];

        /// <summary>Запрос без тела.</summary>
        internal static readonly PreparedBody Empty = new(NoSegments, null, 0L);

        /// <summary>Сегменты тела в порядке отправки: байты или файл.</summary>
        public IReadOnlyList<BodySegment> Segments { get; }

        /// <summary><c>Content-Type</c> тела. <c>null</c> — тела нет.</summary>
        public string ContentType { get; }

        /// <summary>Размер сегментов в памяти, байты. Файловые сегменты не учитываются.</summary>
        public long MemorySize { get; }

        /// <summary>Тело — форма «имя=значение&amp;…»: в логе значения скрываемых полей заменяются.</summary>
        public bool IsForm { get; }

        /// <summary>Создать итог подготовки тела.</summary>
        internal PreparedBody(IReadOnlyList<BodySegment> segments, string contentType, long memorySize,
            bool isForm = false)
        {
            Segments = segments;
            ContentType = contentType;
            MemorySize = memorySize;
            IsForm = isForm;
        }
    }
}
