using HarmonyLib;
using Marioalexsan.Multitool.API.Command;
using System.Reflection.Emit;
using System.Text;

namespace Marioalexsan.Multitool.API.Command.Patches;

[HarmonyPatch(typeof(ChatBehaviour), nameof(ChatBehaviour.Send_ChatMessage))]
[HarmonyPriority(Priority.First)]
static class CustomCommandHandler
{
    static void Throw(string reason)
    {
        throw new Exception($"Failed to transpile {nameof(Player.Handle_ServerParameters)}, please notify the mod developer about it! Reason: {reason}");
    }

    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code, ILGenerator gen)
    {
        var matcher = new CodeMatcher(code);

        // Matches the start of the line after this one:
        // this._lastMessage = _message;
        matcher.MatchForward(false,
            new CodeMatch((ins) => ins.StoresField(AccessTools.Field(typeof(ChatBehaviour), nameof(ChatBehaviour._lastMessage))))
            );

        if (matcher.IsInvalid)
            Throw($"Failed to find start point in {nameof(ChatBehaviour.Send_ChatMessage)}.");

        var start = matcher.Pos + 1;

        // Matches the start of this line:
        // if ((_message.Contains('<') && _message.Contains('>')) || flag)
        matcher.MatchForward(false,
            new CodeMatch(OpCodes.Ldarg_1),
            new CodeMatch((ins) => ins.LoadsConstant(60)),
            new CodeMatch((ins) => ins.Calls(SymbolExtensions.GetMethodInfo(() => "".Contains(' ')))),
            new CodeMatch((ins) => ins.Branches(out _))
            );

        if (matcher.IsInvalid)
            Throw($"Failed to find end point in {nameof(ChatBehaviour.Send_ChatMessage)}.");

        var end = matcher.Pos;

        var jumpLabel = gen.DefineLabel();

        matcher.Start();
        matcher.InstructionAt(end).WithLabels(jumpLabel);
        matcher.Advance(start);

        var labels = matcher.Instruction.labels;
        matcher.Instruction.labels = [];

        matcher.Insert([
            new(OpCodes.Ldarg, 1),
            new(OpCodes.Call, AccessTools.Method(typeof(CustomCommandHandler), nameof(PassThroughProcessCommand))),
            new(OpCodes.Starg, 1),
            new(OpCodes.Ldarg, 1),
            new(OpCodes.Call, AccessTools.Method(typeof(CustomCommandHandler), nameof(IsEmptyString))),
            new(OpCodes.Brtrue, jumpLabel)
        ]);

        matcher.Instruction.labels = labels;

        return matcher.InstructionEnumeration();
    }

    // Returns an empty string if the message was processed and consumed as a custom command
    // Otherwise it returns the original message
    static string PassThroughProcessCommand(string message)
    {
        if (!message.TrimStart().StartsWith('/'))
            return message;

        // Process escapes

        var trimmedMessage = message.Trim()[1..];

        var parts = trimmedMessage.Split(" ", 2, StringSplitOptions.RemoveEmptyEntries);

        var command = parts[0];
        var commandArgs = parts.Length > 1 ? parts[1] : "";

        if (command.Contains('\\') || command.Contains('"'))
        {
            Logging.LogWarning($"Command name {command} cannot contain backslash or quote characters.");
            return "";
        }

        StringBuilder store = new();
        bool escapeMode = false;
        bool quotedMode = false;

        List<string> splitArgs = [];

        foreach (char c in commandArgs)
        {
            if (escapeMode)
            {
                escapeMode = false;

                if (c == ' ')
                    store.Append(' ');

                else if (c == '\\')
                    store.Append('\\');

                else if (c == '"')
                    store.Append('"');

                else
                {
                    Logging.LogWarning($"Command {message} contains an invalid escape sequence (\\{c})");
                    return "";
                }
            }

            else if (quotedMode)
            {
                if (c == '"')
                {
                    quotedMode = false;
                }

                else store.Append(c);
            }

            else
            {
                if (c == '\\')
                    escapeMode = true;

                else if (c == '"')
                    quotedMode = true;

                else if (c == ' ')
                {
                    if (store.Length > 0)
                    {
                        splitArgs.Add(store.ToString());
                        store.Clear();
                    }
                }

                else store.Append(c);
            }
        }

        if (quotedMode)
        {
            Logging.LogWarning($"Command {message} ends with an unterminated quoted string, check for unmatched quote characters (\").");
            return "";
        }

        if (escapeMode)
        {
            Logging.LogWarning($"Command {message} ends with an unterminated escape sequence.");
            return "";
        }

        if (store.Length > 0)
            splitArgs.Add(store.ToString());

        Delegate? callback = MultitoolCommands.ResolveCommand(command);

        if (callback == null)
        {
            return "";
        }

        Logging.LogInfo($"Running command {command} with arguments [{string.Join(',', splitArgs)}].");
        MultitoolCommands.Invoke(callback, [.. splitArgs]);

        return "";
    }

    static bool IsEmptyString(string a) => a == "";
}
