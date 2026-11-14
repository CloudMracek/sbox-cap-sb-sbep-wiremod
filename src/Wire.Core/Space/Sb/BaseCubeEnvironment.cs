using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space;

/// <summary>
/// lua/entities/base_cube_environment/init.lua and shared.lua (ENT.Base = "base_sb_environment"): the cube shaped environment (a planet whose bounds are a cube around its parent).
/// cl_init.lua is the client side (not translated here).
/// </summary>
public class BaseCubeEnvironment : BaseSbEnvironment
{
	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua") include('shared.lua')
	// ENT.Type = "anim"; ENT.Base = "base_sb_environment"
	public BaseCubeEnvironment() { PrintName = "Base Cube Environemnt"; }

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		PhysicsInit( SOLID_NONE );
		SetMoveType( MOVETYPE_NONE );
		SetSolid( SOLID_NONE );
		sbenvironment["temperature2"] = 0.0;
		sbenvironment["sunburn"] = false;
		sbenvironment["unstable"] = false;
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

	public virtual object? GetSunburn()
	{
		return sbenvironment["sunburn"];
	}

	public virtual object? GetUnstable()
	{
		return sbenvironment["unstable"];
	}

	static bool Extract_Bit( object? bit, object? field )
	{
		if ( !T( bit ) || !T( field ) ) return false;
		var retval = 0;
		var b = N( bit );
		var f = N( field );
		if ( ((f <= 7) && (b <= 4)) )
		{
			if ( (f >= 4) )
			{
				f = f - 4;
				if ( (b == 4) ) return true;
			}
			if ( (f >= 2) )
			{
				f = f - 2;
				if ( (b == 2) ) return true;
			}
			if ( (f >= 1) )
			{
				f = f - 1;
				if ( (b == 1) ) return true;
			}
		}
		return false;
	}

	public virtual void SetFlags( object? flags )
	{
		if ( !T( flags ) || Wire.Gmod.Gmod.type( flags ) != "number" ) return;
		sbenvironment["unstable"] = Extract_Bit( 1.0, flags );
		sbenvironment["sunburn"] = Extract_Bit( 2.0, flags );
	}

	public override object? GetTemperature( object? ent_ = null )
	{
		if ( !T( ent_ ) ) return null;
		var ent = (Entity)ent_!;
		var entpos = ent.GetPos();
		var trace = new Trace();
		var lit = false;
		var sb = SBAddon;
		var SunAngle2 = sb.SunAngle; // local SunAngle2 = SunAngle (the global)
		Vec3? SunAngle = null; // local SunAngle
		if ( Wire.Gmod.table.Count( sb.TrueSun ) > 0 )
		{
			foreach ( var v in sb.TrueSun.ToArray() ) // for k, v in pairs(TrueSun)
			{
				SunAngle = (entpos - (Vec3)v!);
				SunAngle = SourceMath.Normalized( SunAngle.Value ); // SunAngle:Normalize()
				var startpos = (entpos - (SunAngle.Value * 4096));
				trace.start = startpos;
				trace.endpos = entpos; // + Vector(0,0,30)
				var tr = util.TraceLine( trace );
				if ( (tr.Hit) )
				{
					if ( ReferenceEquals( tr, ent ) /* tr == ent: a TraceResult table is never the entity */ )
					{
						if ( (ent.IsPlayer()) )
						{
							if ( T( sbenvironment["sunburn"] ) )
							{
								if ( (ent.Health() > 0) )
								{
									ent.TakeDamage( 5 /* , 0 */ );
									ent.EmitSound( "HL2Player.BurnPain" );
								}
							}
						}
						lit = true;
					}
					else
					{
						//lit = false
					}
				}
				else
				{
					lit = true;
				}
			}
		}
		{
			if ( SunAngle2 == null ) throw new InvalidOperationException( "attempt to perform arithmetic on local 'SunAngle2' (a nil value)" );
			var startpos = (entpos - (SunAngle2.Value * 4096));
			trace.start = startpos;
			trace.endpos = entpos; // + Vector(0,0,30)
			var tr = util.TraceLine( trace );
			if ( (tr.Hit) )
			{
				if ( ReferenceEquals( tr, ent ) /* tr == ent: a TraceResult table is never the entity */ )
				{
					if ( (ent.IsPlayer()) )
					{
						if ( T( sbenvironment["sunburn"] ) )
						{
							if ( (ent.Health() > 0) )
							{
								ent.TakeDamage( 5 /* , 0 */ );
								ent.EmitSound( "HL2Player.BurnPain" );
							}
						}
					}
					lit = true;
				}
				else
				{
					//lit = false
				}
			}
			else
			{
				lit = true;
			}
		}
		if ( lit )
		{
			if ( T( sbenvironment["temperature2"] ) )
			{
				return F( sbenvironment, "temperature2" ) + ((F( sbenvironment, "temperature2" ) * ((GetCO2Percentage() - F( air, "co2per" )) / 100)) / 2);
			}
		}
		if ( !T( sbenvironment["temperature"] ) )
		{
			return 0.0;
		}
		return F( sbenvironment, "temperature" ) + ((F( sbenvironment, "temperature" ) * ((GetCO2Percentage() - F( air, "co2per" )) / 100)) / 2);
	}

	public virtual void Unstable()
	{
		if ( T( sbenvironment["unstable"] ) )
		{
			if ( (math.random( 1, 20 ) < 2) )
			{
				//self:GetParent():Fire("invalue", "shake", "0")
				//self:GetParent():Fire("invalue", "rumble", "0")
			}
		}
	}

	public override double GetPriority()
	{
		return 1;
	}

	/// <summary>ENT:CreateEnvironment(ent, radius, gravity, atmosphere, pressure, temperature, temperature2, o2, co2, n, h, flags, name)</summary>
	public override object? CreateEnvironment( params object?[] args )
	{
		var ent = Arg( args, 0 );
		var radius = Arg( args, 1 );
		var gravity = Arg( args, 2 );
		var atmosphere = Arg( args, 3 );
		var pressure = Arg( args, 4 );
		var temperature = Arg( args, 5 );
		var temperature2 = Arg( args, 6 );
		var o2 = Arg( args, 7 );
		var co2 = Arg( args, 8 );
		var n = Arg( args, 9 );
		var h = Arg( args, 10 );
		var flags = Arg( args, 11 );
		var name = Arg( args, 12 );
		if ( !T( ent ) ) Remove(); //needs a parent!
		SetParent( ent as Entity );
		SetFlags( flags );
		//set Radius if one is given
		if ( T( radius ) && Wire.Gmod.Gmod.type( radius ) == "number" )
		{
			if ( Num( radius ) < 0 )
			{
				radius = 0.0;
			}
			sbenvironment["size"] = radius;
		}
		//set temperature2 if given
		if ( T( temperature2 ) && Wire.Gmod.Gmod.type( temperature2 ) == "number" )
		{
			sbenvironment["temperature2"] = temperature2;
		}
		base.CreateEnvironment( gravity, atmosphere, pressure, temperature, o2, co2, n, h, name ); // self.BaseClass.CreateEnvironment(self, ...)
		return null;
	}


	/// <summary>ENT:UpdateEnvironment(radius, gravity, atmosphere, pressure, temperature, o2, co2, n, h, temperature2, flags)</summary>
	public override object? UpdateEnvironment( params object?[] args )
	{
		var radius = Arg( args, 0 );
		var gravity = Arg( args, 1 );
		var atmosphere = Arg( args, 2 );
		var pressure = Arg( args, 3 );
		var temperature = Arg( args, 4 );
		var o2 = Arg( args, 5 );
		var co2 = Arg( args, 6 );
		var n = Arg( args, 7 );
		var h = Arg( args, 8 );
		var temperature2 = Arg( args, 9 );
		var flags = Arg( args, 10 );
		if ( T( radius ) && Wire.Gmod.Gmod.type( radius ) == "number" )
		{
			SetFlags( flags );
			UpdateSize( sbenvironment["size"], radius );
		}
		//set temperature2 if given
		if ( T( temperature2 ) && Wire.Gmod.Gmod.type( temperature2 ) == "number" )
		{
			sbenvironment["temperature2"] = temperature2;
		}
		base.UpdateEnvironment( gravity, atmosphere, pressure, temperature, o2, co2, n, h ); // self.BaseClass.UpdateEnvironment(self, gravity, atmosphere, pressure, temperature, o2, co2, n, h)
		return null;
	}

	public override bool IsPlanet()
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

	public override bool Think()
	{
		Unstable();
		NextThink( World.CurTime + 1 );
		return true;
	}

	void SendBloom( BaseCubeEnvironment ent )
	{
		foreach ( var ply in player.GetAll() )
		{
			umsg.Start( "AddPlanet", ply );
			umsg.Entity( ent ); //planet.num
			umsg.Float( F( ent.sbenvironment, "size" ) );
			umsg.Bool( false );
			if ( (Get( ent.sbenvironment, "bloom" ) != null) )
			{
				var bloom = ent.SubTable( "bloom" );
				umsg.Bool( true );
				umsg.Short( (int)F( bloom, "Col_r" ) );
				umsg.Short( (int)F( bloom, "Col_g" ) );
				umsg.Short( (int)F( bloom, "Col_b" ) );
				umsg.Float( F( bloom, "SizeX" ) );
				umsg.Float( F( bloom, "SizeY" ) );
				umsg.Float( F( bloom, "Passes" ) );
				umsg.Float( F( bloom, "Darken" ) );
				umsg.Float( F( bloom, "Multiply" ) );
				umsg.Float( F( bloom, "Color" ) );
			}
			else
			{
				umsg.Bool( false );
			}
			umsg.End();
		}
	}

	void SendColor( BaseCubeEnvironment ent )
	{
		foreach ( var ply in player.GetAll() )
		{
			umsg.Start( "AddPlanet", ply );
			umsg.Entity( ent ); //planet.num
			umsg.Float( F( ent.sbenvironment, "size" ) );
			if ( Get( ent.sbenvironment, "color" ) != null )
			{
				var color = ent.SubTable( "color" );
				umsg.Bool( true );
				umsg.Short( (int)F( color, "AddColor_r" ) );
				umsg.Short( (int)F( color, "AddColor_g" ) );
				umsg.Short( (int)F( color, "AddColor_b" ) );
				umsg.Short( (int)F( color, "MulColor_r" ) );
				umsg.Short( (int)F( color, "MulColor_g" ) );
				umsg.Short( (int)F( color, "MulColor_b" ) );
				umsg.Float( F( color, "Brightness" ) );
				umsg.Float( F( color, "Contrast" ) );
				umsg.Float( F( color, "Color" ) );
			}
			else
			{
				umsg.Bool( false );
			}
			umsg.Bool( false );
			umsg.End();
		}
	}

	public virtual void BloomEffect( object? Col_r, object? Col_g, object? Col_b, object? SizeX, object? SizeY, object? Passes, object? Darken, object? Multiply, object? Color )
	{
		if ( SBAddon.SB_DEBUG )
		{
			Msg( "Col_r/b/g: " + Lua.ToStr( Col_r ) + "/" + Lua.ToStr( Col_b ) + "/" + Lua.ToStr( Col_g ) + "\n" );
			Msg( "SizeX/Y: " + Lua.ToStr( SizeX ) + "/" + Lua.ToStr( SizeY ) + "\n" );
			Msg( "Passes: " + Lua.ToStr( Passes ) + "\n" );
			Msg( "Darken: " + Lua.ToStr( Darken ) + "\n" );
			Msg( "Multiply: " + Lua.ToStr( Multiply ) + "\n" );
			Msg( "Color: " + Lua.ToStr( Color ) + "\n" );
		}
		if ( T( Col_r ) )
		{
			SubTable( "bloom" )["Col_r"] = Col_r;
		}
		if ( T( Col_g ) )
		{
			SubTable( "bloom" )["Col_g"] = Col_g;
		}
		if ( T( Col_b ) )
		{
			SubTable( "bloom" )["Col_b"] = Col_b;
		}
		if ( T( SizeX ) )
		{
			SubTable( "bloom" )["SizeX"] = SizeX;
		}
		if ( T( SizeY ) )
		{
			SubTable( "bloom" )["SizeY"] = SizeY;
		}
		if ( T( Passes ) )
		{
			SubTable( "bloom" )["Passes"] = Passes;
		}
		if ( T( Darken ) )
		{
			SubTable( "bloom" )["Darken"] = Darken;
		}
		if ( T( Multiply ) )
		{
			SubTable( "bloom" )["Multiply"] = Multiply;
		}
		if ( T( Color ) )
		{
			SubTable( "bloom" )["Color"] = Color;
		}
		SendBloom( this );
	}

	public virtual void ColorEffect( object? AddColor_r, object? AddColor_g, object? AddColor_b, object? MulColor_r, object? MulColor_g, object? MulColor_b, object? Brightness, object? Contrast, object? Color )
	{
		if ( SBAddon.SB_DEBUG )
		{
			Msg( "AddColor_r/b/g: " + Lua.ToStr( AddColor_r ) + "/" + Lua.ToStr( AddColor_b ) + "/" + Lua.ToStr( AddColor_g ) + "\n" );
			Msg( "AddColor_r/b/g: " + Lua.ToStr( MulColor_r ) + "/" + Lua.ToStr( MulColor_b ) + "/" + Lua.ToStr( MulColor_g ) + "\n" );
			Msg( "Brightness: " + Lua.ToStr( Brightness ) + "\n" );
			Msg( "Contrast: " + Lua.ToStr( Contrast ) + "\n" );
			Msg( "Color: " + Lua.ToStr( Color ) + "\n" );
		}
		if ( T( AddColor_r ) )
		{
			SubTable( "color" )["AddColor_r"] = AddColor_r;
		}
		if ( T( AddColor_g ) )
		{
			SubTable( "color" )["AddColor_g"] = AddColor_g;
		}
		if ( T( AddColor_b ) )
		{
			SubTable( "color" )["AddColor_b"] = AddColor_b;
		}
		if ( T( MulColor_r ) )
		{
			SubTable( "color" )["MulColor_r"] = MulColor_r;
		}
		if ( T( MulColor_g ) )
		{
			SubTable( "color" )["MulColor_g"] = MulColor_g;
		}
		if ( T( MulColor_b ) )
		{
			SubTable( "color" )["MulColor_b"] = MulColor_b;
		}
		if ( T( Brightness ) )
		{
			SubTable( "color" )["Brightness"] = Brightness;
		}
		if ( T( Contrast ) )
		{
			SubTable( "color" )["Contrast"] = Contrast;
		}
		if ( T( Color ) )
		{
			SubTable( "color" )["Color"] = Color;
		}
		SendColor( this );
	}

	public override object? OnEnvironment( object? ent_, object? environment, object? space )
	{
		if ( !T( ent_ ) ) return null;
		var ent = (Entity)ent_!;
		if ( ReferenceEquals( ent, this ) ) return null;
		var pos = ent.GetPos();
		var cen = GetPos();
		var size = GetSize();
		//local dist = pos:Distance(self:GetPos())
		if ( (pos.X < cen.X + size && pos.X > cen.X - size) && (pos.Y < cen.Y + size && pos.Y > cen.Y - size) && (pos.Z < cen.Z + size && pos.Z > cen.Z - size) )
		{
			//if dist < (self:GetSize()*1.5) then
			//	local min = pos - Vector(self:GetSize(),self:GetSize(),self:GetSize())
			//	local max = pos + Vector(self:GetSize(),self:GetSize(),self:GetSize())
			//	if table.HasValue(ents.FindInBox( min, max ), ent) then
			if ( ReferenceEquals( environment, space ) )
			{
				environment = this;
			}
			else
			{
				if ( N( SB.Call( environment, "GetPriority" ) ) < GetPriority() )
				{
					environment = this;
				}
				else if ( N( SB.Call( environment, "GetPriority" ) ) == GetPriority() )
				{
					if ( N( SB.Call( environment, "GetSize" ) ) != 0 )
					{
						if ( GetSize() <= N( SB.Call( environment, "GetSize" ) ) )
						{
							environment = this;
						}
						else
						{
							// if dist < pos:Distance(environment:GetPos()): `dist` is a global that is nil (the local is commented out above)
							throw new InvalidOperationException( "attempt to compare nil with number" );
						}
					}
					else
					{
						environment = this;
					}
				}
			}
			//end
		}
		return environment;
	}

	public override object? PosInEnvironment( Vec3 pos_, object? other )
	{
		if ( T( other ) && ReferenceEquals( other, this ) )
		{
			return other;
		}
		// local pos = ent:GetPos(): `ent` is a global that is nil (the arguments are pos and other)
		throw new InvalidOperationException( "attempt to index global 'ent' (a nil value)" );
		/*
		if ( (pos.x < cen.x + size and pos.x > cen.x - size) and (pos.y < cen.y + size and pos.y > cen.y - size) and (pos.z < cen.z + size and pos.z > cen.z - size) ) then
			if other then
				if other:GetPriority() < self:GetPriority() then
					return self
				elseif other:GetPriority() == self:GetPriority() then
					if self:GetSize() > other:GetSize() then
						return other
					end
				else
					return other
				end
			end
			return self
		end
		return other
		*/
	}

	static readonly HashSet<string> PlanetMethods = new()
	{
		"GetSunburn", "Unstable", "GetUnstable", "SetFlags", "CanTool", "GravGunPunt", "GravGunPickupAllowed", "BloomEffect", "ColorEffect",
	};

	public override bool HasMethod( string name ) => PlanetMethods.Contains( name ) || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "GetSunburn": return GetSunburn();
			case "Unstable": Unstable(); return null;
			case "GetUnstable": return GetUnstable();
			case "SetFlags": SetFlags( Arg( args, 0 ) ); return null;
			case "CanTool": return CanTool();
			case "GravGunPunt": return GravGunPunt();
			case "GravGunPickupAllowed": return GravGunPickupAllowed();
			case "BloomEffect": BloomEffect( Arg( args, 0 ), Arg( args, 1 ), Arg( args, 2 ), Arg( args, 3 ), Arg( args, 4 ), Arg( args, 5 ), Arg( args, 6 ), Arg( args, 7 ), Arg( args, 8 ) ); return null;
			case "ColorEffect": ColorEffect( Arg( args, 0 ), Arg( args, 1 ), Arg( args, 2 ), Arg( args, 3 ), Arg( args, 4 ), Arg( args, 5 ), Arg( args, 6 ), Arg( args, 7 ), Arg( args, 8 ) ); return null;
		}
		return base.Call( name, args );
	}
}
