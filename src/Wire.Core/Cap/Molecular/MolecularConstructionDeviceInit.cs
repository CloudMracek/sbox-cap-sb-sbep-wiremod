using System;
using System.Collections.Generic;
using Wire.Cap.Shield;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Molecular;

/// <summary>One row of the local server-side table MCDEntities (model, stop, pos, check, type).</summary>
public sealed class MCDInfo
{
	public string? Model;
	public double? Stop;
	public double? Pos;
	public string? Check;
	public string? Type;
}

/// <summary>
/// lua/entities/molecular_construction_device/init.lua (Copyright (C) 2010 Llapp, AlexALX): the SERVER half of the MCD.
/// GAPS: the networked "Progress" / "Advance" values hold fractions in the Lua, so they go through SetNWFloat / GetNWFloat (the shim's NWInt is an int);
/// ents.Create of a class that is not registered answers NULL in GMod and the shim makes a bare entity, so StartCreate tests <see cref="GmodWorld.IsRegistered"/>
/// where the Lua tests IsValid(e);
/// CPPI is nil in S&amp;box (the CPPISetOwner lines never run); util.AddNetworkString is a no-op of the shim.
/// </summary>
public sealed class MolecularConstructionDeviceEntity : MolecularConstructionDevice
{
	/*
		molecular construction device for GarrysMod10
		Copyright (C) 2010  Llapp, AlexALX
	*/

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua");

	public Dictionary<string, string> Sounds = new()
	{
		["Idle"] = Sound( "tech/mcd_idle.wav" ),
	};

	const string shield_model = "models/micropro/shield_gen.mdl";
	// local server-size table with all needed information
	static readonly Dictionary<string, MCDInfo> MCDEntities = new()
	{
		["tollan_disabler"] = new MCDInfo { Model = "models/iziraider/disabler/disabler.mdl", Stop = 35.2, Pos = 58.2 },
		["cloaking_generator"] = new MCDInfo { Model = shield_model, Check = "stargate_cloaking", Pos = 58.2 },
		["shield_generator"] = new MCDInfo { Model = shield_model, Check = "stargate_shield", Pos = 58.2 },
		["jamming_device"] = new MCDInfo { Model = shield_model, Check = "jamming" },
		["zpm_mk3"] = new MCDInfo { Stop = 40.5, Pos = 62.9 },
		["arthur_mantle"] = new MCDInfo { Type = "ent", Stop = 34.2 },
		["telchak"] = new MCDInfo { Type = "ent", Stop = 34.2 },
		["naquadah_generator"] = new MCDInfo { Check = "naq_gen_mks", Stop = 33 },
		["replicator"] = new MCDInfo { Model = "models/pg_props/pg_stargate/pg_replicator.mdl" },
		["fnp90"] = new MCDInfo { Model = "models/boba_fett/p90/w_smg_p90.mdl", Type = "swep" },
		["weapon_zat"] = new MCDInfo { Model = "models/w_zat.mdl", Type = "swep", Stop = 36 },
		["weapon_asura"] = new MCDInfo { Model = "models/micropro/asuragun/w_asugun/w_asugun.mdl", Type = "swep", Stop = 38 },
		["sg_medkit"] = new MCDInfo { Model = "models/pg_props/pg_weapons/pg_healthkit_w.mdl", Type = "swep", Stop = 35.2 },
		["naquadah_bottle"] = new MCDInfo(),
	};

	public bool Create_, InitCreate, Undone, Forw, Start, AtlSkin;
	public double EntProgress, Progress, StartEffect, molecular, Mul, AdvanceTimer, Speed, y;
	public bool CheckRights;
	public Entity? Player;
	public WireColor EffDColor, EffColor;
	public Entity? Ent;
	public string? CreateClass;
	public string? MCD_RealClass;
	public double ColorR, ColorG, ColorB;
	public string Material_ = "";

	public override void Initialize()
	{
		SetModel( "models/MarkJaw/mcd/mcd.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		var phys = GetPhysicsObject();
		if ( phys!.IsValid() )
		{
			phys.EnableMotion( false );
			phys.SetMass( 2000 );
		}
		Create_ = false; // self.Create
		InitCreate = true;
		SetNetworkedInt( "EntProgress", 0 );
		EntProgress = 0;
		Progress = 0;
		SetNWFloat( "Progress", 0 );
		Undone = false;
		StartEffect = 0;
		Forw = true;
		molecular = 0;
		Mul = 0;
		Start = false;
		Player = null;
		AdvanceTimer = 0;
		AtlSkin = false;
		SetUseType( SIMPLE_USE );

		EffDColor = Color( 247, 51, 12, 0 );
		EffColor = EffDColor;
		SetNWVector( "EffColor", new Vec3( EffColor.R, EffColor.G, EffColor.B ) );

		Speed = StarGateCfg.Get<double>( "mcd", "speed", 100 ) / 100; // StarGate.CFG:Get
		CheckRights = StarGateCfg.Get<bool>( "mcd", "check_rights", true );

		if ( StarGate.HasWire )
		{
			CreateWireInputs( "Alternative Skin", "Effect Color [VECTOR]", "Class Name [STRING]", "Create" );
			CreateWireOutputs( "Active", "Creation Class [STRING]", "Percent Completed", "Conscruction Complete" );
		}
	}

	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Alternative Skin" )
		{
			if ( Convert.ToDouble( v ) >= 1 )
			{
				AtlSkin = true;
				if ( Create_ )
				{
					SetMaterial( "MarkJaw/mcd/mcd_on_atl.vmt" );
				}
				else
				{
					SetMaterial( "MarkJaw/mcd/mcd_atl.vmt" );
				}
			}
			else
			{
				AtlSkin = false;
				if ( Create_ )
				{
					SetMaterial( "MarkJaw/mcd/mcd_on.vmt" );
				}
				else
				{
					SetMaterial( "MarkJaw/mcd/mcd.vmt" );
				}
			}
		}
		else if ( k == "Effect Color" )
		{
			var vv = v is Vec3 vec ? vec : Vec3.Zero;
			if ( vv == new Vec3( 0, 0, 0 ) )
			{
				EffColor = EffDColor;
			}
			else
			{
				EffColor = Color( math.Clamp( vv.X, 0, 255 ), math.Clamp( vv.Y, 0, 255 ), math.Clamp( vv.Z, 0, 255 ) );
			}
			SetNWVector( "EffColor", new Vec3( EffColor.R, EffColor.G, EffColor.B ) );
			if ( IsValid( Ent ) ) { Ent!.SetColor( EffColor ); }
		}
		else if ( k == "Class Name" )
		{
			var s = v as string;
			if ( s != "" ) { CreateClass = s; }
			else { CreateClass = null; }
		}
		else if ( k == "Create" && Convert.ToDouble( v ) > 0 )
		{
			if ( CreateClass != null && IsValid( Owner ) )
			{
				StartCreate( CreateClass, Owner );
			}
		}
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;

		if ( IsValid( p ) )
		{
			var PropLimit = GetConVar( "CAP_mcd_max" ).GetInt();
			if ( p.GetCount( "CAP_mcd" ) + 1 > PropLimit )
			{
				p.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_mcd\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				return null;
			}
		}

		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 90, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+90) % 360;
		var pos = t.HitPos + new Vec3( 0, 0, 0 );
		var e = ents.Create( "molecular_construction_device" );
		e.SetPos( pos );
		e.SetAngles( ang );
		e.DrawShadow( true );
		e.SetVar( "Owner", p );
		e.Spawn();
		e.Activate();
		e.Owner = p;
		if ( IsValid( p ) )
		{
			p.AddCount( "CAP_mcd", e );
		}
		return e;
	}

	public override void Use( Entity? ply )
	{
		if ( !Create_ && Forw )
		{
			net.Start( "MCD" );
			net.WriteEntity( this );
			var classes = new Dictionary<string, object?>();
			foreach ( var (k, v) in MCDEntities )
			{
				if ( k == "replicator" ) continue;
				var pl = ply;
				if ( !CheckRights ) pl = null;
				if ( !StarGate.NotSpawnable( v.Check ?? k, pl, v.Type ?? "tool", true ) )
				{
					classes[k] = true;
				}
			}
			net.WriteTable( classes );
			net.Send( ply );
			Player = ply;
		}
	}

	public override bool Think()
	{
		if ( Create_ )
		{
			if ( !IsValid( Ent ) )
			{
				Create_ = false;
				SetNWInt( "EntProgress", 0 );
				SetNWFloat( "Progress", 0 );
				InitCreate = true;
				return false;
			}
			if ( InitCreate )
			{
				InitCreate = false;
				Forw = false;
				if ( AtlSkin )
				{
					SetMaterial( "MarkJaw/mcd/mcd_on_atl.vmt" );
				}
				else
				{
					SetMaterial( "MarkJaw/mcd/mcd_on.vmt" );
				}
				SetNWBool( "IdleSound", true );
				var color = Ent!.GetColor();
				var r = color.R; var g = color.G; var b = color.B; var a = color.A;
				ColorR = r;
				ColorG = g;
				ColorB = b;
				Material_ = Ent.GetMaterial(); // self.Material
				Ent.SetColor( EffColor );
				Ent.SetParent( this );
				Ent.SetSolid( SOLID_NONE );
				Ent.DrawShadow( false );
				Ent.SetMaterial( "Llapp/mcd_sheet.vmt" ); //models/props_combine/portalball001_sheet    Llapp/mcd_sheet.vmt
				util.PrecacheSound( "tech/mcd_spawn.wav" );
				EmitSound( "tech/mcd_spawn.wav", 100, 77 );
				if ( StarGate.HasWire )
				{
					SetWire( "Active", 1 );
				}
			}
			else
			{
				EntProgress = GetNetworkedInt( "EntProgress" );
				Progress = GetNWFloat( "Progress" );
				var parts = gmstring.Explode( ".", Wire.Gates.G.Tostr( Progress ) );
				if ( parts.Count > 1 && parts[1] != null )
				{
					Progress = Convert.ToDouble( (string)parts[0]! + "." + Math.Floor( Convert.ToDouble( (string)parts[1]! ) ), System.Globalization.CultureInfo.InvariantCulture );
				}
				else
				{
					Progress = Convert.ToDouble( (string)parts[0]!, System.Globalization.CultureInfo.InvariantCulture );
				}
				SetNWFloat( "Progress", math.Clamp( Progress + ( 0.02 * Speed ), 0, 255 ) ); // 0.02
				var color = Ent!.GetColor();
				var r = color.R; var g = color.G; var b = color.B; var a = color.A;
				Ent.SetRenderMode( RENDERMODE_TRANSALPHA );
				if ( Progress < 254 )
				{
					if ( EntProgress == Progress )
					{
						if ( Progress <= 175 )
						{
							Ent.SetColor( Color( r, g, b, a + 1 ) );
						}
						else if ( Progress >= 175 && Progress <= 254 )
						{
						}
						SetNWInt( "EntProgress", (int)( EntProgress + 1 ) );
					}
				}
				if ( Progress >= 240 )
				{
					SetNWBool( "StartEffects", false );
					Start = false;
				}
				if ( Progress >= 240.8 )
				{
					Ent.SetParent( null );
					var distance = ( GetPos() - Ent.GetPos() ).Length;
					if ( distance >= Convert.ToDouble( Ent["_MCDSTOP"] ) )
					{
						Ent.SetPos( GetPos() + GetUp() * Convert.ToDouble( Ent["_MCDUP"] ) );
						Ent["_MCDUP"] = Convert.ToDouble( Ent["_MCDUP"] ) - 0.04;
					}
					else if ( Progress == 255 )
					{
						EntProgress = 255;
						SetNWInt( "EntProgress", (int)EntProgress );
					}
					Ent.SetParent( this );
				}
				if ( GetNWInt( "EntProgress" ) == 255 )
				{
					Ent.SetParent( null );
					SetNWBool( "IdleSound", false );
					if ( Lua.Truthy( Ent["_MCDTampered"] ) )
					{
						var e = ents.Create( "tampered_zpm" );
						e.SetPos( Ent.GetPos() );
						e.Spawn();
						e.SetAngles( Ent.GetAngles() );
						e.SetParent( this );
						// if CPPI and IsValid(self.Owner) and e.CPPISetOwner then e:CPPISetOwner(self.Owner) end   (GAP: CPPI is nil)
						Ent.Remove();
						Ent = e;
					}
					if ( MCD_RealClass != null )
					{
						var e = ents.Create( MCD_RealClass );
						e.SetPos( Ent!.GetPos() );
						e.SetModel( Ent.GetModel() );
						e.Spawn();
						e.SetAngles( Ent.GetAngles() );
						e.SetParent( this );
						// if CPPI and IsValid(self.Owner) and e.CPPISetOwner then e:CPPISetOwner(self.Owner) end   (GAP: CPPI is nil)
						Ent.Remove();
						Ent = e;
					}
					var effectdata = new EffectData();
					effectdata.SetOrigin( Ent!.GetPos() );
					util.Effect( "mcd_spawn", effectdata );
					util.PrecacheSound( "tech/mcd_spawn.wav" );
					EmitSound( "tech/asgard_teleport.mp3", 100, 75 );
					timer.Simple( 0.3, () =>
					{
						if ( IsValid( Ent ) )
						{
							Ent!.SetColor( Color( ColorR, ColorG, ColorB, 255 ) );
							Ent.SetMaterial( Material_ );
							Ent = null;
						}
					} );
					Ent.SetSolid( SOLID_VPHYSICS );
					Ent.SetParent( null ); // NULL
					var phys = Ent.GetPhysicsObject();
					if ( phys!.IsValid() )
					{
						phys.EnableMotion( true );
						phys.Wake();
					}
					Create_ = false;
					SetNWInt( "EntProgress", 0 );
					SetNWFloat( "Progress", 0 );
					Ent.DrawShadow( true );
					InitCreate = true;
				}
			}
			if ( Progress <= 240 )
			{
				var percent = ( Progress / 240 ) * 100;
				AdvanceTimer = AdvanceTimer + 1;
				if ( AdvanceTimer == 50 || percent == 100 )
				{
					SetNWFloat( "Advance", percent );
					if ( StarGate.HasWire )
					{
						SetWire( "Percent Completed", percent );
					}
					AdvanceTimer = 0;
				}
			}
			//##############################################################################
			if ( Create_ )
			{
				// self.y = self.y or 0; (y is a number here, always)
				if ( y <= 360 )
				{
					y = y + 0.5;
				}
				else
				{
					y = 0;
				}
				//local ang = Angle(self.Entity:GetAngles().Pitch, self.Entity:GetAngles().Yaw + self.y, self.Entity:GetAngles().Roll)
				Ent!.SetLocalAngles( new Ang( 0, y, 0 ) );
				ProgressIdle();
			}
			//##############################################################################
		}
		else if ( !Create_ && Undone )
		{
			timer.Simple( 6, () =>
			{
				if ( IsValid( this ) )
				{
					if ( AtlSkin )
					{
						SetMaterial( "MarkJaw/mcd/mcd_atl.vmt" );
					}
					else
					{
						SetMaterial( "MarkJaw/mcd/mcd.vmt" );
					}
					SetNWFloat( "Advance", 0 );
					SetNWBool( "IdleSound", false );
					Ent = null;
					Forw = true;
					if ( StarGate.HasWire )
					{
						SetWire( "Conscruction Complete", 0 );
						SetWire( "Percent Completed", 0 );
						SetWire( "Active", 0 );
						SetWire( "Creation Class", "" );
					}
				}
			} );
			var sequence = LookupSequence( "idle" );
			ResetSequence( sequence );
			if ( IsValid( Ent ) )
			{
				var class_ = Ent!.GetClass();
				if ( class_ == "naquadah_generator" ) { class_ = "naq_gen_mks"; }
				undo.Create( class_ );
				undo.AddEntity( Ent );
				undo.SetPlayer( Player );
				undo.Finish();
				Ent["Create"] = false;
				Ent["_MCDUP"] = null;
				Ent["_MCDTampered"] = null;
			}
			Undone = false;
			//self.Forw = true;
			AdvanceTimer = 0;
			if ( StarGate.HasWire )
			{
				SetWire( "Conscruction Complete", 1 );
			}
		}
		NextThink( CurTime() + 0.01 );
		return true;
	}

	public void ProgressIdle()
	{
		// Damn you, sounds playing forever with this code
		/*sec = sec or 0
		sec = sec + 1
		if(sec==118)then --155, 77
			self.Entity:EmitSound(self.Sounds.Idle, 60, 100 )
			sec=0;
		end   */
		//self.IdleSound = self.IdleSound or CreateSound(self.Entity,self.Sounds.Idle);
	}

	// util.AddNetworkString("MCD")

	public void StartCreate( string class_, Entity? owner, MCDData? data = null )
	{
		if ( Create_ || class_ == null || !MCDEntities.ContainsKey( class_ ) ) return;
		var info = MCDEntities[class_];
		var orig_class = class_;
		var pl = owner;
		if ( !CheckRights ) pl = null;
		if ( class_ != "replicator" && StarGate.NotSpawnable( info.Check ?? class_, pl, info.Type ?? "tool" ) ) return;
		string? realclass = null;
		if ( class_ == "replicator" ) { realclass = "prop_ragdoll"; class_ = "prop_physics"; }
		if ( class_ == "fnp90" || class_ == "weapon_zat" || class_ == "weapon_asura" || class_ == "sg_medkit" || class_ == "weapon_gdo" ) { realclass = class_; class_ = "prop_physics"; }
		var e = ents.Create( class_ );
		if ( !GmodWorld.Current.IsRegistered( class_ ) || !IsValid( e ) ) return; // if (not IsValid(e)) then return end (ents.Create answers NULL for an unknown class)
		SetWire( "Creation Class", orig_class );
		if ( class_ == "zpm_mk3" && StarGateCfg.Get<bool>( "mcd", "allow_tzmp", false ) )
		{
			var rnd = StarGateCfg.Get<double>( "mcd", "tzmp_chance", 2 );
			if ( rnd < 1 ) { rnd = 1; }
			var rand = math.random( 1, (int)rnd );
			if ( rand == 1 )
			{
				e["_MCDTampered"] = true;
			}
		}
		MCD_RealClass = realclass;
		Undone = true;
		//self.Object = class;
		e["_MCDSTOP"] = info.Stop ?? 34;
		e["_MCDUP"] = info.Pos ?? 57;
		e.SetPos( GetPos() + GetUp() * Convert.ToDouble( e["_MCDUP"] ) );
		e.Owner = owner;
		if ( info.Model != null )
		{
			e.SetModel( info.Model );
		}
		e.SetParent( this );
		e.Spawn();
		e.SetAngles( GetAngles() );
		// if CPPI and IsValid(owner) and e.CPPISetOwner then e:CPPISetOwner(owner) end   (GAP: CPPI is nil)
		Ent = e;
		Create_ = true;
		Start = true;
		Ent["Create"] = true;
		SetNWEntity( "CreatingEntity", Ent );
		SetNWBool( "StartEffects", true );
		if ( class_ == "tollan_disabler" || class_ == "cloaking_generator" || class_ == "shield_generator" || class_ == "jamming_device" )
		{
			string? togglename = null;
			data ??= new MCDData();
			var size = data.size ?? 800;
			var immunity = data.immunity;
			if ( immunity == null ) { immunity = true; } // if use data.immunity or true it will always return true so...
			var phaseshifting = data.phaseshifting ?? false;
			var strengh = data.strengh ?? 0;
			var drawbubble = data.drawbubble;
			if ( drawbubble == null ) { drawbubble = true; }
			var passing = data.passing;
			if ( passing == null ) { passing = true; }
			var containment = data.containment ?? false;
			var antiNC = data.antiNC;
			if ( antiNC == null ) { antiNC = true; }
			var key = data.key;
			var color = data.color ?? new Vec3( 0, 0, 255 );
			if ( class_ == "tollan_disabler" || class_ == "jamming_device" )
			{
				if ( class_ == "tollan_disabler" )
				{
					( (Wire.Cap.Ents.TollanDisabler)e ).Setup( size, immunity, owner ); // e:Setup(size,immunity,owner);
					togglename = "ToggleDisabler";
				}
				else
				{
					( (Wire.Cap.Ents.JammingDevice)e ).Setup( size, immunity ); // e:Setup(size,immunity,owner); (the jamming device takes two arguments)
					togglename = "ToggleJamming";
				}
				numpad.Register( togglename, ( Entity owner_, Entity e_ ) =>
				{
					if ( !IsValid( e_ ) || Lua.Truthy( e_["Create"] ) ) return;
					if ( Lua.Truthy( e_["IsEnabled"] ) )
					{
						e_["IsEnabled"] = false;
					}
					else
					{
						e_["IsEnabled"] = true;
					}
				} );
			}
			else if ( class_ == "cloaking_generator" || class_ == "shield_generator" )
			{
				if ( class_ == "cloaking_generator" )
				{
					togglename = "ToggleCloaking";
					e.SetVar( "Owner", owner );
					( (Wire.Cap.Ents.CloakingGenerator)e ).SetSize( size ); // e:SetSize(size); e.ImmuneOwner = immunity; e.PhaseShifting = phaseshifting;
					e["ImmuneOwner"] = immunity;
					e["PhaseShifting"] = phaseshifting;
				}
				else
				{
					togglename = "ToggleShield";
					var sg = (ShieldGenerator)e;
					e.SetVar( "Owner", owner );
					sg.SetSize( size );
					sg.ImmuneOwner = immunity.Value;
					sg.SetMultiplier( strengh );
					sg.SetShieldColor( color.X / 255, color.Y / 255, color.Z / 255 );
					sg.DrawBubble = drawbubble.Value;
					sg.PassingDraw = passing.Value;
					sg.Containment = containment;
					sg.AntiNoclip = antiNC.Value;
				}
				numpad.Register( togglename, ( Entity owner_, Entity e_ ) =>
				{
					if ( !IsValid( e_ ) || Lua.Truthy( e_["Create"] ) ) return;
					if ( e_ is Wire.Cap.Ents.CloakingGenerator cg ) // the Lua calls e:Enabled() / e:Status(b) on either class
					{
						cg.Status( !cg.Enabled() );
					}
					else if ( ( (ShieldParent)e_ ).Enabled() )
					{
						( (ShieldParent)e_ ).Status( false );
					}
					else
					{
						( (ShieldParent)e_ ).Status( true );
					}
				} );
			}
			if ( key != null ) { numpad.OnDown( owner, key.Value, togglename!, e ); }
		}
	}

	/// <summary>The data table of net.Receive("MCD") / StartCreate(class, owner, data).</summary>
	public sealed class MCDData
	{
		public double? size, strengh, key;
		public bool? immunity, phaseshifting, drawbubble, passing, containment, antiNC;
		public Vec3? color;
	}

	static void MCDReceive( int len, Entity? ply )
	{
		var self = net.ReadEntity() as MolecularConstructionDeviceEntity;
		if ( !IsValid( self ) || self!.Player != ply ) return;
		var class_ = net.ReadString();
		self.TriggerInput( "Effect Color", net.ReadVector() );
		var data = new MCDData();
		if ( class_ == "tollan_disabler" || class_ == "cloaking_generator" || class_ == "shield_generator" || class_ == "jamming_device" )
		{
			data.size = net.ReadInt( 16 );
			data.immunity = util.tobool( net.ReadBit() );
			data.phaseshifting = util.tobool( net.ReadBit() );
			data.strengh = net.ReadInt( 16 );
			data.drawbubble = util.tobool( net.ReadBit() );
			data.passing = util.tobool( net.ReadBit() );
			data.containment = util.tobool( net.ReadBit() );
			data.antiNC = util.tobool( net.ReadBit() );
			data.key = net.ReadInt( 16 );
			data.color = new Vec3( net.ReadInt( 8 ), net.ReadInt( 8 ), net.ReadInt( 8 ) );
		}
		self.StartCreate( class_, ply, data );
	}

	public override void OnRemove()
	{
		if ( IsValid( Ent ) )
		{
			Ent!.Remove();
		}
	}

	public override void PostEntityPaste( Entity? player, Entity Ent_, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent_.GetClass(), null ) ) { Remove(); return; } // the Lua passes the global `ply` (nil) here
		var PropLimit = GetConVar( "CAP_mcd_max" ).GetInt();
		if ( IsValid( player ) && player!.IsPlayer() && player.GetCount( "CAP_mcd" ) + 1 > PropLimit )
		{
			player.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_mcd\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			Remove();
			return;
		}
		if ( IsValid( player ) )
		{
			player!.AddCount( "CAP_mcd", this );
			Owner = player;
		}
		StarGate.WireRD.PostEntityPaste( this, player, Ent_, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "molecular_construction_device", StarGate.CAP_GmodDuplicator, "Data" ) end

	/// <summary>The file bodies at load: scripted_ents.Register of "molecular_construction_device" (both halves), net.Receive("MCD") of both sides.</summary>
	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_mcd_max", "1" ); // convars.lua
		net.Receive( "MCD", MCDReceive );
		list.Set( "CAP.Entity", "MCD", "molecular_construction_device" );
		w.Register( "molecular_construction_device", () => new MolecularConstructionDeviceEntity(), MolecularConstructionDeviceEntity.SpawnFunction );
		w.Register( "molecular_construction_device#cl", () => new MolecularConstructionDeviceCl() );
		MolecularConstructionDeviceCl.Hooks();
	}
}
