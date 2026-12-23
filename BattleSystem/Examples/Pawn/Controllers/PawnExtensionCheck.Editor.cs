#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.Pawn.Controllers
{
    /// <summary>
    /// Редакторская проверка типа расширения пешки: все волновые счётчики модели есть в списке, который она отдаёт.
    /// Проверяется новый экземпляр — такой, какой получает пешка, а не элемент ассета.
    /// </summary>
    public static class PawnExtensionCheck
    {
        private const BindingFlags AllDeclared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
                                                 BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>
        /// Нарушения списка волновых счётчиков у типа расширения; пусто — нарушений нет. Счётчики ищутся в полях модели и
        /// её базовых классов: сам счётчик, массив или список счётчиков. В словарях и вложенных объектах не ищутся —
        /// там им быть нельзя
        /// </summary>
        /// <param name="type">Тип расширения с конструктором без параметров</param>
        /// <exception cref="Exception">Исключение самой модели — вызывающему; в том числе пустое поле-коллекция</exception>
        public static IReadOnlyList<string> FindCounterProblems(Type type)
        {
            var model = (IPawnExtension)Activator.CreateInstance(type);
            var listed = model.GetWaveCounters();
            if (PawnExtensionRules.FindCounterListProblem(listed) is { } problem)
                return new[] { problem };

            var problems = new List<string>();
            var other = ((IPawnExtension)Activator.CreateInstance(type)).GetWaveCounters();
            if (listed.Any(other.Contains))
                problems.Add("волновой счётчик общий для разных пешек — создавайте его вместе с моделью");

            for (var current = type; current != null; current = current.BaseType)
                foreach (var field in current.GetFields(AllDeclared))
                    if (FindCounters(field, model).Any(counter => !listed.Contains(counter)))
                        problems.Add($"волнового счётчика из поля {field.Name} нет в списке");
            return problems;
        }

        /// <summary>Счётчики поля: сам счётчик или элементы коллекции счётчиков; прочие поля — пусто</summary>
        private static IEnumerable<ImpactCounter> FindCounters(FieldInfo field, IPawnExtension model)
        {
            if (field.FieldType == typeof(ImpactCounter))
                return new[] { (ImpactCounter)field.GetValue(model) };
            return typeof(IEnumerable<ImpactCounter>).IsAssignableFrom(field.FieldType)
                ? (IEnumerable<ImpactCounter>)field.GetValue(model)
                : Enumerable.Empty<ImpactCounter>();
        }
    }
}
#endif
