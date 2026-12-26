using System.Collections;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace TomoGame.Core.Data;

/// <summary>Names the file a <see cref="JsonDataElement{T}"/> loads its entries from. The path is relative to the
/// built executable, the same as sprite descriptors, so it includes the Content folder.</summary>
// Inherited is off for the same reason as [LayoutNode]: a subclass loading its base's file would silently
// give two types the same entries.
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class JsonDataAttribute : Attribute
{
    public string Path { get; }
    public JsonDataAttribute(string path) => Path = path;
}

/// <summary>Base for an entry in a <see cref="JsonData{T}"/> list, which stamps it with its load order.</summary>
public class JsonDataElement
{
    public const int InvalidId = -1;

    /// <summary>Position in the file. Data that cross-references entries can use this as a stable index.</summary>
    public int ID { get; private set; } = InvalidId;

    /// <summary>What the entry is called, for <see cref="JsonDataElement{T}.Find"/> and for showing in the UI.
    /// Optional: data nobody looks up by name can leave it out of the file.</summary>
    public string Name { get; init; } = "";

    internal void SetID(int id)
    {
        Dbg.Assert(ID == InvalidId);
        ID = id;
    }

    public override string ToString() => Name.Length > 0 ? Name : $"{GetType().Name} {ID}";
}

/// <summary>Base for an entry type that owns its whole table: mark the type with <see cref="JsonDataAttribute"/> and
/// it gets <see cref="All"/>, <see cref="Get"/> and <see cref="Find"/> as statics on itself, with no registry to
/// write or wire up.
/// <code>
/// [JsonData("Content/Data/Resources.json")]
/// public class Resource : JsonDataElement&lt;Resource&gt; { public string Icon { get; init; } = ""; }
/// // ... Resource.All, Resource.Get(id), Resource.Find("eggs")
/// </code>
/// <see cref="JsonDataRegistry"/> reads the file while the game loads, so the table is already there by the time
/// any scene exists and nothing reads from disk mid-frame.</summary>
/// <typeparam name="T">The type deriving from this one. <c>class Resource : JsonDataElement&lt;Resource&gt;</c>.</typeparam>
public abstract class JsonDataElement<T> : JsonDataElement where T : JsonDataElement<T>
{
    // statics on a generic type are per-constructed-type, so every T gets its own table here
    private static JsonData<T>? _data;
    private static readonly JsonData<T> Missing = new JsonData<T>();

    private static JsonData<T> Data =>
        Dbg.Verify(_data, $"{typeof(T).Name} was read before the game loaded its data") ? _data : Missing;

    /// <summary>Reads the table. Called by <see cref="JsonDataRegistry"/> during loading, once per type.</summary>
    internal static void Load(string path)
    {
        Dbg.Assert(_data == null);
        _data = new JsonData<T>(path);
    }

    /// <summary>Every entry, in file order.</summary>
    public static IReadOnlyList<T> All => Data;

    public static int Count => Data.Count;

    /// <summary>The entry with this <see cref="JsonDataElement.ID"/>, which is its position in the file.</summary>
    public static T Get(int id) => Data[id];

    /// <summary>The entry called <paramref name="name"/>, ignoring case, or null if the file has none. For turning a
    /// name from a layout or a save file into an entry; code that already holds an entry should keep holding it.</summary>
    public static T? Find(string name)
    {
        foreach (T element in Data)
        {
            if (string.Equals(element.Name, name, StringComparison.OrdinalIgnoreCase))
                return element;
        }
        return null;
    }
}

/// <summary>A list of <typeparamref name="T"/> deserialized from a JSON array, read relative to the built
/// executable. Prefer deriving from <see cref="JsonDataElement{T}"/>, which owns one of these for you; this is for
/// data loaded more than once, or from a path only known at runtime.</summary>
public class JsonData<T> : IReadOnlyList<T> where T : JsonDataElement
{
    private readonly List<T> _data;

    public JsonData(string path)
    {
        using Stream stream = TitleContainer.OpenStream(path);
        using StreamReader reader = new StreamReader(stream);

        JsonSerializerOptions options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        _data = JsonSerializer.Deserialize<List<T>>(reader.ReadToEnd(), options) ?? [];

        for (int id = 0; id < _data.Count; ++id)
        {
            _data[id].SetID(id);
        }
    }

    /// <summary>An empty list, for a load that failed.</summary>
    internal JsonData()
    {
        _data = [];
    }

    public int Count => _data.Count;

    public T this[int index] => _data[index];

    public IEnumerator<T> GetEnumerator() => _data.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
