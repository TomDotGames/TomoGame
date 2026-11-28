using Microsoft.Xna.Framework;
using TomoGame.Core.SceneGraph;

namespace TomoGame.Core.Input;

public class NodePointable : Pointable
{
    private Node _node;

    /// <summary>Whatever draws on top takes the pointer, so overlapping nodes behave the way they look.</summary>
    public override float Priority => _node.WorldZOrder;

    public NodePointable(Node node)
    {
        _node = node;
    }

    public override bool IsPointInside(Vector2 point)
    {
        // a hidden node can't be clicked, and doesn't block the pointer from whatever is showing underneath it
        return IsInActiveScene() && _node.IsVisibleInHierarchy && _node.WorldRect.Contains(point);
    }

    /// <summary>A scene that is not showing is kept alive, and its pointables stay registered, so without this
    /// a node in a hidden scene still competes for the pointer - and wins it outright if it was registered
    /// first, leaving the visible node under the cursor unable to react.</summary>
    private bool IsInActiveScene()
    {
        return ReferenceEquals(_node.Root, GameBase.Instance?.SceneRoot);
    }
}
