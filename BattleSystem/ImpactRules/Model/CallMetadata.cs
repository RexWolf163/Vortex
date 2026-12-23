using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Метаданные кадра: вход капсулы пешки и реакций — что исполнять, с кем, в каком действии и в какой цепочке корней —
    /// и журнал кадра, канал между логиками этого кадра.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Вход — общая часть (действие, цепочка подписей, приёмник фактов, фаза) и часть исполнителя (исполнитель,
    /// вид, фактические цели): задаёт основа при постановке, дальше неизменен.</item>
    /// <item>Журнал кадра — одноразовые записи: только добавляются логиками своего кадра через помощник основы, не
    /// меняются и не удаляются. Первая запись — вид расчёта (<see cref="JournalTags.CalculationKind"/>), за ней — данные
    /// исполнителя постановки, если они есть (<see cref="JournalTags.PlacementData"/>). Журнал — не отчёт: числа идут полями ImpactWave, события наружу —
    /// фактами.</item>
    /// </list>
    /// В пределах кадра — один объект на капсулу и все реакции. В сохранение не попадает; метаданные корня периферия
    /// получает через ссылку на корень и может передать их или их часть в новый корень командой вне логик.
    /// </remarks>
    public sealed class CallMetadata
    {
        internal CallMetadata()
        {
            Journal = JournalRecords.AsReadOnly();
        }

        /// <summary>Цепочка подписей от первого корня цепочки корней</summary>
        public IReadOnlyList<Signature> Chain { get; internal set; }

        /// <summary>Приёмник фактов; может отсутствовать. Факт пишет логика своего кадра через <c>metadata.RecordFact(fact)</c></summary>
        internal IFactSink FactSink { get; set; }

        /// <summary>Фаза — для основы непрозрачна</summary>
        public object Phase { get; internal set; }

        /// <summary>Исполнитель — носитель логик; может отсутствовать (ошибка постановки)</summary>
        public ILogicCarrier Executor { get; internal set; }

        /// <summary>Вид обращения</summary>
        public string CallKind { get; internal set; }

        /// <summary>
        /// Подпись исполнителя: исполнитель и вид обращения; без исполнителя автор — носитель основы. Ею подписан корень
        /// в цепочке и записи логик капсулы
        /// </summary>
        internal Signature ExecutorSignature { get; set; }

        /// <summary>Фактические цели — подмножество доступных пешек</summary>
        public IReadOnlyList<BasePawn> ActualTargets { get; internal set; }

        /// <summary>Журнал кадра — записи в порядке добавления, только чтение</summary>
        public IReadOnlyList<JournalRecord> Journal { get; }

        /// <summary>
        /// Корень, к которому относится кадр (через него — действие); переносится в дочерние кадры, новый корень
        /// получает свой. Задаёт только сборка метаданных в помощнике основы. Логика получает корень из своего контекста
        /// (<c>context.Root</c>)
        /// </summary>
        internal RootView Root { get; set; }

        /// <summary>Записи журнала; дописывает только помощник журнала основы</summary>
        internal List<JournalRecord> JournalRecords { get; } = new();

        /// <summary>Действие, к которому относится корень или кадр; хранит ссылка на корень — здесь только чтение через неё</summary>
        internal BattleAction Action => Root?.Action;
    }
}
