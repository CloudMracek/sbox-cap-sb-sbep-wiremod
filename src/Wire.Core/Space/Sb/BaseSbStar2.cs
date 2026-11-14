using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space;

/// <summary>
/// lua/entities/base_sb_star2/init.lua and shared.lua (ENT.Base = "base_sb_environment"): the star of Spacebuild 3.
/// cl_init.lua is the client side (not translated here).
/// </summary>
public class BaseSbStar2 : BaseSbEnvironment
{
	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua") include('shared.lua')
	// ENT.Type = "anim"; ENT.Base = "base_sb_environment"
	public BaseSbStar2() { PrintName = "Base Spacebuild Star"; }

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		PhysicsInit( SOLID_NONE );
		SetMoveType( MOVETYPE_NONE );
		SetSolid( SOLID_NONE );
		sbenvironment["temperature2"] = 0.0;
		sbenvironment["temperature3"] = 0.0;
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
			return sbenvironment["temperature2"];
		}
		else if ( dist < GetSize() * 1 / 2 )
		{
			return sbenvironment["temperature3"];
		}
		else if ( dist < GetSize() * 2 / 3 )
		{
			return F( sbenvironment, "temperature3" ) / 2;
		}
		else if ( F( sbenvironment, "temperature3" ) / 4 <= 14 ) //Check that it isn't colder then Space, else return Space temperature
		{
			return 14.0;
		}
		return F( sbenvironment, "temperature3" ) / 4; //All other checks failed, player is the farest away from the star, but temp is still warmer then space, return that temperature
	}

	public override double GetPriority()
	{
		return 2;
	}

	void SendSunBeam( BaseSbStar2 ent )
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

	/// <summary>ENT:CreateEnvironment(radius, temp1, temp2, temp3, name)</summary>
	public override object? CreateEnvironment( params object?[] args )
	{
		var radius = Arg( args, 0 );
		var temp1 = Arg( args, 1 );
		var temp2 = Arg( args, 2 );
		var temp3 = Arg( args, 3 );
		var name = Arg( args, 4 );
		if ( T( radius ) && Wire.Gmod.Gmod.type( radius ) == "number" )
		{
			if ( Num( radius ) < 0 )
			{
				radius = 0.0;
			}
			sbenvironment["size"] = radius;
		}
		if ( T( temp2 ) && Wire.Gmod.Gmod.type( temp2 ) == "number" )
		{
			if ( Num( temp2 ) < 0 )
			{
				temp2 = 0.0;
			}
			sbenvironment["temperature2"] = temp2;
		}
		if ( T( temp3 ) && Wire.Gmod.Gmod.type( temp3 ) == "number" )
		{
			if ( Num( temp3 ) < 0 )
			{
				temp3 = 0.0;
			}
			sbenvironment["temperature3"] = temp3;
		}
		base.CreateEnvironment( 0.0, 100.0, temp1, 0.0, 0.0, 100.0, 0.0, name ); // self.BaseClass.CreateEnvironment(self, 0, 100, temp1, 0, 0, 100, 0, name)
		SendSunBeam( this );
		return null;
	}

	/// <summary>ENT:UpdateEnvironment(radius, temp1, temp2, temp3)</summary>
	public override object? UpdateEnvironment( params object?[] args )
	{
		var radius = Arg( args, 0 );
		var temp1 = Arg( args, 1 );
		var temp2 = Arg( args, 2 );
		var temp3 = Arg( args, 3 );
		if ( T( radius ) && Wire.Gmod.Gmod.type( radius ) == "number" )
		{
			UpdateSize( sbenvironment["size"], radius );
		}
		if ( T( temp1 ) && Wire.Gmod.Gmod.type( temp1 ) == "number" )
		{
			sbenvironment["temperature"] = temp1;
		}
		if ( T( temp2 ) && Wire.Gmod.Gmod.type( temp2 ) == "number" )
		{
			sbenvironment["temperature2"] = temp2;
		}
		if ( T( temp3 ) && Wire.Gmod.Gmod.type( temp3 ) == "number" )
		{
			sbenvironment["temperature3"] = temp3;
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
