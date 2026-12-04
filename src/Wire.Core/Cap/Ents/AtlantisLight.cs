using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/atlantis_light.lua (RononDex): the Atlantis lamp, a wire-controlled dynamic light.</summary>
public class AtlantisLight : Entity
{
	public int RenderGroup = RENDERGROUP_OPAQUE; // GAP: RenderGroup not modelled
	public string Base = "base_anim";
	public override string? Type => "anim";

	public string PrintName = "Atlantis Light";
	public string Author = "RononDex";
	public string Category = "Stargate Carter Addon Pack";

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// if SERVER then

	// AddCSLuaFile()

	public double NextUse, MaxB, MaxS, Brightness, LightSize;
	public bool On;
	public PhysObj? Phys;
	public WireColor LightColour;

	public override void Initialize()
	{
		SetSolid( SOLID_VPHYSICS );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		NextUse = CurTime();
		SetUseType( SIMPLE_USE );
		Phys = GetPhysicsObject();
		On = false;

		SetNWBool( "On", false );

		CreateWireInputs( "On", "Disable Use", "Brightness", "Size", "RGB [VECTOR]", "R", "G", "B" );
		CreateWireOutputs( "Active" );

		if ( Phys!.IsValid() )
		{
			Phys.Wake();
			Phys.SetMass( 100 );
		}

		MaxB = StarGateCfg.Get( "atlantis_light", "max_brightness", 5.0 );
		MaxS = StarGateCfg.Get( "atlantis_light", "max_size", 400.0 );
	}

	// GAP: SetNWInt takes an int, the Lua stores the (possibly fractional) wire value as is
	public void SetBrightness( double b )
	{
		Brightness = math.Clamp( b, 0, MaxB );
		SetNWInt( "Light_Brightness", (int)b );
	}

	public void SetLightSize( double size )
	{
		LightSize = math.Clamp( size, 0, MaxS );
		SetNWInt( "Light_Size", (int)size );
	}

	public void SetLightColour( double r, double g, double b )
	{
		LightColour = Color( r, g, b, 255 );
		SetNWInt( "Light_R", (int)r );
		SetNWInt( "Light_G", (int)g );
		SetNWInt( "Light_B", (int)b );
	}

	public (double r, double g, double b) GetLightColour()
	{
		var r = LightColour.R;
		var g = LightColour.G;
		var b = LightColour.B;
		return (r, g, b);
	}

	public override void Use( Entity? activator )
	{
		if ( GetWire( "Disable Use", 0 ) > 0 ) return;
		if ( NextUse < CurTime() )
		{
			if ( On )
			{
				On = false;
			}
			else
			{
				On = true;
			}
			NextUse = CurTime() + 1;
		}
		SetNWBool( "On", On );
		SetWire( "Active", On );
	}

	public override void TriggerInput( string k, object? value )
	{
		var (r, g, b) = GetLightColour();
		var v = value is Vec3 ? 0 : Convert.ToDouble( value ?? 0 );

		if ( k == "On" )
		{
			if ( v >= 1 )
			{
				On = true;
			}
			else
			{
				On = false;
			}
			SetNWBool( "On", On );
			SetWire( "Active", On );
		}
		else if ( k == "Brightness" )
		{
			SetBrightness( v );
		}
		else if ( k == "Size" )
		{
			SetLightSize( v );
		}
		else if ( k == "R" )
		{
			SetLightColour( v, g, b );
		}
		else if ( k == "G" )
		{
			SetLightColour( r, v, b );
		}
		else if ( k == "B" )
		{
			SetLightColour( r, g, v );
		}
		else if ( k == "RGB" )
		{
			var vec = (Vec3)value!;
			SetLightColour( vec.X, vec.Y, vec.Z );
		}
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "atlantis_light", () => new AtlantisLight() );
		w.Register( "atlantis_light#cl", () => new AtlantisLightCl() );
	}
}

/// <summary>lua/entities/atlantis_light.lua, the <c>if CLIENT then</c> block.</summary>
public class AtlantisLightCl : Entity
{
	public override void Draw() { DrawModel(); }

	public override bool Think()
	{
		var On = GetNWBool( "On" );
		if ( On )
		{
			Light();
		}
		return true;
	}

	public void Light()
	{
		var r = GetNWInt( "Light_R" );
		var g = GetNWInt( "Light_G" );
		var b = GetNWInt( "Light_B" );
		var pos = GetPos() + GetUp() * 35;
		var Brightness = GetNWInt( "Light_Brightness" );
		var size = GetNWInt( "Light_Size" );

		var dynlight = DynamicLight( EntIndex() );
		dynlight!.Pos = pos;
		dynlight.Brightness = Brightness;
		dynlight.Size = size;
		dynlight.Decay = size * 5;
		dynlight.r = r;
		dynlight.g = g;
		dynlight.b = b;
		dynlight.DieTime = CurTime() + 1;
	}
}
