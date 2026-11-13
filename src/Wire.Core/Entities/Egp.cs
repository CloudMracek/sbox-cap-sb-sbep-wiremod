using System;
using System.Collections.Generic;
using Wire.Egp;

namespace Wire.Entities;

/// <summary>gmod_wire_egp: the E2 Graphics Processor screen. The render table is the server's copy; transmissions go to <see cref="EgpState.Sent"/>.</summary>
public class WireEgp : EgpScreen
{
	public override string ClassName => "gmod_wire_egp";
	public override string PrintName => "Wire E2 Graphics Processor";
	public override string WireDebugName => "E2 Graphics Processor";
	public override bool WantsThink => true;

	public WireEgp( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "User [ENTITY]", "wirelink [WIRELINK]" } );
		Out( "wirelink", this );
	}

	/// <summary>Use sets the User output; Think clears it again.</summary>
	public override void Use( IGamePlayer? activator, IGameEntity? caller )
	{
		if ( activator != null ) Out( "User", E2.Lib.EntityLib.Ref( World.GameOrEmpty, activator ) );
	}

	public override bool Think()
	{
		Out( "User", WireEntityRef.Null );
		return false;
	}
}

/// <summary>Shared state of the three EGP entities (init.lua / lib helpers read these fields).</summary>
public abstract class EgpScreen : WireDevice
{
	protected EgpScreen( WireWorld w ) : base( w ) { }

	public List<EgpObject> RenderTable = new();
	public double[] XScale = { 0, 512 }, YScale = { 0, 512 };
	public bool Scaling, TopLeft;
	public int GpuTextureFiltering = 3;
	public bool IsEgp => true;
	/// <summary>SetEGPOwner: the player the screen belongs to (null falls back to the spawner).</summary>
	public object? EgpOwner { get; set; }
	public bool IsEmitter, IsHud;
	/// <summary>EGP.Users of a hud: who is connected.</summary>
	public readonly HashSet<object> Users = new( ReferenceEqualityComparer.Instance );
	public bool Resolution512;
	public List<IGameEntity> Vehicles = new();

	/// <summary>EGP.EGPHudConnect(ent, state, ply): updates the user list and fires the egpHudConnect event; nothing changes without a state change.</summary>
	public void Connect( IGamePlayer ply, bool state )
	{
		if ( state )
		{
			Users.Add( ply );
			var st = EgpState.Of( World );
			st.Sent.Add( new EgpMessage( "DataStream", this, ply, 6 + RenderTable.Count * 10, RenderTable.Count ) );
		}
		else if ( Users.Contains( ply ) ) Users.Remove( ply );
		else return;
		E2.Lib.EntityLib.TriggerEvent( World, "egpHudConnect", new object?[] { this, ply, state ? 1.0 : 0.0 } );
	}
}

/// <summary>gmod_wire_egp_emitter: a screen that floats over the emitter model.</summary>
public class WireEgpEmitter : EgpScreen
{
	public override string ClassName => "gmod_wire_egp_emitter";
	public override string PrintName => "Wire E2 Graphics Processor Emitter";
	public override string WireDebugName => "E2 Graphics Processor Emitter";

	public double DrawScale = 0.25;
	public Vec3 DrawOffsetPos = new( 0, 0, 71 );
	public Ang DrawOffsetAng = new( 0, 0, 90 );

	public WireEgpEmitter( WireWorld w ) : base( w )
	{
		IsEmitter = true;
		WireLib.CreateInputs( this, new[] { "Scale", "Position [VECTOR]", "Angle [ANGLE]" } );
		WireLib.CreateOutputs( this, new[] { "wirelink [WIRELINK]" } );
		Out( "wirelink", this );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Scale" ) DrawScale = Math.Clamp( (double)value * 0.25, 0.01, 0.5 );
		else if ( name == "Position" )
		{
			var v = (Vec3)value;
			DrawOffsetPos = new Vec3( Math.Clamp( v.X, -150, 150 ), Math.Clamp( v.Y, -150, 150 ), Math.Clamp( v.Z, -150, 150 ) );
		}
		else if ( name == "Angle" ) DrawOffsetAng = (Ang)value;
	}
}

/// <summary>gmod_wire_egp_hud: draws on the HUD of the players that used it.</summary>
public class WireEgpHud : EgpScreen
{
	public override string ClassName => "gmod_wire_egp_hud";
	public override string PrintName => "Wire E2 Graphics Processor HUD";
	public override string WireDebugName => "E2 Graphics Processor HUD";

	public WireEgpHud( WireWorld w ) : base( w )
	{
		IsHud = true;
		WireLib.CreateInputs( this, new[] { "0 to 512", "Vehicles [ARRAY]" } );
		WireLib.CreateOutputs( this, new[] { "wirelink [WIRELINK]" } );
		Out( "wirelink", this );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "0 to 512" ) Resolution512 = (double)value != 0;
		else if ( name == "Vehicles" && value is List<object?> l )
		{
			foreach ( var v in l )
				if ( E2.Lib.EntityLib.Resolve( v ) is IGameEntity ge ) Vehicles.Add( ge );
		}
	}

	public override void Use( IGamePlayer? activator, IGameEntity? caller )
	{
		if ( activator != null ) Connect( activator, !Users.Contains( activator ) );
	}
}
