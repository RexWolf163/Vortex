using Naninovel;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.NaniExtensions.SaveSystem
{
    /// <summary>
    /// Перевод переменных Naninovel между тремя формами: переменная Naninovel (<see cref="CustomVariable"/>), элемент
    /// сейва (<see cref="NaniSaveVariable"/>) и реактив <see cref="NaniStateData"/>. Значение читается только по
    /// его виду: <see cref="CustomVariableValue"/> бросает на чужом виде.
    /// </summary>
    internal static class NaniSaveVariableConverter
    {
        /// <summary>Переменная Naninovel → элемент сейва. <c>null</c>-строка становится пустой</summary>
        internal static NaniSaveVariable ToSave(CustomVariable variable)
        {
            var value = variable.Value;
            var result = new NaniSaveVariable { Name = variable.Name ?? string.Empty };
            switch (value.Type)
            {
                case CustomVariableValueType.Numeric:
                    result.ValueKind = NaniSaveVariable.KindNumber;
                    result.NumberValue = value.Number;
                    break;
                case CustomVariableValueType.Boolean:
                    result.ValueKind = NaniSaveVariable.KindBoolean;
                    result.BooleanValue = value.Boolean;
                    break;
                default:
                    result.ValueKind = NaniSaveVariable.KindString;
                    result.StringValue = value.String ?? string.Empty;
                    break;
            }

            return result;
        }

        /// <summary>
        /// Элемент сейва → переменная Naninovel. Область видимости выводится из имени так же, как это делает Naninovel
        /// (<see cref="CustomVariablesConfiguration.HasGlobalPrefix"/>). <c>null</c>-элемент, пустое имя или неизвестный
        /// вид — ошибка в лог и <c>false</c>.
        /// </summary>
        internal static bool TryToNani(NaniSaveVariable saved, out CustomVariable variable)
        {
            variable = default;
            if (saved == null || string.IsNullOrEmpty(saved.Name))
            {
                Debug.LogError("[NaniSaveVariableConverter] Переменная сейва без имени — пропущена.");
                return false;
            }

            CustomVariableValue value;
            switch (saved.ValueKind)
            {
                case NaniSaveVariable.KindString:
                    value = new CustomVariableValue(saved.StringValue ?? string.Empty);
                    break;
                case NaniSaveVariable.KindNumber:
                    value = new CustomVariableValue((float)saved.NumberValue);
                    break;
                case NaniSaveVariable.KindBoolean:
                    value = new CustomVariableValue(saved.BooleanValue);
                    break;
                default:
                    Debug.LogError($"[NaniSaveVariableConverter] Переменная сейва «{saved.Name}»: неизвестный вид " +
                                   $"«{saved.ValueKind}» — пропущена.");
                    return false;
            }

            var scope = CustomVariablesConfiguration.HasGlobalPrefix(saved.Name)
                ? CustomVariableScope.Global
                : CustomVariableScope.Local;
            variable = new CustomVariable(saved.Name, scope, value);
            return true;
        }

        /// <summary>Значение Naninovel → реактив <see cref="NaniStateData"/>. <c>null</c>-строка становится пустой</summary>
        internal static IReactiveData ToReactive(CustomVariableValue value)
        {
            switch (value.Type)
            {
                case CustomVariableValueType.Numeric:
                    return new FloatData(value.Number);
                case CustomVariableValueType.Boolean:
                    return new BoolData(value.Boolean);
                default:
                    return new StringData(value.String ?? string.Empty);
            }
        }

        /// <summary>Реактив <see cref="NaniStateData"/> → значение Naninovel. Иной тип реактива — <c>false</c> без лога, как и раньше</summary>
        internal static bool TryFromReactive(IReactiveData reactive, out CustomVariableValue value)
        {
            switch (reactive)
            {
                case StringData stringValue:
                    value = new CustomVariableValue(stringValue.Value);
                    return true;
                case FloatData floatValue:
                    value = new CustomVariableValue(floatValue.Value);
                    return true;
                case BoolData boolValue:
                    value = new CustomVariableValue(boolValue.Value);
                    return true;
                default:
                    value = default;
                    return false;
            }
        }
    }
}
