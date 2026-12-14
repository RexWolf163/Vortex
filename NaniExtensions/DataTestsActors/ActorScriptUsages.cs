using System;
using System.Collections.Generic;
using Naninovel;
using Naninovel.Commands;

namespace Vortex.NaniExtensions.DataTestsActors
{
    /// <summary>Вид актора, который проверяется: персонаж или фон</summary>
    internal enum ActorKind
    {
        Character,
        Background
    }

    /// <summary>
    /// Обращение сценария к актору: вид, id, облик (может быть пустым), команда и строка. Одно на каждое
    /// уникальное сочетание вида, id и облика в сценарии — по первой строке.
    /// </summary>
    internal readonly struct ActorUsage
    {
        public readonly ActorKind Kind;
        public readonly string Id;
        public readonly string Appearance;
        public readonly string Command;
        public readonly int Line;

        public ActorUsage(ActorKind kind, string id, string appearance, string command, int line)
        {
            Kind = kind;
            Id = id;
            Appearance = appearance;
            Command = command;
            Line = line;
        }
    }

    /// <summary>
    /// Сбор обращений к персонажам и фонам из команд сценария: <c>@char</c>, <c>@back</c> и автор реплики.
    /// Значения-выражения (<c>{…}</c>) и id-маски (<c>*</c>) пропускаются: их нельзя сверить без запуска.
    /// </summary>
    /// <remarks>
    /// <c>@hide</c>, <c>@show</c> и подобные не учитываются: их id может быть принтером, выбором или иным актором.
    /// </remarks>
    internal static class ActorScriptUsages
    {
        public static List<ActorUsage> Collect(Script script)
        {
            var usages = new List<ActorUsage>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var command in script.ExtractCommands())
            {
                var line = command.PlaybackSpot.Valid ? command.PlaybackSpot.LineNumber : 0;
                switch (command)
                {
                    case ModifyCharacter character:
                        Add(usages, seen, ActorKind.Character, CharacterId(character),
                            CharacterAppearance(character), "@char", line);
                        break;
                    case ModifyBackground background:
                        Add(usages, seen, ActorKind.Background, BackgroundId(background),
                            BackgroundAppearance(background), "@back", line);
                        break;
                    case PrintText print when Command.AssignedStatic(print.AuthorId):
                        Add(usages, seen, ActorKind.Character, print.AuthorId.Value, null, "автор реплики", line);
                        break;
                }
            }

            return usages;
        }

        private static void Add(List<ActorUsage> usages, HashSet<string> seen, ActorKind kind, string id,
            string appearance, string command, int line)
        {
            if (string.IsNullOrEmpty(id) || id.Contains("*"))
                return;
            if (!seen.Add($"{kind}|{id}|{appearance}"))
                return;
            usages.Add(new ActorUsage(kind, id, appearance, command, line));
        }

        // @char Id.Облик или id:Id; выражение — null
        private static string CharacterId(ModifyCharacter command)
        {
            if (Command.Assigned(command.Id))
                return command.Id.DynamicValue ? null : command.Id.Value;
            return Command.AssignedStatic(command.IdAndAppearance) ? command.IdAndAppearance.Name : null;
        }

        private static string CharacterAppearance(ModifyCharacter command)
        {
            if (Command.Assigned(command.Appearance))
                return command.Appearance.DynamicValue ? null : command.Appearance.Value;
            return Command.AssignedStatic(command.IdAndAppearance) ? command.IdAndAppearance.NamedValue : null;
        }

        // @back без id — главный фон
        private static string BackgroundId(ModifyBackground command)
        {
            if (Command.Assigned(command.Id))
                return command.Id.DynamicValue ? null : command.Id.Value;
            return BackgroundsConfiguration.MainActorId;
        }

        private static string BackgroundAppearance(ModifyBackground command)
        {
            if (Command.Assigned(command.Appearance))
                return command.Appearance.DynamicValue ? null : command.Appearance.Value;
            return Command.AssignedStatic(command.AppearanceAndTransition) ? command.AppearanceAndTransition.Name : null;
        }
    }
}
