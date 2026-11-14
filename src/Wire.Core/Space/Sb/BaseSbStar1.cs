using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space;

/// <summary>
/// lua/entities/base_sb_star1/init.lua and shared.lua (ENT.Base = "base_sb_environment"): the star of the maps before version 3 of Spacebuild.
/// cl_init.lua is the client side (not translated here).
/// </summary>
public class BaseSbStar1 : BaseSbEnvironment
{
	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua") include('shared.lua')
	// ENT.Type = "anim"; ENT.Base = "base_sb_environment"
	public BaseSbStar1() { PrintName = "Base Spacebuild Star 1 (Compatiblity map versions < 3)"; }

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		PhysicsInit( SOLID_NONE );
		SetMoveType( MOVETYPE_NONE );
		SetSolid( SOLID_NONE );
		SetNotSolid( true );
		DrawShadow( false );
		if ( true ) // if CAF then
		{
			this["caf"] = this["caf"] ?? new Dictionary<string, object?>();
			var caf = (Dictionary<string, object?>)this["caf"]!;
			caf["custom"] = caf.GetValueOrDefault( "custom" ) ?? new Dictionary<string, object?>();
			var custom = (Dictionary<string, object?>)caf["custom"]!;
			custom["canreceivedamage"] = false;
			custom["canreceiveheatdamage"] = false;
		}
	}

	public override object? GetTemperature( object? ent_ = null )
	{
		if ( !T( ent_ ) ) return null;
		var ent = (Entity)ent_!;
		var pos = ent.GetPos();
		var entpos = ent.GetPos();
		var SunAngle = (entpos - pos);
		SunAngle = SourceMath.Normalized( SunAngle ); // SunAngle:Normalize()
		var startpos = (entpos - (SunAngle * 4096));
		var trace = new Trace();
		trace.start = startpos;
		trace.endpos = entpos + new Vec3( 0, 0, 30 );
		var tr = util.TraceLine( trace );
		if ( (tr.Hit) )
		{
			if ( ReferenceEquals( tr, ent ) /* tr == ent: a TraceResult table is never the entity */ )
			{
				if ( (ent.IsPlayer()) )
				{
					if ( (ent.Health() > 0) )
					{
						ent.TakeDamage( 5 /* , 0 */ );
						ent.EmitSound( "HL2Player.BurnPain" );
					}
				}
			}
		}
		var dist = SourceMath.Distance( pos, GetPos() );
		if ( dist < GetSize() / 6 )
		{
			return sbenvironment["temperature"];
		}
		else if ( dist < GetSize() * 1 / 3 )
		{
			return F( sbenvironment, "temperature" ) * 2 / 3;
		}
		else if ( dist < GetSize() * 1 / 2 )
		{
			return F( sbenvironment, "temperature" ) / 3;
		}
		else if ( dist < GetSize() * 2 / 3 )
		{
			return F( sbenvironment, "temperature" ) / 6;
		}
		else if ( F( sbenvironment, "temperature" ) / 12 <= 14 ) //Check that it isn't colder then Space, else return Space temperature
		{
			return 14.0;
		}
		return F( sbenvironment, "temperature" ) / 12; //All other checks failed, player is the farest away from the star, but temp is still warmer then space, return that temperature
	}

	public override double GetPriority()
	{
		return 2;
	}

	void SendSunBeam( BaseSbStar1 ent )
	{
		foreach ( var ply in player.GetAll() )
		{
			umsg.Start( "AddStar", ply );
			//umsg.Entity( ent ) --planet.num
			umsg.Short( ent.EntIndex() );
			umsg.Vector( ent.GetPos() ); //planet.num
			umsg.Float( F( ent.sbenvironment, "size" ) );
			umsg.End();
		}
	}

	/// <summary>ENT:CreateEnvironment(radius)</summary>
	public override object? CreateEnvironment( params object?[] args )
	{
		var radius = Arg( args, 0 );
		if ( T( radius ) && Wire.Gmod.Gmod.type( radius ) == "number" )
		{
			if ( Num( radius ) < 0 )
			{
				radius = 0.0;
			}
			sbenvironment["size"] = Num( radius ) * 2;
		}
		base.CreateEnvironment( 0.0, 100.0, 100000.0, 0.0, 0.0, 100.0, 0.0, "Star" ); // self.BaseClass.CreateEnvironment(self, 0, 100, 100000, 0, 0, 100, 0, "Star")
		SendSunBeam( this );
		return null;
	}

	/// <summary>ENT:UpdateEnvironment(radius)</summary>
	public override object? UpdateEnvironment( params object?[] args )
	{
		var radius = Arg( args, 0 );
		if ( T( radius ) && Wire.Gmod.Gmod.type( radius ) == "number" )
		{
			UpdateSize( sbenvironment["size"], radius );
		}
		SendSunBeam( this );
		return null;
	}

	public override bool IsStar()
	{
		return true;
	}

	public virtual bool CanTool()
	{
		return false;
	}

	public virtual bool GravGunPunt()
	{
		return false;
	}

	public virtual bool GravGunPickupAllowed()
	{
		return false;
	}

	public override void Remove()
	{
		base.Remove(); // self.BaseClass.Remove(self)
		// table.remove(TrueSun, self:GetPos()): the position of a table.remove is a number, a Vector is the Lua argument error
		throw new InvalidOperationException( "bad argument #2 to 'remove' (number expected, got Vector)" );
	}

	static readonly HashSet<string> StarMethods = new() { "CanTool", "GravGunPunt", "GravGunPickupAllowed" };

	public override bool HasMethod( string name ) => StarMethods.Contains( name ) || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "CanTool": return CanTool();
			case "GravGunPunt": return GravGunPunt();
			case "GravGunPickupAllowed": return GravGunPickupAllowed();
		}
		return base.Call( name, args );
	}
}
