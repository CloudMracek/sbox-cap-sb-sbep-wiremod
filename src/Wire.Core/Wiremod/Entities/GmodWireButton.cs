using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_button.lua, whole, in the order of the Lua file.

public class GmodWireButton : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireButton()
	{
		PrintName = "Wire Button";
		WireDebugName = "Button";
	}

	public override void SetupDataTables()
	{
		NetworkVar( "Bool", 0, "On" );
	}

	/// <summary>The accessors self:NetworkVar( "Bool", 0, "On" ) makes.</summary>
	public void SetOn( object? v ) => SetNetworkVar( "On", Lua.Truthy( v ) );
	public bool GetOn() => (bool)GetNetworkVar( "On" )!;

	// if CLIENT then
	/// <summary>local halo_ent, halo_blur (the CLIENT block's locals, one set per world).</summary>
	public sealed class FileLocals
	{
		public Entity? halo_ent;
		public double halo_blur;
	}
	static FileLocals F => GmodWorld.Current.EntityFile<FileLocals>( "gmod_wire_button" );

	/// <summary>self.PosePosition (CLIENT): the lever's position, 0 off .. 1 on.</summary>
	public object? PosePosition { get => this["PosePosition"]; set => this["PosePosition"] = value; }

	public override void InitializeClient()
	{
		PosePosition = 0.0;
	}

	public override void ThinkClient()
	{
		GmodButton.UpdateLever( this ); // baseclass.Get("gmod_button").UpdateLever(self)
	}

	public override void Draw( int flags )
	{
		DoNormalDraw( true, false, flags );
		if ( LocalPlayer().GetEyeTrace().Entity == this && Gmod.Gmod.EyePos().DistToSqr( GetPos() ) < 512 * 512 && GetConVarNumber( "wire_drawoutline" ) != 0 )
		{
			if ( GetOn() )
			{
				F.halo_ent = this;
				F.halo_blur = 4 + math.sin( CurTime() * 20 ) * 2;
			}
			else
			{
				DrawEntityOutline();
			}
		}
		Wire_Render?.Invoke( this );
	}

	/// <summary>The file level of the CLIENT block: the PreDrawHalos hook.</summary>
	public static void LoadClient()
	{
		var f = F;
		hook.Add( "PreDrawHalos", "Wiremod_button_overlay_halos", _ =>
		{
			if ( f.halo_ent != null )
			{
				halo.Add( new[] { f.halo_ent }, new WireColor( 255, 100, 100, 255 ), f.halo_blur, f.halo_blur, 1, true, true );
				f.halo_ent = null;
			}
			return null;
		} );
	}

	// return  -- No more client
	// end

	// ENT.OutputEntID = false
	// ENT.EntToOutput = NULL
	public bool OutputEntID = false;
	public Entity? EntToOutput = NULL;

	static readonly Dictionary<string, int[]> anims = new()
	{
		// ["model"] = { on_anim, off_anim }
		["models/props/switch001.mdl"] = new[] { 2, 1 },
		["models/props_combine/combinebutton.mdl"] = new[] { 3, 2 },
		["models/props_mining/control_lever01.mdl"] = new[] { 1, 4 },
		["models/props_mining/freightelevatorbutton01.mdl"] = new[] { 1, 2 },
		["models/props_mining/freightelevatorbutton02.mdl"] = new[] { 1, 2 },
		["models/props_mining/switch01.mdl"] = new[] { 1, 2 },
		["models/bull/buttons/rocker_switch.mdl"] = new[] { 1, 2 },
		["models/bull/buttons/toggle_switch.mdl"] = new[] { 1, 2 },
		["models/bull/buttons/key_switch.mdl"] = new[] { 1, 2 },
		["models/props_mining/switch_updown01.mdl"] = new[] { 2, 3 },
	};

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		WireLib.CreateOutputs( this, new[] { "Out" } );
		WireLib.CreateInputs( this, new[] { "Set" } );
		if ( anims.TryGetValue( GetModel(), out var anim ) ) SetSequence( anim[1] ); // anim[2]
	}

	/// <summary>self.toggle, self.value_off, self.value_on, self.entityout, self.Value: fields of the entity table (the duplicator saves the first four).</summary>
	public object? toggle { get => this["toggle"]; set => this["toggle"] = value; }
	public object? value_off { get => this["value_off"]; set => this["value_off"] = value; }
	public object? value_on { get => this["value_on"]; set => this["value_on"] = value; }
	public object? entityout { get => this["entityout"]; set => this["entityout"] = value; }
	public object? Value { get => this["Value"]; set => this["Value"] = value; }
	/// <summary>self.PrevUser, self.podpress.</summary>
	public Entity? PrevUser;
	public object? podpress;

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Set" )
		{
			if ( Lua.Truthy( toggle ) )
			{
				Switch( !Equals( value, 0.0 ) ); // value ~= 0
				PrevUser = null;
				podpress = null;
			}
		}
	}

	public override void Use( Entity? ply, Entity? caller )
	{
		if ( !ply!.IsPlayer() ) return;
		if ( PrevUser != null && PrevUser.IsValid() ) return;
		if ( OutputEntID )
		{
			EntToOutput = ply;
		}
		if ( GetOn() )
		{
			if ( Lua.Truthy( toggle ) ) Switch( false );

			return;
		}
		if ( IsValid( caller ) && caller!.GetClass() == "gmod_wire_pod" )
		{
			podpress = true;
		}

		Switch( true );
		PrevUser = ply;
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		if ( GetOn() )
		{
			if ( PrevUser == null
				|| !PrevUser.IsValid()
				|| (!Lua.Truthy( podpress ) && !PrevUser.KeyDown( IN_USE ))
				|| (Lua.Truthy( podpress ) && !PrevUser.KeyDown( IN_ATTACK )) )
			{
				if ( !Lua.Truthy( toggle ) )
				{
					Switch( false );
				}

				PrevUser = null;
				podpress = null;
			}

			NextThink( CurTime() + 0.05 );
			return true;
		}
		return false;
	}

	public void Setup( object? toggle, object? value_off, object? value_on, object? description, object? entityout )
	{
		this.toggle = toggle;
		this.value_off = value_off;
		this.value_on = value_on;
		this.entityout = entityout;

		if ( Lua.Truthy( entityout ) )
		{
			WireLib.AdjustOutputs( this, new[]
			{
				"Out (The button's main output) [NORMAL]",
				"EntID (The entity ID of the player who pressed the button) [NORMAL]",
				"Entity (The player who pressed the button) [ENTITY]",
			} );
			Wire_TriggerOutput( this, "EntID", 0.0 );
			Wire_TriggerOutput( this, "Entity", null );
			OutputEntID = true;
		}
		else
		{
			Wire_AdjustOutputs( this, new[] { "Out" } );
			OutputEntID = false;
		}

		if ( Lua.Truthy( toggle ) )
		{
			Wire_AdjustInputs( this, new[] { "Set" } );
		}
		else
		{
			Wire_AdjustInputs( this, new string[0] );
		}
		Switch( GetOn() );
	}

	public bool Switch( bool on )
	{
		if ( !IsValid() ) return false;

		SetOn( on );

		if ( on )
		{
			ShowOutput( value_on );
			Value = value_on;

			if ( anims.TryGetValue( GetModel(), out var anim ) ) SetSequence( anim[0] ); // anim[1]
		}
		else
		{
			ShowOutput( value_off );
			Value = value_off;

			if ( anims.TryGetValue( GetModel(), out var anim ) ) SetSequence( anim[1] ); // anim[2]

			if ( OutputEntID ) EntToOutput = NULL;
		}

		Wire_TriggerOutput( this, "Out", Value );
		if ( OutputEntID )
		{
			Wire_TriggerOutput( this, "EntID", (double)(EntToOutput?.EntIndex() ?? 0) ); // NULL:EntIndex() is 0
			Wire_TriggerOutput( this, "Entity", EntToOutput );
		}
		return true;
	}

	public void ShowOutput( object? value )
	{
		SetOverlayText( "(" + Lua.ToStr( value_off ) + " - " + Lua.ToStr( value_on ) + ") = " + Lua.ToStr( value ) );
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => args.Length > i ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ), A( 3 ), A( 4 ) ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_button", WireLib.MakeWireEnt, "Data", "toggle", "value_off", "value_on", "description", "entityout" )</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_button", () => new GmodWireButton() );
		LoadClient();
		duplicator.RegisterEntityClass( "gmod_wire_button", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "toggle", "value_off", "value_on", "description", "entityout" );
	}
}
