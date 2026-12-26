using System.Reflection;

namespace TomoGame.Core;

/// <summary>Finds attribute-marked types across the game's own assembly and the TomoGame libraries, so a registry
/// can pick up types a game declares without the game having to hand them over.</summary>
public static class AssemblyScan
{
    private static List<Assembly>? _assemblies;

    /// <summary>Every type marked with <typeparamref name="TAttribute"/>, paired with the attribute it was marked
    /// with. The order assemblies come back in is not defined, so two types answering to the same name is the
    /// caller's problem to sort out.</summary>
    public static IEnumerable<(Type Type, TAttribute Attribute)> TypesWith<TAttribute>() where TAttribute : Attribute
    {
        foreach (Assembly assembly in Assemblies)
        {
            foreach (Type type in assembly.GetTypes())
            {
                TAttribute? attribute = type.GetCustomAttribute<TAttribute>();
                if (attribute != null)
                {
                    yield return (type, attribute);
                }
            }
        }
    }

    private static List<Assembly> Assemblies => _assemblies ??= FindAssemblies();

    private static List<Assembly> FindAssemblies()
    {
        List<Assembly> assemblies = [];
        string coreName = typeof(AssemblyScan).Assembly.GetName().Name!; // "TomoGame.Core"

        // scans every assembly next to the game, not just ones named "TomoGame*", so a game's own marked types
        // (defined in its own assembly, not a TomoGame library) are picked up too
        foreach (string dll in Directory.GetFiles(AppContext.BaseDirectory, "*.dll"))
        {
            Assembly assembly;
            try
            {
                assembly = Assembly.LoadFrom(dll);
            }
            catch (Exception ex) when (ex is BadImageFormatException or FileLoadException)
            {
                continue;
            }

            bool relevant = assembly.GetName().Name == coreName
                            || assembly.GetReferencedAssemblies().Any(r => r.Name == coreName);
            if (relevant)
            {
                assemblies.Add(assembly);
            }
        }

        return assemblies;
    }
}
