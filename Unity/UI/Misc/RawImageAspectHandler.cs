using UnityEngine;
using UnityEngine.UI;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Unity.UI.Misc
{
    /// <summary>
    /// Выставляет <see cref="AspectRatioFitter.aspectRatio"/> по пропорциям текстуры <see cref="RawImage"/>
    /// с учётом её <see cref="RawImage.uvRect"/> (ширина / высота показываемой области).
    /// <list type="bullet">
    /// <item>Пересчёт — на включении и по событиям графики: смена текстуры (материал помечен изменённым) и смена
    /// <c>uvRect</c> (вершины помечены изменёнными); опроса каждый кадр нет.</item>
    /// <item>Текстуры нет или у неё нулевая высота — пропорция не меняется.</item>
    /// <item>Режим вписывания (<see cref="AspectRatioFitter.aspectMode"/>) задаётся на самом фиттере.</item>
    /// <item>Работает и в редакторе (<see cref="ExecuteAlways"/>).</item>
    /// </list>
    /// </summary>
    [ExecuteAlways]
    public class RawImageAspectHandler : MonoBehaviour
    {
        [SerializeField, AutoLink] private RawImage rawImage;

        [SerializeField, AutoLink] private AspectRatioFitter fitter;

        private void OnEnable()
        {
            rawImage.RegisterDirtyMaterialCallback(Refresh);
            rawImage.RegisterDirtyVerticesCallback(Refresh);
            Refresh();
        }

        private void OnDisable()
        {
            rawImage.UnregisterDirtyMaterialCallback(Refresh);
            rawImage.UnregisterDirtyVerticesCallback(Refresh);
        }

        /// <summary>
        /// Пересчитать пропорцию по текущей текстуре и <c>uvRect</c>
        /// </summary>
        public void Refresh()
        {
            var texture = rawImage.texture;
            if (texture == null)
                return;

            var uv = rawImage.uvRect;
            var height = texture.height * Mathf.Abs(uv.height);
            if (height <= 0f)
                return;

            var ratio = texture.width * Mathf.Abs(uv.width) / height;
            if (!Mathf.Approximately(fitter.aspectRatio, ratio))
                fitter.aspectRatio = ratio;
        }
    }
}
