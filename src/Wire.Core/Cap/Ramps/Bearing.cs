using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ramps;

/// <summary>lua/entities/bearing.lua (Llapp), the SERVER block: the bearing of the Universe gate. stargate_universe calls <see cref="BearingEntity.Bearing"/>(skin).</summary>
public class BearingEntity : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Gate bearing";
	public string Author = "Llapp";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Gate bearing";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see RampClasses.Register)
	// AddCSLuaFile()

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		//################# Set physic and entity properties
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.SetMass( 400 );
		}

		CreateWireOutputs( "Activated" );
	}

	/// <summary>ENT:Bearing(skin): a nil skin (the Lua call with no argument) is <c>false</c> here. (The class is BearingEntity: a member cannot carry the name of its class.)</summary>
	public void Bearing( bool skin )
	{
		if ( skin )
		{
			Fire( "skin", 1 );
			SetNetworkedBool( "bearing", true );
			SetWire( "Activated", true );
		}
		else
		{
			Fire( "skin", 2 );
			SetNetworkedBool( "bearing", false ); // Dynamic light of the bearing
			SetWire( "Activated", false );
		}
	}

	// end

	/// <summary>The file body at load: scripted_ents.Register of "bearing" (server and client class) and the client language.Add.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "bearing", () => new BearingEntity() );
		w.Register( "bearing#cl", () => new BearingCl() );
		language.Add( "bearing", SGLanguage.GetMessage( "stool_bearing" ) );
	}
}

/// <summary>lua/entities/bearing.lua, the <c>if CLIENT then</c> block: the sprite and the dynamic light of the bearing.</summary>
public sealed class BearingCl : Entity
{
	public WireColor BearingColor = Color( 255, 255, 255 );

	public const int RenderGroup = RENDERGROUP_OPAQUE;
	public Vec3 SpritePositions = new( 0, 0, 5 );
	public Vec3 LightPositions = new( 0, 0, 5 );
	public MaterialRef BearingSprite = Material( "effects/multi_purpose_noz" );

	double NextLight;

	public override void Draw()
	{
		DrawModel();
		render.SetMaterial( BearingSprite );
		var col = Color( 255, 255, 255, 50 );
		if ( GetNetworkedBool( "bearing", false ) )
		{
			var endpos = LocalToWorld( SpritePositions );
			if ( StarGate.LOSVector( Gmod.Gmod.EyePos(), endpos, LocalPlayer(), 10 ) )
			{
				render.DrawSprite( endpos, 46, 46, col );
			}
		}
	}

	static readonly List<Entity> stargates = new();
	public override void Initialize()
	{
		stargates.Add( this ); // table.insert(stargates,self.Entity)
	}

	public override bool Think()
	{
		if ( !StarGate.VisualsMisc( "cl_stargate_un_dynlights" ) ) return false;
		if ( NextLight < CurTime() )
		{
			NextLight = CurTime() + 0.001;
			if ( GetNWBool( "bearing", false ) )
			{
				var dlight = DynamicLight( EntIndex() );
				if ( dlight != null )
				{
					dlight.Pos = LocalToWorld( LightPositions );
					dlight.r = BearingColor.R;
					dlight.g = BearingColor.G;
					dlight.b = BearingColor.B;
					dlight.Brightness = 0.5;
					dlight.Decay = 150;
					dlight.Size = 250;
					dlight.DieTime = CurTime() + 0.5;
				}
			}
		}
		return false;
	}
}
