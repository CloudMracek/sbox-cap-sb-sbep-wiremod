using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/minidrone_key_ent.lua (Minidrone Platform Key, Copyright (C) 2010 Madman07): the SERVER block. The CLIENT block is <see cref="MinidroneKeyEntCl"/>.</summary>
public class MinidroneKeyEnt : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Minidrone Platform Key";
	public string Author = "Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Minidrone Platform Key";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();
	public bool CanTouch;
	/// <summary>self.MiniDronePlatform, set by the minidrone platform that drops the key.</summary>
	public Entity? MiniDronePlatform;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Minidrone Platform Key" );
		SetModel( "models/Madman07/minidrone_platform/key_w.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		CanTouch = false;
		timer.Create( EntIndex() + "Touch", 1, 1, () => { CanTouch = true; } );
	}

	//-----------------------------------Touch----------------------------------

	public override void StartTouch( Entity ply )
	{
		if ( CanTouch && ply.IsPlayer() && !ply.HasWeapon( "minidrone_key" ) )
		{
			ply["MiniDronePlatform"] = MiniDronePlatform;
			ply.SetNetworkedEntity( "DronePlatform", MiniDronePlatform );
			ply.Give( "minidrone_key" );
			Remove();
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "minidrone_key_ent", StarGate.CAP_GmodDuplicator, "Data" ) end  (the duplicator is the engine layer's)

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "minidrone_key_ent", () => new MinidroneKeyEnt() );
		w.Register( "minidrone_key_ent#cl", () => new MinidroneKeyEntCl() );
		MinidroneKeyEntCl.Load( w );
	}
}

/// <summary>lua/entities/minidrone_key_ent.lua, the <c>if CLIENT then</c> block.</summary>
public class MinidroneKeyEntCl : Entity
{
	// local default / local noglow: file locals of the client's Lua state, one set per world
	static MaterialRef Default { get => (MaterialRef)GmodWorld.Current.Wire.Globals["minidrone_key_ent#cl.default"]; set => GmodWorld.Current.Wire.Globals["minidrone_key_ent#cl.default"] = value; }
	static TextureRef Noglow { get => (TextureRef)GmodWorld.Current.Wire.Globals["minidrone_key_ent#cl.noglow"]; set => GmodWorld.Current.Wire.Globals["minidrone_key_ent#cl.noglow"] = value; }

	public static void Load( GmodWorld w )
	{
		w.Enter();
		Default = Material( "madman07/minidrone_platform/key" );
		Noglow = Material( "madman07/minidrone_platform/key" ).GetTexture( "$basetexture" );
	}

	public override void Initialize() //shutdown old effect if needed
	{
		Default.SetTexture( "$basetexture", Noglow );
		Default.SetInt( "$selfillum", 0 );
	}

	public override void Draw()
	{
		var mat = new Wire.Gmod.Matrix();
		mat.Scale( new Vec3( 2, 2, 2 ) );
		EnableMatrix( "RenderMultiply", mat );
		DrawModel();
	}
}
