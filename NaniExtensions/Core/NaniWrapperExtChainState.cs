using System.Collections.Generic;
using System.Linq;
using Naninovel;

namespace Vortex.NaniExtensions.Core
{
    /// <summary>
    /// Состояние цепочки сценариев (<see cref="NaniChainState"/>): единственная точка записи — замена экземпляра
    /// целиком внутри шлюза <see cref="PlayScript"/> и сброс. Поля по одному не меняются.
    /// </summary>
    public static partial class NaniWrapper
    {
        /// <summary>Состояние идущей цепочки; заменяется целиком (<see cref="ReplaceChain"/>, <see cref="ResetChain"/>)</summary>
        private static NaniChainState _chain = new();

        /// <summary>
        /// Корень цепочки сценариев: путь, с которым последний раз запускали сценарий через шлюз
        /// <see cref="PlayScript"/>. Переходы <c>@goto</c>/<c>@gosub</c>/<c>@return</c> (в том числе из выбора) корень не
        /// меняют — сценарии, куда они увели, считаются продолжением той же цепочки. <c>null</c> — цепочки нет:
        /// сбрасывается при новой игре, загрузке, выходе из сессии и подтверждённой остановке цепочки (до
        /// <see cref="OnNaniStop"/>).
        /// </summary>
        /// <remarks>
        /// Запуски мимо шлюза (<c>LoadAndPlay</c> напрямую — инструменты редактора, меню Naninovel, консоль) корень не
        /// меняют и неотличимы от перехода: для корня они вне модели. Значение говорит, чем запущена цепочка, а не что
        /// играет сейчас — играет ли что-то, смотреть <see cref="NaniIsPlaying"/>.
        /// </remarks>
        public static string ChainRootScript => _chain.RootScript;

        /// <summary>
        /// Поставить состояние новой цепочки одним присваиванием. Без флага источник и переменные старта пусты, что бы
        /// ни передали; <c>null</c>-GUID — пусто, <c>null</c>-переменные — пустой список. Переменные копируются.
        /// </summary>
        /// <param name="root">Путь, которым запущена цепочка</param>
        /// <param name="resumable">Запуск с сохранением позиции</param>
        /// <param name="sourceQuestGuid">GUID квеста-источника; пусто — источника-квеста нет</param>
        /// <param name="sourceWaitStopOrdinal">Номер ловящей корень <c>WaitStop</c> среди <c>WaitStop</c> квеста; −1 — нет</param>
        /// <param name="startVariables">Переменные Naninovel на момент запуска цепочки</param>
        private static void ReplaceChain(string root, bool resumable, string sourceQuestGuid,
            int sourceWaitStopOrdinal, IReadOnlyList<CustomVariable> startVariables)
        {
            _chain = new NaniChainState
            {
                RootScript = root,
                IsResumable = resumable,
                SourceQuestGuid = resumable ? sourceQuestGuid ?? string.Empty : string.Empty,
                SourceWaitStopOrdinal = resumable ? sourceWaitStopOrdinal : -1,
                StartVariables = resumable && startVariables != null
                    ? startVariables.ToArray()
                    : new CustomVariable[0],
            };
        }

        /// <summary>
        /// Состояние цепочки, запущенной с сохранением позиции, одним чтением (экземпляр между <c>await</c> может
        /// смениться — поля берутся из одного). <c>false</c> — цепочки нет или она без сохранения позиции; тогда
        /// <c>null</c>, пусто, −1 и пустой список.
        /// </summary>
        public static bool TryGetResumableChain(out string root, out string sourceQuestGuid,
            out int sourceWaitStopOrdinal, out IReadOnlyList<CustomVariable> startVariables)
        {
            var chain = _chain;
            if (chain.RootScript == null || !chain.IsResumable)
            {
                root = null;
                sourceQuestGuid = string.Empty;
                sourceWaitStopOrdinal = -1;
                startVariables = new CustomVariable[0];
                return false;
            }

            root = chain.RootScript;
            sourceQuestGuid = chain.SourceQuestGuid;
            sourceWaitStopOrdinal = chain.SourceWaitStopOrdinal;
            startVariables = chain.StartVariables;
            return true;
        }

        /// <summary>Снять состояние цепочки: цепочки нет</summary>
        private static void ResetChain() => _chain = new NaniChainState();
    }
}
