using Vortex.Sdk.Core.GameCore;

namespace Vortex.NaniExtensions.CutsceneSystem
{
    /// <summary>
    /// Катсцена в сейве: какая катсцена была открыта и на каком узле графа в момент запроса сохранения. Пишется
    /// только на запросе сохранения (<see cref="CutsceneSaveController"/>), события показа её не меняют — загруженные
    /// значения доживают до восстановления сцены Naninovel, где по ним катсцена открывается заново.
    /// Пустой <see cref="Key"/> — катсцены не было.
    /// </summary>
    /// <remarks>
    /// Часть формата сейва: переименование типа, namespace, сборки или свойства и смена типа свойства — только через
    /// <c>SaveReactor</c>; добавление и удаление свойств совместимы.
    /// </remarks>
    public sealed class CutsceneSaveData : GameModel.IGameData
    {
        /// <summary>Ключ катсцены в индексе оркестратора; пусто — катсцены не было</summary>
        public string Key { get; internal set; } = string.Empty;

        /// <summary>Имя текущего узла графа; пусто — катсцена ещё загружалась (откроется со стартового узла)</summary>
        public string Node { get; internal set; } = string.Empty;
    }
}
