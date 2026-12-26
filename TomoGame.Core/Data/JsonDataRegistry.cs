using System.Reflection;

namespace TomoGame.Core.Data;

/// <summary>Loads every <see cref="JsonDataAttribute"/> table in the game. <see cref="GameBase"/> runs this while
/// loading content, so a missing or malformed data file is a loading failure rather than something the game trips
/// over hours later, and no table is ever read from disk during a frame.</summary>
public static class JsonDataRegistry
{
    private static bool _loaded;

    /// <summary>Reads every marked table. Does nothing after the first call.</summary>
    public static void LoadAll()
    {
        if (_loaded) return;
        _loaded = true;

        int count = 0;
        foreach ((Type type, JsonDataAttribute attribute) in AssemblyScan.TypesWith<JsonDataAttribute>())
        {
            if (LoadTable(type, attribute.Path))
            {
                ++count;
            }
        }

        Log.Info($"Loaded {count} data {(count == 1 ? "table" : "tables")}");
    }

    private static bool LoadTable(Type type, string path)
    {
        // the table lives on the JsonDataElement<T> the type closes, so that is what gets told to load
        Type? table = type.BaseType;
        bool ownsTable = table is { IsGenericType: true }
                         && table.GetGenericTypeDefinition() == typeof(JsonDataElement<>)
                         && table.GetGenericArguments()[0] == type;
        if (!Dbg.Verify(ownsTable, $"[JsonData] on {type.Name}, which has no table of its own to fill - it needs " +
                                   $"to derive from JsonDataElement<{type.Name}>"))
        {
            return false;
        }

        // nameof needs a closed JsonDataElement<T>, and its constraint means there is no type to close it with here
        MethodInfo? load = table!.GetMethod("Load", BindingFlags.Static | BindingFlags.NonPublic);
        if (!Dbg.Verify(load, "JsonDataElement<T>.Load is gone - JsonDataRegistry looks it up by name")) return false;

        load.Invoke(null, [path]);
        return true;
    }
}
