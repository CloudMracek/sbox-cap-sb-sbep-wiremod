using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/zpm_mk3.lua (Llapp, Rafael De Jongh, Progsys): shared header, SERVER and CLIENT blocks.</summary>
/// <summary>The entities that carry the Lua field Flow of the ZPMs (v.Flow = rate): zpm_mk3, tampered_zpm.</summary>
public interface IZpmEntity
{
	double Flow { get; set; }
	// the fields the hubs read off a ZPM (v.Ent.Connected, .empty, .Energy, .MaxEnergy)
	bool Connected { get; }
	bool empty { get; }
	double Energy { get; }
	double MaxEnergy { get; }
	static void SetFlow( Entity v, double rate )
	{
		if ( v is IZpmEntity z ) z.Flow = rate;
		else v["Flow"] = rate; // v.Flow = rate on any other entity of the network: a plain field
	}
}

public class ZpmMk3Entity : Entity, IZpmEntity
{
	/*
		ZPM MK III for GarrysMod 10
		Copyright (C) 2010 Llapp
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim" --gmodentity
	public string PrintName = "Zero Point Module";
	public string Author = "Llapp, Rafael De Jongh, Progsys";
	public string WireDebugName = "ZPM MK III";
	public string Category = "Stargate Carter Addon Pack";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public bool IsZPM = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("energy")) then return end   (GAP: the modules are always on)

	// AddCSLuaFile();

	public double MaxEnergy { get; set; }
	public double Energy { get; set; }
	public double Flow { get; set; }
	public bool empty { get; set; }
	public bool Connected { get; set; }
	public int isZPM;
	/// <summary>self.Zpm of SpawnFunction: self there is the ENT table, which every instance reads through its metatable.</summary>
	public static Entity? Zpm;
	/// <summary>The globals zpms and percent of Think (no local).</summary>
	static double zpms, percent;

	public override void Initialize()
	{
		SetModel( "models/pg_props/pg_zpm/pg_zpm.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.SetMass( 10 );
		}
		//self:AddResource("ZPMs",1);
		//self:SupplyResource("ZPMs",1);
		//self:AddResource("ZPMO",10000000);
		AddResource( "energy", StarGateCfg.Get( "zpm_mk3", "energy_capacity", 1000000.0 ) );
		SupplyResource( "energy", StarGateCfg.Get( "zpm_mk3", "energy_capacity", 1000000.0 ) );
		MaxEnergy = StarGateCfg.Get( "zpm_mk3", "capacity", 88000000.0 );
		Energy = StarGateCfg.Get( "zpm_mk3", "capacity", 88000000.0 );
		CreateWireOutputs( "Active", "ZPM %", "ZPM Energy" );
		Skin( 2 );
		empty = false;
		Connected = false;
		Flow = 0;
		isZPM = 1;
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = ents.Create( "zpm_mk3" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 0 ) );
		e.DrawShadow( true );
		e.SetVar( "Owner", p );
		e.Spawn();
		e.Activate();
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360
		e.SetAngles( ang );
		Zpm = e;
		return e;
	}

	public void Skin( int a )
	{
		if ( a == 1 )
		{
			SetSkin( 1 );
			SetNetworkedInt( "zpmyellowlightalpha", 155 );
		}
		else if ( a == 2 )
		{
			SetSkin( 0 );
			SetNWInt( "zpmyellowlightalpha", 1 );
		}
	}

	public override bool Think()
	{
		if ( empty || !StarGate.HasResourceDistribution ) return false;
		// if(self.Entity:SetNetworkedEntity("ZPM",self.Zpm)==NULL)then self.Entity:SetNetworkedEntity("ZPM",self.Zpm) end
		// (SetNetworkedEntity returns nothing, so the comparison with NULL is false: the call is made once, the body never)
		SetNetworkedEntity( "ZPM", Zpm );

		var energy = GetResource( "energy" );

		if ( Flow == 0 )
		{
			/*local entTable = RD.GetEntityTable(self);
			local netTable = RD.GetNetTable(entTable["network"]);
			local entities = netTable["entities"]; */
			var entities = StarGate.WireRD.GetEntListTable( this );

			if ( entities != null )
			{
				zpms = 0;
				var zpmsarray = new List<Entity>();
				foreach ( var v in entities )
				{
					if ( IsValid( v ) )
					{
						if ( true ) // v.isZPM != NULL: nil is never NULL, so every valid entity of the network counts
						{
							zpms = zpms + 1;
							zpmsarray.Add( v );
						}
					}
				}

				var nw_capacity = GetNetworkCapacity( "energy" );
				var rate = ( nw_capacity - energy ) / zpms;

				foreach ( var v in zpmsarray )
				{
					IZpmEntity.SetFlow( v, rate );
				}
			}
		}

		var active = 1;
		//local my_capacity = self:GetUnitCapacity("energy");
		//local nw_capacity = self:GetNetworkCapacity("energy");
		//if(my_capacity ~= nw_capacity)then
		if ( StarGate.WireRD.Connected( this ) )
		{
			if ( !Connected )
			{
				Skin( 1 );
				Connected = true;
			}
		}
		else
		{
			if ( Connected )
			{
				Skin( 2 );
				Connected = false;
			}
		}
		if ( Energy > 0 )
		{
			var my_capacity = GetUnitCapacity( "energy" );
			var nw_capacity = GetNetworkCapacity( "energy" );
			percent = ( Energy / MaxEnergy ) * 100;
			if ( energy < nw_capacity )
			{
				//local rate = (my_capacity+nw_capacity)/2;
				var rate = Flow;
				rate = math.Clamp( rate, 0, Energy );
				rate = math.Clamp( rate, 0, nw_capacity - energy );
				SupplyResource( "energy", rate );
				Energy = Energy - rate;
			}
		}
		else
		{
			percent = 0;
			Energy = 0;
			active = 0;
			empty = true;
			Skin( 2 );
			//if (self.HasRD) then StarGate.WireRD.OnRemove(self,true) end;
			AddResource( "energy", 0 );
			Connected = false;
		}

		Flow = 0;

		SetWire( "Active", active );
		SetWire( "ZPM Energy", Math.Floor( Energy ) );
		SetWire( "ZPM %", percent );
		Output( percent, Energy );
		NextThink( CurTime() + 0.01 );
		return true;
	}

	public void Output( double perc, double eng )
	{
		var add = "Disconnected";
		if ( Connected ) add = "Connected";
		if ( Energy <= 0 ) add = "Depleted";
		SetNWString( "add", add );
		SetNWString( "perc", Lua.Num( perc ) );
		SetNWString( "eng", Lua.Num( Math.Floor( eng ) ) );
	}

	// end

	// if CLIENT then (ZpmMk3Cl)

	public static void Register( GmodWorld w )
	{
		w.Register( "zpm_mk3", () => new ZpmMk3Entity(), ZpmMk3Entity.SpawnFunction );
		w.Register( "zpm_mk3#cl", () => new ZpmMk3Cl() );
	}
}

public class ZpmMk3Cl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("zpm_mk3",SGLanguage.GetMessage("stool_zpm_mk3")); end

	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end   (GAP: always there)

	public MaterialRef ZpmSprite;

	public Vec3[] SpritePositions = {
		new Vec3( 0, 0, 5 ),
		new Vec3( 0, 0, 3 ),
		new Vec3( 0, 0, 0 ),
		new Vec3( 0, 0, -3 ),
		new Vec3( 0, 0, -5 ),
	};

	public int Zpm_hud;

	static string add = "", perc = "", eng = ""; // the globals of the HUDPaint function

	public ZpmMk3Cl()
	{
		surface.CreateFont( "center2", new Dictionary<string, object?> { ["font"] = "Arial", ["size"] = 16, ["weight"] = 500, ["antialias"] = true, ["additive"] = false } );
		surface.CreateFont( "header", new Dictionary<string, object?> { ["font"] = "Arial", ["size"] = 12, ["weight"] = 500, ["antialias"] = true, ["additive"] = false } );
		surface.CreateFont( "center", new Dictionary<string, object?> { ["font"] = "Arial", ["size"] = 15, ["weight"] = 500, ["antialias"] = true, ["additive"] = true } );

		ZpmSprite = StarGate.MaterialFromVMT(
			"ZpmSprite",
			"\"Sprite\"\n\t{\n\t\t\"$spriteorientation\" \"vp_parallel\"\n\t\t\"$spriteorigin\" \"[ 0.50 0.50 ]\"\n\t\t\"$basetexture\" \"sprites/glow04\"\n\t\t\"$spriterendermode\" 5\n\t}" );

		Zpm_hud = surface.GetTextureID( "VGUI/resources_hud/zpm" );
	}

	public override void Initialize()
	{
		SetNetworkedString( "add", "Disconnected" );
		SetNWString( "perc", "0" );
		SetNWString( "eng", "0" );
	}

	public override void Draw()
	{
		DrawModel();
		hook.Remove( "HUDPaint", tostring( this ) + "ZMK" );
		if ( !StarGate.VisualsMisc( "cl_draw_huds", true ) ) return;
		if ( LocalPlayer().GetEyeTrace().Entity == this && EyePos().Distance( GetPos() ) < 1024 )
		{
			hook.Add( "HUDPaint", tostring( this ) + "ZMK", a =>
			{
				var w = 0;
				var h = 260;
				surface.SetTexture( Zpm_hud );
				surface.SetDrawColor( new WireColor( 255, 255, 255, 255 ) );
				surface.DrawTexturedRect( ScrW() / 2 + 6 + w, ScrH() / 2 - 50 - h, 180, 360 );

				surface.SetFont( "center2" );
				surface.SetFont( "header" );

				draw.DrawText( "ZPM MK 3", "header", ScrW() / 2 + 58 + w, ScrH() / 2 + 41 - h, new WireColor( 0, 255, 255, 255 ), 0 );
				if ( SGLanguage.GetMessage != null )
				{
					draw.DrawText( SGLanguage.GetMessage( "hud_status" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 65 - h, new WireColor( 209, 238, 238, 255 ), 0 );
					draw.DrawText( SGLanguage.GetMessage( "hud_energy" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 115 - h, new WireColor( 209, 238, 238, 255 ), 0 );
					draw.DrawText( SGLanguage.GetMessage( "hud_capacity" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 165 - h, new WireColor( 209, 238, 238, 255 ), 0 );
				}

				if ( IsValid( this ) )
				{
					add = GetNetworkedString( "add" );
					perc = GetNWString( "perc" );
					eng = GetNWString( "eng" );
				}

				surface.SetFont( "center" );

				var color = new WireColor( 0, 255, 0, 255 );
				if ( add == "Disconnected" || add == "Depleted" )
				{
					color = new WireColor( 255, 0, 0, 255 );
				}
				if ( ( tonumber( perc ) ?? 0 ) > 0 )
				{
					perc = string.Format( "{0:F6}", Convert.ToDouble( perc ) ); // string.format("%f",perc)
				}

				if ( SGLanguage.GetMessage != null )
				{
					draw.SimpleText( SGLanguage.GetMessage( "hud_sts_" + add.ToLowerInvariant() ), "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 85 - h, color, 0 );
				}
				draw.SimpleText( tostring( eng ), "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 135 - h, new WireColor( 255, 255, 255, 255 ), 0 );
				draw.SimpleText( tostring( perc ) + "%", "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 185 - h, new WireColor( 255, 255, 255, 255 ), 0 );
				return null;
			} );
		}
		render.SetMaterial( ZpmSprite );
		var alpha = GetNWInt( "zpmyellowlightalpha" );
		var col = new WireColor( 255, 165, 0, alpha );
		for ( var i = 1; i <= 5; i++ )
		{
			var size = 9;
			if ( i == 3 )
			{
				size = 8;
			}
			else if ( i == 4 )
			{
				size = 7;
			}
			else if ( i == 5 )
			{
				size = 6;
			}
			render.DrawSprite( LocalToWorld( SpritePositions[i - 1] ), size, size, col );
		}
	}

	public override void OnRemove()
	{
		hook.Remove( "HUDPaint", tostring( this ) + "ZMK" );
	}
}
