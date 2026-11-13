using System;
using Sandbox;

namespace Wire.Sbox;

/// <summary>The Expression 2 editor's window host: a screen panel created on demand that carries the editor and helper windows (markup in E2EditorHost.razor).</summary>
public partial class E2EditorHost : PanelComponent
{
    static E2EditorHost instance;
    static Action onMove, onUp;

    /// <summary>Opens (creating the host on first use) the editor window; code and path show that script in a new tab.</summary>
    public static void Open( string code = null, string path = null )
    {
        E2EditorSession.Show( code, path );
        Ensure();
    }

    public static void Toggle()
    {
        if ( E2EditorSession.Editor.Open ) { E2EditorSession.Editor.Open = false; E2EditorSession.Touch(); return; }
        Open();
    }

    static void Ensure()
    {
        if ( instance.IsValid() ) return;
        var scene = Game.ActiveScene;
        if ( scene is null ) return;
        var go = scene.CreateObject();
        go.Name = "Expression 2 editor";
        go.Flags |= GameObjectFlags.NotSaved;
        var sp = go.AddComponent<ScreenPanel>();
        sp.ZIndex = 5000;
        instance = go.AddComponent<E2EditorHost>();
    }

    /// <summary>While the mouse button is down: calls move every frame, up when it is released.</summary>
    public static void BeginDrag( Action move, Action up ) { onMove = move; onUp = up; }
}
