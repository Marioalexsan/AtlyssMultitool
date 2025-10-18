using BepInEx;
using BepInEx.Bootstrap;
using System.Text.RegularExpressions;

namespace Marioalexsan.Multitool.API.Command;

public static class MultitoolCommands
{
    public static readonly Regex CommandStringRegex = new Regex("^([a-zA-Z0-9._-]*)(?::([a-zA-Z0-9._-]{1,40}))?$", RegexOptions.ECMAScript);
    public static readonly Regex ValidCommandNameRegex = new Regex("^[a-zA-Z0-9._-]{2,40}$", RegexOptions.ECMAScript);

    internal static readonly Dictionary<string, PluginCommandConfig> PluginConfiguration = [];
    internal static readonly Dictionary<string, string> ModAliasCache = [];
    internal static readonly Dictionary<string, CommandData> GlobalAliasCache = [];

    public static void SetModAlias(this BaseUnityPlugin plugin, string modAlias)
    {
        if (!PluginUtils.ValidatePlugin(plugin, out string guid))
            return;

        if (modAlias == null || !ValidCommandNameRegex.IsMatch(modAlias))
        {
            Logging.LogWarning($"Received an invalid mod alias!");
            return;
        }

        if (!PluginConfiguration.TryGetValue(guid, out var config))
            PluginConfiguration[guid] = config = new PluginCommandConfig();

        config.ModAlias = modAlias;

        if (ModAliasCache.TryGetValue(modAlias, out var existingGuid))
        {
            Logging.LogWarning($"Mod alias {modAlias} is already used by mod {existingGuid}!");
            return;
        }

        ModAliasCache[modAlias] = guid;
    }

    public static void RegisterCommand(this BaseUnityPlugin plugin, string commandName, Delegate callback)
        => plugin.RegisterCommand(commandName, callback, new CommandOptions());

    public static void RegisterCommand(this BaseUnityPlugin plugin, string commandName, Delegate callback, CommandOptions options)
    {
        if (!PluginUtils.ValidatePlugin(plugin, out string guid) || !ValidateCommand(commandName, callback))
            return;

        if (PluginConfiguration.TryGetValue(guid, out var config))
        {
            if (config.Commands.ContainsKey(commandName))
            {
                Logging.LogWarning($"Command {commandName} is already registered by this mod!");
                return;
            }
        }
        else
        {
            PluginConfiguration[guid] = config = new PluginCommandConfig();
        }

        var commandData = new CommandData()
        {
            Callback = callback,
            CommandName = commandName,
            GlobalAlias = options.GlobalAlias
        };

        config.Commands.Add(guid, commandData);

        if (options.GlobalAlias == null)
            return;

        if (!ValidCommandNameRegex.IsMatch(options.GlobalAlias))
        {
            Logging.LogWarning($"Received an invalid global alias!");
            return;
        }

        if (GlobalAliasCache.TryGetValue(options.GlobalAlias, out _))
        {
            Logging.LogWarning($"Global command alias {options.GlobalAlias} is already in use!");
            return;
        }

        GlobalAliasCache[options.GlobalAlias] = commandData;
    }

    public static Delegate? ResolveCommand(string commandString)
    {
        var matches = CommandStringRegex.Match(commandString);

        if (!matches.Success)
            return null;

        if (matches.Groups[2].Success)
        {
            return ResolveModCommand(matches.Groups[1].Value, matches.Groups[2].Value);
        }
        else
        {
            return ResolveGlobalCommand(matches.Groups[1].Value);
        }
    }

    public static bool Invoke(Delegate callback, string[] args)
    {
        var parameters = callback.Method.GetParameters();

        if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string[]))
        {
            callback.DynamicInvoke([args]);
            return true;
        }

        if (parameters.Length != args.Length)
        {
            Logging.LogWarning($"Expected {parameters.Length} arguments, got {args.Length}");
            return false;
        }

        object[] convertedArgs = new object[args.Length];

        for (int i = 0; i < args.Length; i++)
        {
            var type = parameters[i].ParameterType;

            object? arg = Parse(parameters[i].ParameterType, args[i]);

            if (arg == null)
            {
                Logging.LogWarning($"Argument in position {i} is invalid, expected {type.Name}.");
                return false;
            }

            convertedArgs[i] = arg;
        }

        callback.DynamicInvoke(convertedArgs);
        return true;
    }

    private static object? Parse(Type type, string repr)
    {
        if (type == typeof(sbyte))
            return sbyte.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(byte))
            return byte.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(short))
            return short.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(ushort))
            return ushort.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(int))
            return int.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(uint))
            return uint.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(long))
            return long.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(ulong))
            return ulong.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(float))
            return float.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(double))
            return double.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(decimal))
            return decimal.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(bool))
            return bool.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(char))
            return char.TryParse(repr, out var typedResult) ? typedResult : null;
        else if (type == typeof(string))
            return repr;
        else
            return null;
    }

    private static Delegate? ResolveModCommand(string modAlias, string commandName)
    {
        if (!ModAliasCache.TryGetValue(modAlias, out var guid))
        {
            guid = modAlias;
        }

        if (!PluginConfiguration.TryGetValue(guid, out var config))
        {
            Logging.LogWarning($"Unknown mod {modAlias}");
            return null;
        }

        if (!config.Commands.TryGetValue(commandName, out var commandData))
        {
            Logging.LogWarning($"Mod {(modAlias == guid ? guid : $"{modAlias} ({guid})")} doesn't have the {commandName} command.");
            return null;
        }

        return commandData.Callback;
    }

    private static Delegate? ResolveGlobalCommand(string commandName)
    {
        if (!GlobalAliasCache.TryGetValue(commandName, out var data))
        {
            Logging.LogWarning($"Unknown command {commandName}");
            return null;
        }

        return data.Callback;
    }

    private static bool ValidateCommand(string commandName, Delegate callback)
    {
        if (string.IsNullOrWhiteSpace(commandName) || !ValidCommandNameRegex.IsMatch(commandName))
        {
            Logging.LogWarning($"Command name {commandName ?? "<null>"} is invalid!");
            return false;
        }

        if (callback is null)
        {
            Logging.LogWarning($"Received an empty command callback! Command registration skipped.");
            return false;
        }

        var method = callback.Method;
        var parameters = method.GetParameters();
        bool validCallback = false;

        if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string[]))
        {
            validCallback = true;
        }
        else
        {
            validCallback = true;

            foreach (var param in parameters)
            {
                if (!ValidateArgType(param.ParameterType))
                {
                    Logging.LogWarning($"Command {commandName} contains unsupported argument type {param.ParameterType.FullName}.");
                    validCallback = false;
                    break;
                }
            }
        }

        return validCallback;
    }

    private static bool ValidateArgType(Type type)
    {
        return
            type == typeof(sbyte) ||
            type == typeof(byte) ||
            type == typeof(short) ||
            type == typeof(ushort) ||
            type == typeof(int) ||
            type == typeof(uint) ||
            type == typeof(long) ||
            type == typeof(ulong) ||
            type == typeof(float) ||
            type == typeof(double) ||
            type == typeof(decimal) ||
            type == typeof(bool) ||
            type == typeof(char) ||
            type == typeof(string);
    }
}