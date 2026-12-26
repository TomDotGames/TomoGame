using System.Reflection;
using System.Xml.Linq;

namespace TomoGame.Core.SceneGraph;

// Inherited is deliberately off. It defaults to on, which would give every subclass of a layout node its
// base's name - every Node subclass would answer to "Transform" - and the registry keeps the last type it
// sees under a name, so the element would resolve to whichever subclass happened to be scanned last.
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class LayoutNodeAttribute : Attribute
{
    public string Name { get; }
    public LayoutNodeAttribute(string name) => Name = name;
}

public static class LayoutNodeRegistry
{
    private static Dictionary<string, Func<Node?, Node>> _nodeCreators = new();
    private static bool _initialized = false;

    private static void Initialize()
    {
        if (_initialized) return;

        foreach ((Type type, LayoutNodeAttribute attribute) in AssemblyScan.TypesWith<LayoutNodeAttribute>())
        {
            _nodeCreators[attribute.Name] = (parent) =>
                (Node)Activator.CreateInstance(
                    type,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    binder: null,
                    args: new object?[] { parent },
                    culture: null)!;
        }

        _initialized = true;
    }

    public static Node? CreateNode(XElement element, Node parent)
    {
        if (!_initialized)
            Initialize();

        _nodeCreators.TryGetValue(element.Name.LocalName, out Func<Node?, Node>? creator);
        if (Dbg.Verify(creator))
        {
            Node node = creator(parent);
            node.ApplyLayoutAttributes(element);
            return node;
        }

        return null;
    }
}