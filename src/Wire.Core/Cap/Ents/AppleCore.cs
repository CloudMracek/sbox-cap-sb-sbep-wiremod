using System.Collections.Generic;
using Wire.Cap.GateExtras;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/apple_core.lua (Apple Core, Copyright (C) 2011 Madman07): SERVER block and CLIENT block (registered as apple_core#cl).</summary>
public class AppleCoreEntity : Entity
{
	/*
		Apple Core
		Copyright (C) 2011 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Apple Core";
	public string Author = "assassin21, Rafael De Jongh, Madman07";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Apple Core";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public bool IsNode = true; // if (Environments) then ENT.IsNode = false else ENT.IsNode = true end   (GAP: no Environments addon)

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	public bool HaveRD3;
	public Entity? Console;
	public Entity? Light;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Apple Core" );
		SetModel( "models/Assassin21/apple_core/core.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		HaveRD3 = false;
		// if (CAF and CAF.GetAddon("Resource Distribution")) then self.HaveRD3 = true end --RD3 needed!   (GAP: no CAF / Resource Distribution, HaveRD3 stays false)

		// if self.HaveRD3 then -- Life Support
		//   if (WireAddon) then self.Outputs = WireLib.CreateOutputs( self.Entity, {"Water","Steam","Energy","ZPH","Oxygen"}); end
		//   self.netid = CAF.GetAddon("Resource Distribution").CreateNetwork(self);
		//   self:SetNetworkedInt( "netid", self.netid ); self.range = 2048; self:SetNetworkedInt( "range", self.range );
		//   self.RDEnt = CAF.GetAddon("Resource Distribution");
		// end
	}

	//-----------------------------------SPAWN----------------------------------

	public void SpawnConsole( Entity? p )
	{
		var data = GetAttachment( LookupAttachment( "Console" ) );
		if ( data == null ) return;

		var ent = (DestinyConsoleEntity)ents.Create( "destiny_console" );
		ent.SetAngles( data.Ang - new Ang( 0, 90, 0 ) );
		ent.SetPos( data.Pos );
		ent.SetParent( this );
		ent.Spawn();
		ent.SetModel( "models/Iziraider/destiny_dhd/body2.mdl" );
		ent.Core = this;
		ent.HaveCore = true;
		ent.Owner = Owner;
		Console = ent;
		SetNetworkedEntity( "Console", Console );
		ent.SetNWBool( "Core", true );
		if ( /* CPPI and */ IsValid( p ) /* and ent.CPPISetOwner */ ) ent.CPPISetOwner( p ); // GAP: CPPI only records the owner
		constraint.Weld( ent, this, 0, 0, 0, true );
	}

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_applecore_max" ).GetInt();
		if ( ply.GetCount( "CAP_applecore" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_app_core\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y - 60, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y-60) % 360;

		var ent = (AppleCoreEntity)ents.Create( "apple_core" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		ent.SpawnConsole( ply );

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );

		ply.AddCount( "CAP_applecore", ent );
		return ent;
	}

	//-----------------------------------RESOURCE DISTRIBUTION----------------------------------

	public override bool Think()
	{
		if ( HaveRD3 /* and self.RDEnt.GetNetTable */ )
		{
			// GAP: no Resource Distribution (HaveRD3 is never true): the nettable resources go to the wire outputs Water, Steam, Energy, ZPH and Oxygen,
			// and entities / nodes farther than self.range are Unlink()ed with the metal_computer_impact_bullet1-3.wav sound.
		}

		NextThink( CurTime() + 1 );
		return true;
	}

	public override void OnRemove()
	{
		if ( IsValid( Console ) ) Console!.Remove();

		if ( IsValid( Light ) )
		{
			Light!.Fire( "TurnOn", "", 0 );
			Light.Remove();
			Light = null;
		}

		if ( HaveRD3 /* and CAF */ )
		{
			// CAF.GetAddon("Resource Distribution").UnlinkAllFromNode(self.netid)
			// CAF.GetAddon("Resource Distribution").RemoveRDEntity(self)
			// if not (WireAddon == nil) then Wire_Remove(self.Entity) end
		}

		if ( IsValid( Console ) )
		{
			Console!.Remove();
		}

		if ( timer.Exists( "Light" + EntIndex() ) ) timer.Destroy( "Light" + EntIndex() );

		Remove();
	}

	public void SetCustomNodeName( string? name )
	{
	}

	public void SetActive( object? value, Entity? caller )
	{
	}

	public void Repair()
	{
	}

	public void SetRange( object? range )
	{
	}

	public void OnRestore()
	{
		// if not (WireAddon == nil) then Wire_Restored(self.Entity) end   (GAP: Wire_Restored is the engine's restore of wire links, nothing to restore here)
	}

	// (the first PreEntityCopy / PostEntityPaste of the Lua is commented out: "why only rd3? its calling from wire_rd")

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		if ( IsValid( Console ) )
		{
			dupeInfo["Console"] = Console!.EntIndex();
		}
		// (the WireData / ScreenText / RD3 lines of the Lua are commented out)

		duplicator.StoreEntityModifier( this, "APDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}
	// duplicator.RegisterEntityModifier( "APDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["APDupeInfo"]!;

		if ( dupeInfo.ContainsKey( "Console" ) )
		{
			Console = SgTurretBaseEntity.Created( CreatedEntities, dupeInfo["Console"] );
			SetNWEntity( "Console", Console );
			var con = (DestinyConsoleEntity)Console!;
			con.Core = this;
			con.HaveCore = true;
			con.Owner = Owner;
			SetNetworkedEntity( "Console", Console );
			con.SetNWBool( "Core", true );
		}

		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { OnRemove(); return; }
		var PropLimit = GetConVar( "CAP_applecore_max" ).GetInt();
		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "CAP_applecore" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_app_core\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				OnRemove();
				return;
			}
		}

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)

		if ( IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "CAP_applecore", this );
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );

	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "apple_core", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_applecore_max", "1" ); // convars.lua {"Apple Core", "applecore", 1}
		w.Register( "apple_core", () => new AppleCoreEntity(), AppleCoreEntity.SpawnFunction );
		w.Register( "apple_core#cl", () => new AppleCoreCl() );
	}
}

/// <summary>lua/entities/apple_core.lua, the <c>if CLIENT then</c> block.</summary>
public class AppleCoreCl : Entity
{
	public string Category = "Stargate Carter Addon Pack";
	public string PrintName = "Apple Core";

	// ENT.RenderGroup = RENDERGROUP_BOTH (GAP: RenderGroup is not modelled)
	public int HoloText = surface.GetTextureID( "VGUI/resources_hud/sgu_screen" );
	public static readonly bool Font = MakeFont();

	static bool MakeFont()
	{
		surface.CreateFont( "AppleCore", new Dictionary<string, object?>
		{
			["font"] = "coolvetica",
			["size"] = 50,
			["weight"] = 400,
			["antialias"] = true,
			["additive"] = false,
		} );
		return true;
	}

	public Wire.Gmod.ParticleEmitter? Emitter;
	public int Wire;
	public string NameA = "", NameB = "", NameC = "", NameD = "", NameE = "", NameF = "", NameG = "", NameH = "";
	public int ValueA, ValueB, ValueC, ValueD, ValueE, ValueF, ValueG, ValueH;
	public double SmokeTime;
	public Entity? Console;
	public DLight? Light;

	public AppleCoreCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_main_cat" );
			PrintName = SGLanguage.GetMessage( "entity_apple_core" );
		}
	}

	public override void Initialize()
	{
		Emitter = new Wire.Gmod.ParticleEmitter( GetPos() );
		Wire = 0;

		NameA = "";
		NameB = "";
		NameC = "";
		NameD = "";
		NameE = "";
		NameF = "";
		NameG = "";
		NameH = "";

		ValueA = 0;
		ValueB = 0;
		ValueC = 0;
		ValueD = 0;
		ValueE = 0;
		ValueF = 0;
		ValueG = 0;
		ValueH = 0;

		SmokeTime = CurTime();
	}

	public override bool Think()
	{
		if ( IsValid( Console ) )
		{
			Wire = Console!.GetNetworkedInt( "Wire", 0 );

			NameA = Console.GetNWString( "NameA", "" );
			NameB = Console.GetNWString( "NameB", "" );
			NameC = Console.GetNWString( "NameC", "" );
			NameD = Console.GetNWString( "NameD", "" );
			NameE = Console.GetNWString( "NameE", "" );
			NameF = Console.GetNWString( "NameF", "" );
			NameG = Console.GetNWString( "NameG", "" );
			NameH = Console.GetNWString( "NameH", "" );

			ValueA = Console.GetNWInt( "ValueA", 0 );
			ValueB = Console.GetNWInt( "ValueB", 0 );
			ValueC = Console.GetNWInt( "ValueC", 0 );
			ValueD = Console.GetNWInt( "ValueD", 0 );
			ValueE = Console.GetNWInt( "ValueE", 0 );
			ValueF = Console.GetNWInt( "ValueF", 0 );
			ValueG = Console.GetNWInt( "ValueG", 0 );
			ValueH = Console.GetNWInt( "ValueH", 0 );
		}
		else
		{
			Console = GetNWEntity( "Console" );
		}
		if ( StarGate.VisualsMisc( "cl_applecore_smoke" ) && Wire > 0 && CurTime() > SmokeTime )
		{
			SmokeTime = CurTime() + 0.2;
			Smoke();
		}
		if ( StarGate.VisualsMisc( "cl_applecore_light" ) && Wire > 0 )
		{
			if ( Light == null )
			{
				var dlight = DynamicLight( EntIndex() + "light" );
				if ( dlight != null )
				{
					dlight.Pos = LocalToWorld( new Vec3( 0, 0, 100 ) );
					dlight.r = 255;
					dlight.g = 255;
					dlight.b = 255;
					dlight.Brightness = 7;
					dlight.Decay = 0;
					dlight.Size = 150;
					dlight.DieTime = CurTime() + 0.25;
					Light = dlight;
					timer.Create( "Light" + EntIndex(), 0.1, 0, () =>
					{
						if ( IsValid( this ) )
						{
							Light!.Pos = LocalToWorld( new Vec3( 0, 0, 100 ) );
							Light.DieTime = CurTime() + 0.25;
						}
					} );
				}
			}
		}
		else
		{
			if ( timer.Exists( "Light" + EntIndex() ) ) { timer.Destroy( "Light" + EntIndex() ); }

			Light = null;
		}
		return false;
	}

	public override void Draw()
	{
		DrawModel();

		if ( IsValid( Console ) )
		{
			if ( Wire > 0 )
			{
				var col = new WireColor( 255, 255, 255 );
				var factor = 5;

				var data = GetAttachment( LookupAttachment( "Screen2" ) );
				if ( data == null ) return;
				var ang = data.Ang;
				ang = ang.RotateAroundAxis( data.Ang.Forward(), 90 );

				for ( var i = 1; i <= 2; i++ )
				{
					cam.Start3D2D( data.Pos, ang, 0.1 );
					surface.SetTexture( HoloText );
					surface.SetDrawColor( new WireColor( 255, 255, 255, 255 ) );
					surface.DrawTexturedRect( -50 * factor, -30 * factor, 100 * factor, 60 * factor );

					draw.SimpleText( NameA, "AppleCore", -10 * factor, -19 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( ValueA.ToString(), "AppleCore", 25 * factor, -19 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( NameB, "AppleCore", -10 * factor, -8 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( ValueB.ToString(), "AppleCore", 25 * factor, -8 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );

					draw.SimpleText( NameC, "AppleCore", -10 * factor, 6 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( ValueC.ToString(), "AppleCore", 25 * factor, 6 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( NameD, "AppleCore", -10 * factor, 18 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( ValueD.ToString(), "AppleCore", 25 * factor, 18 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					cam.End3D2D();

					ang = ang.RotateAroundAxis( GetAngles().Up(), 180 );
				}

				var data2 = GetAttachment( LookupAttachment( "Screen1" ) );
				if ( data2 == null ) return;
				var ang2 = data2.Ang;
				ang2 = ang2.RotateAroundAxis( data2.Ang.Forward(), 90 );

				for ( var i = 1; i <= 2; i++ )
				{
					cam.Start3D2D( data2.Pos, ang2, 0.1 );
					surface.SetTexture( HoloText );
					surface.SetDrawColor( new WireColor( 255, 255, 255, 255 ) );
					surface.DrawTexturedRect( -50 * factor, -30 * factor, 100 * factor, 60 * factor );

					draw.SimpleText( NameE, "AppleCore", -10 * factor, -19 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( ValueE.ToString(), "AppleCore", 25 * factor, -19 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( NameF, "AppleCore", -10 * factor, -8 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( ValueF.ToString(), "AppleCore", 25 * factor, -8 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );

					draw.SimpleText( NameG, "AppleCore", -10 * factor, 6 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( ValueG.ToString(), "AppleCore", 25 * factor, 6 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( NameH, "AppleCore", -10 * factor, 18 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					draw.SimpleText( ValueH.ToString(), "AppleCore", 25 * factor, 18 * factor, col, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
					cam.End3D2D();

					ang2 = ang2.RotateAroundAxis( GetAngles().Up(), 180 );
				}

			}
		}
	}

	public void Smoke()
	{
		var roll = math.Rand( -90, 90 );
		var ran = math.Rand( 160, 200 );

		var selfpos = GetPos();
		var up = GetUp() * 110;

		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", selfpos + up );
		particle.SetDieTime( 3 );
		particle.SetStartAlpha( 50 );
		particle.SetEndAlpha( 10 );
		particle.SetStartSize( 40 );
		particle.SetEndSize( 40 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		particle.SetGravity( new Vec3( 0, 0, -25 ) );

		//self.Emitter:Finish();
	}
}
