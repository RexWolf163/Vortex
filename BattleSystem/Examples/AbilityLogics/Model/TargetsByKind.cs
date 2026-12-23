using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Цели способности по видам: один вид — одна строка. Допустимые это цели или определённые, говорят данные, в
    /// которых они лежат.
    /// </summary>
    public sealed class TargetsByKind
    {
        private readonly Dictionary<Type, TargetGroup> _byKind;

        /// <summary>Цели по видам</summary>
        /// <param name="groups">Строки; копируются</param>
        /// <exception cref="ArgumentNullException">Нет списка</exception>
        /// <exception cref="ArgumentException">Пустая строка или повтор вида</exception>
        internal TargetsByKind(IReadOnlyList<TargetGroup> groups)
        {
            if (groups == null)
                throw new ArgumentNullException(nameof(groups));
            _byKind = new Dictionary<Type, TargetGroup>(groups.Count);
            var copy = new List<TargetGroup>(groups.Count);
            foreach (var group in groups)
            {
                if (group == null)
                    throw new ArgumentException("Цели по видам: пустая строка.", nameof(groups));
                if (!_byKind.TryAdd(group.Kind, group))
                    throw new ArgumentException($"Цели по видам: вид {group.Kind.Name} повторяется.", nameof(groups));
                copy.Add(group);
            }

            Groups = new ReadOnlyCollection<TargetGroup>(copy);
        }

        /// <summary>Строки в порядке передачи</summary>
        public IReadOnlyList<TargetGroup> Groups { get; }

        /// <summary>
        /// Строка вида. Строки нет и строка пуста — разные ответы: первое значит, что вид не определяли, второе — что он
        /// никого не нашёл
        /// </summary>
        /// <param name="kind">Точный тип вида цели</param>
        /// <param name="group">Строка; null — вида нет</param>
        public bool TryGet(Type kind, out TargetGroup group) => _byKind.TryGetValue(kind, out group);
    }
}
