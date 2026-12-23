using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.Battle.Abstractions
{
    /// <summary>
    /// Логика броска — случайность боя: по входу считает результат, ведёт зерно и журнал бросков. Элемент слота
    /// настроек боя: проект меняет и схему броска, и сам генератор. Вызывает её только бой.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Смысл входа свободный: его задаёт <see cref="Description"/>. Формулы, которые бросают, сверяются с
    /// описанием выбранной логики.</item>
    /// <item>Бросок синхронен и атомарен: результат считается целиком, затем в журнал добавляется одна запись.
    /// Недопустимый вход — исключение, записи нет.</item>
    /// <item>Зерно и журнал заперты ключом логики и генератора; зерно никому, кроме модели бросков, не отдаётся. К
    /// шинам и модели боя логика не обращается.</item>
    /// <item>Состояние (генератор, журнал) живёт в несохраняемых полях наследника и создаётся заново каждым запуском;
    /// бросок до запуска — исключение.</item>
    /// <item>Наследник: свой атрибут <c>[Serializable]</c> (не наследуется) и конструктор без параметров. Слот хранит
    /// наследника по сборке, пространству имён и имени типа: переименование или перенос — только с
    /// <c>[MovedFrom]</c>, иначе слот в ассете станет пустым. Под IL2CPP наследник помечается <c>[Preserve]</c>: на
    /// него ссылаются только сериализованные данные.</item>
    /// </list>
    /// </remarks>
    [Serializable, HideReferenceObjectPicker, ClassLabel("$LogicTitle")]
    public abstract partial class RollLogic
    {
        /// <summary>Пустая логика для наследника</summary>
        protected RollLogic()
        {
        }

        /// <summary>Что означает вход и каким бывает результат — для инспектора и авторов формул</summary>
        public abstract string Description { get; }

        /// <summary>Запуск со случайным зерном</summary>
        /// <param name="journal">Прежние записи журнала; новый бой — пусто</param>
        /// <returns>Новая модель бросков</returns>
        public abstract RollData Init(IReadOnlyList<RollRecord> journal);

        /// <summary>Запуск с заданного зерна: отладочный бой или продолжение ряда после загрузки</summary>
        /// <param name="seed">Зерно; допустимо любое</param>
        /// <param name="journal">Прежние записи журнала; новый бой — пусто</param>
        /// <returns>Новая модель бросков</returns>
        public abstract RollData Init(int seed, IReadOnlyList<RollRecord> journal);

        /// <summary>Бросок</summary>
        /// <param name="input">Вход; смысл чисел — в <see cref="Description"/></param>
        /// <returns>Результат броска</returns>
        public abstract byte Roll(ReadOnlySpan<byte> input);
    }
}
