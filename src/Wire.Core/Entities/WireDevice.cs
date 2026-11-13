using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>
/// base_wire_entity: what every placeable wire device shares. Overlay text (capped at 12000 chars, header
/// "- name -"), the owner, the Use hook, duplicator settings as a plain dictionary, and shorthands for
/// WireLib.TriggerOutput. Subclasses set <see cref="ClassName"/> and port definitions in their constructor
/// (ENT:Initialize) and take their settings in Setup (ENT:Setup), mirrored by ApplySettings/Settings
/// (the "Data" arguments of duplicator.RegisterEntityClass).
/// </summary>
public abstract class WireDevice : WireNode, Wire.Gates.IWireMemory
{
	protected WireDevice( WireWorld world ) : base( world ) { }

	public override string ClassName => "base_wire_entity";
	/// <summary>ENT.PrintName</summary>
	public virtual string PrintName => "Wire Unnamed Ent";
	/// <summary>ENT.WireDebugName; the base Initialize derives it from PrintName without the leading "Wire ".</summary>
	public override string WireDebugName => PrintName.Length > 5 ? PrintName.Substring( 5 ) : PrintName;

	/// <summary>Who spawned the device (self:GetPlayer()); tests and hosts without a game entity set it directly.</summary>
	public IGamePlayer? PlayerOverride { get; set; }
	public IGamePlayer? Ply => PlayerOverride ?? GetPlayer();

	string overlayTxt = "";
	/// <summary>ENT:SetOverlayText(txt): the text is cut to 12000 characters; unchanged text is a no-op.</summary>
	public void SetOverlayText( string txt )
	{
		if ( txt.Length > 12000 ) txt = txt.Substring( 0, 12000 );
		if ( txt == overlayTxt && OverlayText == txt ) return;
		overlayTxt = txt;
		OverlayText = txt;
	}

	/// <summary>The client's ENT:GetOverlayText(): "- name -" (the WireName, else PrintName) over the text.</summary>
	public string GetOverlayText()
	{
		var name = string.IsNullOrEmpty( WireName ) ? PrintName : WireName;
		return "- " + name + " -" + (overlayTxt.Length > 0 || OverlayText.Length > 0 ? "\n" + overlayTxt : "");
	}

	/// <summary>ENT:Use(activator, caller); Button-like devices override.</summary>
	public virtual void Use( IGamePlayer? activator, IGameEntity? caller ) { }

	/// <summary>ENT:ReadCell / WriteCell for devices that are memory; null from ReadCell is nil.</summary>
	public virtual double? ReadCell( double address ) => null;
	public virtual bool WriteCell( double address, double value ) => false;
	/// <summary>The `ent.ReadCell` / `ent.WriteCell` existence checks of Lua callers; devices overriding the cell methods say so.</summary>
	public virtual bool HasReadCell => false;
	public virtual bool HasWriteCell => false;

	int cellDepth;
	/// <summary>
	/// ReadCell(Address, infloop) of the plug/socket/data devices: each pass through the same device counts, and past 50 the read
	/// is cut off (nil). Lua threads the counter through the call chain; per-device nesting depth gives the same cut for a loop.
	/// </summary>
	protected double? GuardedRead( Func<double?> fn )
	{
		if ( cellDepth > 50 ) return null;
		cellDepth++;
		try { return fn(); } finally { cellDepth--; }
	}
	protected bool GuardedWrite( Func<bool> fn )
	{
		if ( cellDepth > 50 ) return false;
		cellDepth++;
		try { return fn(); } finally { cellDepth--; }
	}

	/// <summary>The duplicator "Data" of the entity as a plain dictionary (keys as in RegisterEntityClass).</summary>
	public virtual Dictionary<string, object> Settings => new();
	/// <summary>MakeWireEnt: calls Setup with the values of the dictionary; missing keys keep each argument's default.</summary>
	public virtual void ApplySettings( IReadOnlyDictionary<string, object> s ) { }

	/// <summary>Wire_TriggerOutput(self, name, value)</summary>
	protected void Out( string name, object value ) => WireLib.TriggerOutput( this, name, value );
	/// <summary>self.Inputs[name].Value</summary>
	protected object In( string name ) => Inputs![name].Value;
	protected double InN( string name ) => (double)Inputs![name].Value;
	protected string InS( string name ) => (string)Inputs![name].Value;

	/// <summary>WireLib.AddNotify(self:GetPlayer(), text, ...).</summary>
	protected void Notify( string text ) => Ply?.AddNotify( text, 1, 5 );

	// ---- settings helpers ----
	protected static double Num( IReadOnlyDictionary<string, object> d, string k, double def )
		=> d.TryGetValue( k, out var v ) ? v switch { double x => x, int i => i, bool b => b ? 1 : 0, _ => def } : def;
	protected static string Str( IReadOnlyDictionary<string, object> d, string k, string def )
		=> d.TryGetValue( k, out var v ) && v is string s ? s : def;
	/// <summary>Lua (x == 1 or x == true).</summary>
	protected static bool Flag( IReadOnlyDictionary<string, object> d, string k, bool def )
		=> d.TryGetValue( k, out var v ) ? v is true || (v is double x && x == 1) || (v is int i && i == 1) : def;

	/// <summary>Lua truthiness of a stored double: ~= 0.</summary>
	protected static bool NZ( double v ) => v != 0;
	protected static double B( bool b ) => b ? 1 : 0;
	protected static string T( double v ) => Lua.Num( v );
}
