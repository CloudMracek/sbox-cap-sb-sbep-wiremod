using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_dynamic_button.lua, whole, in the order of the Lua file.

public class GmodWireDynamicButton : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireDynamicButton()
	{
		PrintName = "Wire Dynamic Button";
		WireDebugName = "Dynamic Button";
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
	static FileLocals F => GmodWorld.Current.EntityFile<FileLocals>( "gmod_wire_dynamic_button" );

	public override void Draw( int flags )
	{
		DoNormalDraw( true, false, flags );
		if ( LocalPlayer().GetEyeTrace().Entity == this && Gmod.Gmod.EyePos().Distance( GetPos() ) < 512 )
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
		hook.Add( "PreDrawHalos", "Wiremod_dynbutton_overlay_halos", _ =>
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

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Outputs = Wire_CreateOutputs( this, new[] { "Out" } );
		Inputs = Wire_CreateInputs( this, new[] { "Set" } );
	}

	/// <summary>The fields Setup keeps in the entity table (the duplicator saves the ones RegisterEntityClass names).</summary>
	public object? toggle { get => this["toggle"]; set => this["toggle"] = value; }
	public object? value_off { get => this["value_off"]; set => this["value_off"] = value; }
	public object? value_on { get => this["value_on"]; set => this["value_on"] = value; }
	public object? Value { get => this["Value"]; set => this["Value"] = value; }
	public object? entityout { get => this["entityout"]; set => this["entityout"] = value; }
	public object? material_on { get => this["material_on"]; set => this["material_on"] = value; }
	public object? material_off { get => this["material_off"]; set => this["material_off"] = value; }
	public object? on_r { get => this["on_r"]; set => this["on_r"] = value; }
	public object? on_g { get => this["on_g"]; set => this["on_g"] = value; }
	public object? on_b { get => this["on_b"]; set => this["on_b"] = value; }
	public object? off_r { get => this["off_r"]; set => this["off_r"] = value; }
	public object? off_g { get => this["off_g"]; set => this["off_g"] = value; }
	public object? off_b { get => this["off_b"]; set => this["off_b"] = value; }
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
				|| !Lua.Truthy( podpress ) && !PrevUser.KeyDown( IN_USE )
				|| Lua.Truthy( podpress ) && !PrevUser.KeyDown( IN_ATTACK ) )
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

	/// <summary>Color(r, g, b, 255) of the numbers Setup was given.</summary>
	static WireColor C( object? r, object? g, object? b ) => Color( Convert.ToDouble( r ), Convert.ToDouble( g ), Convert.ToDouble( b ), 255 );

	public void Setup( object? toggle, object? value_on, object? value_off, object? description, object? entityout, object? material_on, object? material_off, object? on_r, object? on_g, object? on_b, object? off_r, object? off_g, object? off_b )
	{
		this.toggle = toggle;
		this.value_off = value_off;
		this.value_on = value_on;
		Value = value_off;
		this.entityout = entityout;
		this.material_on = material_on;
		this.material_off = material_off;
		SetOn( false );
		this.on_r = on_r;
		this.on_g = on_g;
		this.on_b = on_b;
		this.off_r = off_r;
		this.off_g = off_g;
		this.off_b = off_b;

		ShowOutput( this.value_off );
		Wire_TriggerOutput( this, "Out", this.value_off );

		SetMaterial( Lua.ToStr( this.material_off ) );
		SetColor( C( this.off_r, this.off_g, this.off_b ) );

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
	}

	public bool Switch( bool on )
	{
		if ( !IsValid() ) return false;

		SetOn( on );

		if ( on )
		{
			ShowOutput( value_on );
			Value = value_on;
			if ( !Equals( material_on, "" ) ) SetMaterial( Lua.ToStr( material_on ) );
			SetColor( C( on_r, on_g, on_b ) );
		}
		else
		{
			ShowOutput( value_off );
			Value = value_off;
			if ( !Equals( material_off, "" ) ) SetMaterial( Lua.ToStr( material_off ) );
			SetColor( C( off_r, off_g, off_b ) );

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
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ), A( 3 ), A( 4 ), A( 5 ), A( 6 ), A( 7 ), A( 8 ), A( 9 ), A( 10 ), A( 11 ), A( 12 ) ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_dynamic_button", WireLib.MakeWireEnt, "Data", "toggle", "value_on", "value_off", "description", "entityout", "material_on", "material_off", "on_r", "on_g", "on_b", "off_r", "off_g", "off_b" )</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_dynamic_button", () => new GmodWireDynamicButton() );
		LoadClient();
		duplicator.RegisterEntityClass( "gmod_wire_dynamic_button", (Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "toggle", "value_on", "value_off", "description", "entityout", "material_on", "material_off", "on_r", "on_g", "on_b", "off_r", "off_g", "off_b" );
	}
}
