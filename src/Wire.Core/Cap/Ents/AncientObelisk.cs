using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/ancient_obelisk.lua (Madman07, Rafael De Jongh): SERVER and CLIENT blocks.</summary>
public class AncientObeliskEntity : Entity
{
	/*
		Ancient Obelisk
		Copyright (C) 2010 Madman07
	*/

	public override string? Type => "anim";
	public string Base = "base_anim";
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public string PrintName = "Ancient Obelisk";
	public string Author = "Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then ENT.Category = SGLanguage.GetMessage("entity_main_cat"); ENT.PrintName = SGLanguage.GetMessage("entity_obelisk"); end
	// end

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the modules are always on)

	// AddCSLuaFile();

	public Dictionary<string, string> Sounds = new()
	{
		["Transport"] = "tech/gate_transport_oblisk.wav",
	};

	public List<Entity> ObeliskTable = new();
	public double Range;
	public AncientObeliskEntity? TargetObelisk;
	public StargateBase? TargetGate;
	public StargateBase? PairGate;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/ZsDaniel/ancient-obelisk/obelisk.mdl" );

		SetName( "Ancient Obelisk" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		ObeliskTable = new();
		Range = 1000;
		/*
		local CurrentToSend = true;
		for _,v in pairs(ents.FindByClass("ancient_obelisk")) do
			if (v != self) then
				CurrentToSend = false;
			end
		end

		if CurrentToSend then self.Entity:CreateTimer() end     */

		// now global timer, not anymore bugs with few times...
		if ( !timer.Exists( "CAP_Obelisk_TeleportFunc" ) )
		{
			timer.Create( "CAP_Obelisk_TeleportFunc", 60, 0, () =>
			{
				var obelisks = ents.FindByClass( "ancient_obelisk" );
				if ( obelisks != null && obelisks.Count > 1 )
				{
					( (AncientObeliskEntity)table.Random( obelisks ) ).PrepareTeleport();
				}
			} );
		}
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_anc_obelisk_max" ).GetInt();
		if ( ply.GetCount( "CAP_anc_obelisk" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_anc_obelisk\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "ancient_obelisk" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys.EnableMotion( false );

		ply.AddCount( "CAP_anc_obelisk", ent );
		return ent;
	}

	//-----------------------------------THINK----------------------------------

	/*
	function ENT:CreateTimer()
		timer.Create(self.Entity:EntIndex().."TeleportFunc", 5, 1, function() if IsValid(self.Entity) then self:PrepareTeleport() end end)
	end
	*/

	public void PrepareTeleport()
	{
		TargetObelisk = null;

		while ( true ) // well, be sure that target have stargates and its valid and adress is valid - no more manualy adres seting
		{
			FindObelisk();
			TargetObelisk = (AncientObeliskEntity?)table.Random( ObeliskTable );
			if ( !IsValid( TargetObelisk ) ) return;
			TargetGate = TargetObelisk!.FindGate();
			if ( !IsValid( TargetGate ) ) return;
			if ( TargetGate!.GetGateAddress() != "" ) break;
		}

		//self.TargetObelisk:CreateTimer()
		PairGate = FindGate();
		if ( !IsValid( PairGate ) ) return; // if there is no gates near current obelisk, then say other obelisk to transport sg-1


		// if gates are open close them 2 times and give them time, then call prepare2
		if ( PairGate!.IsOpen || PairGate.Dialling || TargetGate.IsOpen || TargetGate.Dialling )
		{
			PairGate.AbortDialling();
			TargetGate.AbortDialling();
			timer.Create( EntIndex() + "EmergencyAbortGates", 4, 1, () =>
			{
				if ( IsValid( PairGate ) ) { PairGate!.AbortDialling(); }
				if ( IsValid( TargetGate ) ) { TargetGate!.AbortDialling(); }
			} );
			timer.Create( EntIndex() + "EmergencyAbortGates2", 8, 1, () =>
			{
				if ( IsValid( PairGate ) ) { PairGate!.AbortDialling(); }
				if ( IsValid( TargetGate ) ) { TargetGate!.AbortDialling(); }
			} );
			timer.Create( EntIndex() + "EmergencyAbortGates3", 12, 1, () =>
			{
				if ( IsValid( PairGate ) ) { PairGate!.AbortDialling(); }
				if ( IsValid( TargetGate ) ) { TargetGate!.AbortDialling(); }
			} );
			timer.Create( EntIndex() + "DelayedDialGates", 16, 1, () =>
			{
				PrepareTeleport2();
			} );
		}
		else
		{
			PrepareTeleport2();
		}
	}

	public void PrepareTeleport2()
	{
		if ( IsValid( TargetObelisk ) ) // if obelisk isnt valid then go back to prepare, otherwise dial it!
		{
			if ( IsValid( PairGate ) )
			{
				PairGate!.DialGate( TargetGate!.GateAddress, true );
				timer.Create( EntIndex() + "TeleportEffect", 10, 1, () => { if ( IsValid( this ) ) { Teleport(); } } );
			}
			//self.TargetObelisk:CreateTimer()
		}
		else
		{
			PrepareTeleport();
		}
	}

	public void Teleport()
	{
		if ( IsValid( this ) && IsValid( TargetObelisk ) && IsValid( TargetGate ) )
		{
			var pos = GetPos();

			var oldpos = new Vec3( 0, 0, 5 );
			var newpos = new Vec3( 0, 0, 5 );

			EmitSound( Sounds["Transport"], 100, math.random( 90, 110 ) );
			TargetObelisk!.EmitSound( Sounds["Transport"], 100, math.random( 90, 110 ) );

			var deltayaw = PairGate!.GetAngles().Y - TargetGate!.GetAngles().Y;

			void IsPlayerNPC( AncientObeliskEntity self, Entity v )
			{
				if ( IsValid( v ) && ( v.IsPlayer() || v.IsNPC() ) )
				{
					var dist = ( pos - v.GetPos() ).Length;
					if ( dist < self.Range )
					{
						timer.Create( "Transport" + v.EntIndex(), 0.5, 1, () =>
						{
							if ( !IsValid( self ) ) return;
							if ( !IsValid( v ) ) return;

							oldpos = self.PairGate!.WorldToLocal( v.GetPos() ) + new Vec3( 0, 0, 5 );
							newpos = self.TargetGate!.LocalToWorld( oldpos );

							v.SetPos( newpos );
							if ( !v.IsNPC() )
							{
								v.SetEyeAngles( v.GetAimVector().Angle() - Angle( 0, deltayaw, 0 ) );
							}
							else
							{
								v.SetAngles( v.GetAimVector().Angle() - Angle( 0, deltayaw, 0 ) );
							}

							var fx3 = new EffectData();
							fx3.SetOrigin( v.GetShootPos() + v.GetAimVector() * 10 );
							fx3.SetEntity( v );
							util.Effect( "arthur_cloak", fx3, true );
						} );

						var fx = new EffectData();
						fx.SetOrigin( v.GetShootPos() + v.GetAimVector() * 10 );
						fx.SetEntity( v );
						util.Effect( "arthur_cloak", fx, true );

						var fx2 = new EffectData();
						fx2.SetEntity( v );
						util.Effect( "arthur_cloak_light", fx2, true );
					}
				}
			}

			foreach ( var v in ents.FindByClass( "player*" ) )
			{
				IsPlayerNPC( this, v );
			}

			foreach ( var v in ents.FindByClass( "npc*" ) )
			{
				IsPlayerNPC( this, v );
			}
		}

		timer.Create( EntIndex() + "CloseGates", 1, 1, () =>
		{
			if ( !IsValid( this ) ) return;
			if ( !IsValid( PairGate ) ) return;
			if ( !IsValid( TargetGate ) ) return;
			TargetGate!.AbortDialling();
		} );
	}

	public override void OnRemove()
	{
		if ( !IsValid( PairGate ) ) PairGate = FindGate();

		if ( timer.Exists( EntIndex() + "CloseGates" ) ) timer.Destroy( EntIndex() + "CloseGates" );
		if ( timer.Exists( "Transport*" ) ) timer.Destroy( "Transport*" );
		if ( timer.Exists( EntIndex() + "TeleportEffect" ) ) timer.Destroy( EntIndex() + "TeleportEffect" );
		if ( timer.Exists( EntIndex() + "TeleportFunc" ) ) timer.Destroy( EntIndex() + "TeleportFunc" );
		if ( timer.Exists( EntIndex() + "EmergencyAbortGates" ) ) timer.Destroy( EntIndex() + "EmergencyAbortGates" );
		if ( timer.Exists( EntIndex() + "EmergencyAbortGates2" ) ) timer.Destroy( EntIndex() + "EmergencyAbortGates2" );
		if ( timer.Exists( EntIndex() + "EmergencyAbortGates3" ) ) timer.Destroy( EntIndex() + "EmergencyAbortGates3" );
		if ( timer.Exists( EntIndex() + "DelayedDialGates" ) ) timer.Destroy( EntIndex() + "DelayedDialGates" );

		if ( IsValid( PairGate ) ) PairGate!.AbortDialling();
		if ( IsValid( TargetGate ) ) TargetGate!.AbortDialling();

		if ( IsValid( this ) ) Remove();
	}

	//-----------------------------------FIND RINGS----------------------------------

	public StargateBase? FindGate()
	{
		StargateBase? gate = null;
		double dist = 500;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( v is StargateBase sg && sg.IsGroupStargate && v.GetClass() != "stargate_orlin" && sg.GetGateAddress() != "" )
			{
				var sg_dist = ( pos - v.GetPos() ).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gate = sg;
				}
			}
		}
		return gate;
	}

	public void FindObelisk()
	{
		ObeliskTable = new();
		foreach ( var v in ents.FindByClass( "ancient_obelisk" ) )
		{
			if ( !ObeliskTable.Contains( v ) && v != this )
			{
				ObeliskTable.Add( v );
			}
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		duplicator.StoreEntityModifier( this, "AncientObeliskDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "AncientObeliskDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var PropLimit = GetConVar( "CAP_anc_obelisk_max" ).GetInt();
		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "CAP_anc_obelisk" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_anc_obelisk\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "CAP_sod_obelisk", this );
			Owner = ply;
		}

		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["AncientObeliskDupeInfo"]!;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)
		_ = dupeInfo;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "ancient_obelisk", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_anc_obelisk_max", "4" ); // convars.lua {"Ancient Obelisk", "anc_obelisk", 4}
		w.Register( "ancient_obelisk", () => new AncientObeliskEntity(), AncientObeliskEntity.SpawnFunction );
	}
}
