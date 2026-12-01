using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.MaskSystem;
using Vortex.Sdk.BannersSystem.Bus;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.UI.PoolSystem;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.BannersSystem.Views
{
    /// <summary>
    /// Ротатор баннеров: снимок итогового набора на включении, фильтр масок, смена по таймеру, точки выбора.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Набор берётся на <c>OnEnable</c> и не меняется до <c>OnDisable</c> (ТЗ 1.8.5); новые данные сервера —
    /// при следующем включении.</item>
    /// <item>0 баннеров — корни скрыты; 1 — показ без таймера, точки скрыты; 2+ — смена по таймеру. Нажатие на точку
    /// выбирает баннер и откладывает автосмену на шаг × множитель. Включение — всегда с первого баннера.</item>
    /// <item>Текущий индекс, таймер и текущий ключ — состояние интерфейса ротатора (ТЗ 4: вьюшке запрещены только
    /// слияние, фильтр и проверка записи). Текущий ключ пишет только ротатор.</item>
    /// <item>Элементы пулов получают данные <c>[Banner, StringData текущий ключ, Action&lt;string&gt; выбор]</c>.</item>
    /// <item>Корни и пулы — дочерние объекты: ротатор не выключает сам себя.</item>
    /// </list>
    /// </remarks>
    public sealed class BannerRotatorView : MonoBehaviour
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeField, Tooltip("Пул баннеров: элемент — префаб с BannerItemView.")]
        private Pool banners;

        [SerializeField, Tooltip("Пул точек выбора: элемент — префаб с BannerDotView.")]
        private Pool dots;

        [SerializeField, Tooltip("Корень показа баннеров: скрыт, когда баннеров нет.")]
        private GameObject content;

        [SerializeField, Tooltip("Корень точек выбора: скрыт, когда баннеров меньше двух.")]
        private GameObject dotsRoot;

        [SerializeField, Tooltip("Шаг смены баннеров, секунды реального времени.")]
        private float step = 5f;

        [SerializeField, Tooltip("Пауза после ручного выбора: шаг × множитель.")]
        private float pauseMultiplier = 3f;

        [SerializeReference, InfoBox("Пустой список — фильтр выключен."),
         Tooltip("Белый список масок ключей: непустой — остаются баннеры, ключ которых совпал хотя бы с одной маской.")]
        private Mask[] white = new Mask[0];

        [SerializeReference, InfoBox("Пустой список — фильтр выключен."),
         Tooltip("Чёрный список масок ключей: непустой — убираются совпавшие. Сильнее белого.")]
        private Mask[] black = new Mask[0];

        private readonly List<Object> _owned = new();
        private IReadOnlyList<Banner> _set;
        private int _index;
        private StringData _current;

        private void Awake() => _current = new StringData(string.Empty, this);

        private void OnEnable()
        {
            _set = BannersBus.BuildSet(white, black, _owned);
            content.SetActive(_set.Count > 0);
            dotsRoot.SetActive(_set.Count > 1);
            if (_set.Count == 0)
                return;

            _index = 0;
            _current.Set(_set[0].Key, this);

            Action<string> select = Select;
            foreach (var banner in _set)
            {
                banners.AddItem(new object[] { banner, _current, select });
                if (_set.Count > 1)
                    dots.AddItem(new object[] { banner, _current, select });
            }

            if (_set.Count > 1)
                TimeController.Call(Next, step, this);
        }

        private void OnDisable()
        {
            TimeController.RemoveCall(this);
            banners.Clear();
            dots.Clear();
            content.SetActive(false);
            dotsRoot.SetActive(false);
            BannersBus.Release(_owned);
            _set = null;
        }

        private void Next()
        {
            _index = (_index + 1) % _set.Count;
            TimeController.Call(Next, step, this);
            _current.Set(_set[_index].Key, this);
        }

        private void Select(string key)
        {
            for (var i = 0; i < _set.Count; i++)
            {
                if (!string.Equals(_set[i].Key, key, StringComparison.Ordinal))
                    continue;
                _index = i;
                TimeController.Call(Next, step * pauseMultiplier, this);
                _current.Set(key, this);
                return;
            }
        }

#if UNITY_EDITOR
        /// <summary>Самопроверка: пустые элементы и невалидные маски белого и чёрного списков (ТЗ 1.7).</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            CheckMasks(issues, nameof(white), white);
            CheckMasks(issues, nameof(black), black);
            return issues;
        }

        private static void CheckMasks(List<SelfCheckIssue> issues, string field, Mask[] masks)
        {
            for (var i = 0; i < masks.Length; i++)
            {
                if (masks[i] == null)
                {
                    issues.Add(new SelfCheckIssue($"{field}[{i}]", SelfCheckIssueKind.Error, "маска не задана."));
                    continue;
                }

                var validation = masks[i].Validate();
                if (!validation.IsValid)
                    issues.Add(new SelfCheckIssue($"{field}[{i}]", SelfCheckIssueKind.Error,
                        $"маска невалидна: {validation.Message}"));
            }
        }
#endif
    }
}
