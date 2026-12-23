using System;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Формат сохранения боя: снимок → строка (сериализация и сжатие) и строка → снимок с проверкой снимка целиком.
    /// Общий узел приёма снимка при загрузке игры и старта из строки. Состояния и переходов нет.
    /// </summary>
    internal static class BattleSnapshotCodec
    {
        /// <summary>Строка снимка</summary>
        /// <param name="snapshot">Снимок</param>
        internal static string Write(BattleSnapshot snapshot) => snapshot.SerializeProperties().Compress();

        /// <summary>
        /// Снимок из строки с проверкой целиком: записи есть и не пусты, состояние пешки задано, этап — «бой» с
        /// победителем −1 или «конец игры» с победителем 0 или 1, стороны 0 и 1, номера подряд с 0, сторона 0 первой,
        /// журнал бросков есть и записи в нём не пусты
        /// </summary>
        /// <param name="text">Строка снимка</param>
        /// <param name="problem">Почему строка битая; null — снимок корректен</param>
        /// <returns>Снимок; null — строка битая</returns>
        internal static BattleSnapshot Read(string text, out string problem)
        {
            BattleSnapshot snapshot;
            try
            {
                snapshot = string.IsNullOrEmpty(text)
                    ? null
                    : text.Decompress()?.DeserializeProperties<BattleSnapshot>();
            }
            catch (Exception exception)
            {
                problem = $"строка снимка не читается: {exception.Message}";
                return null;
            }

            problem = snapshot == null ? "строка снимка пуста или не разбирается" : Check(snapshot);
            return problem == null ? snapshot : null;
        }

        private static string Check(BattleSnapshot snapshot)
        {
            var entries = snapshot.Entries;
            if (entries == null)
                return "в снимке нет хранилища записей";
            if (snapshot.State == BattleState.Battle && snapshot.Winner != BattleData.NoWinner)
                return $"в «бою» победитель {snapshot.Winner}, а нужен {BattleData.NoWinner}";
            if (snapshot.State == BattleState.EndGame && snapshot.Winner != 0 && snapshot.Winner != 1)
                return $"в «конце игры» победитель {snapshot.Winner}, а нужен 0 или 1";
            if (snapshot.State != BattleState.Battle && snapshot.State != BattleState.EndGame)
                return $"этап снимка «{snapshot.State}» — не «бой» и не «конец игры»";

            var journal = snapshot.Journal;
            if (journal == null)
                return "в снимке нет журнала бросков";
            for (var i = 0; i < journal.Count; i++)
                if (journal[i] == null)
                    return $"запись {i} журнала бросков пуста";

            var sideOneStarted = false;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry == null)
                    return $"запись {i} пуста";
                if (entry.PawnState == null)
                    return $"у записи {i} нет состояния пешки";
                if (entry.Number != i)
                    return $"у записи {i} номер {entry.Number}";
                if (entry.Side != 0 && entry.Side != 1)
                    return $"у записи {i} сторона {entry.Side}";
                if (entry.Side == 1)
                    sideOneStarted = true;
                else if (sideOneStarted)
                    return $"запись {i} стороны 0 идёт после записей стороны 1";
            }

            return null;
        }
    }
}
