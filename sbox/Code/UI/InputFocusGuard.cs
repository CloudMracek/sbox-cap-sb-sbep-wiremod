using Sandbox;
using Sandbox.UI;

namespace Wire.Sbox;

/// <summary>
/// Gives the keyboard back to the game when the UI keyboard focus is held by a panel that no longer exists.
/// GAP (engine, not a GMod behaviour): a Sandbox.UI.Menu of the context menu (C, right click) deleted while its MenuList had the focus leaves
/// InputFocus.Current pointing at the deleted panel. The focus is static, so it outlives Stop, and every later Play gets no buttons:
/// measured in Honza's editor 2026-12-05 19:52, InputFocus.Current = Menu+MenuList with IsValid false and no parent, the player present
/// with UseInputControls on, Input.AnalogMove 0 and "forward" never down. InputFocus.Clear() released it (applied on the next frame).
/// GMod's vgui drops the keyboard focus of a removed panel (Panel:Remove), which is what this restores.
/// </summary>
public sealed class InputFocusGuard : GameObjectSystem<InputFocusGuard>
{
	public InputFocusGuard( Scene scene ) : base( scene ) { Listen( Stage.StartUpdate, -1000, Check, "InputFocusGuard" ); }

	void Check()
	{
		if ( InputFocus.Current is { } f && !f.IsValid ) InputFocus.Clear();
	}
}
