namespace Wire.Cap.Transport;

using System;
using System.Collections.Generic;
using Wire.Gmod;
using Gmod = Wire.Gmod.Gmod;
using G = Wire.Gmod.GmodGlobals;

//Idea and originally code by PiX06 - Recoded,shrinked,fixed and optimized (:D) by aVoN
//http://forums.facepunchstudios.com/showthread.php?p=6341522

// gui by AlexALX

// FIXME: Rewrite every single line below and add a stool so it's not required to use wire

/// <summary>
/// lua/entities/transporter.lua (ENT.Type "anim", base_anim; PrintName "Asgard Transporter"): the Asgard transporter. One C# file for the
/// one Lua file; the SERVER block is the class, the CLIENT block is <see cref="ClInitialize"/>, <see cref="ClientReceive"/> and <see cref="TransporterPanel"/>.
/// GAPS (see the Lua call next to each): Resource Distribution (AddResource/GetResource/ConsumeResource: no RD, GetResource answers its default),
/// duplicator.RegisterEntityClass, StarGate.WireRD.PostEntityPaste, the Derma panel (vgui.Create DFrame ...: modelled as data in
/// <see cref="TransporterPanel"/>, drawn by the UI layer), surface.PlaySound / GAMEMODE:AddNotify (the SendLua string reaches the engine layer).
/// </summary>
public class Transporter : Entity
{
	// ENT.PrintName = "Asgard Transporter"; ENT.Author = "PiX06, aVoN, Rafael De Jongh, AlexALX"; ENT.Contact = "pix06@hotmail.co.uk"; ENT.Category = "Stargate Carter Addon Pack"
	public const string PrintName = "Asgard Transporter";
	public const string Author = "PiX06, aVoN, Rafael De Jongh, AlexALX";
	public const string Contact = "pix06@hotmail.co.uk";
	public const string Category = "Stargate Carter Addon Pack";

	/// <summary>scripted_ents.Register("transporter") plus the net.Receive of the file (the SERVER block runs at load).</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "transporter", () => new Transporter(), Transporter.SpawnFunction );
		util.AddNetworkString( "CAP.AsgardTransporter" );
		net.Receive( "CAP.AsgardTransporter", ServerReceive );
	}

	// local snd = {Sound("tech/asgard_teleport.mp3"),Sound("tech/asgard_beamup.mp3")};
	static readonly string[] snd = { "tech/asgard_teleport.mp3", "tech/asgard_beamup.mp3" };

	public Vec3 Origin, Destination;
	public bool TeleportEverything;
	/// <summary>self.Exceptions: used internal.</summary>
	public HashSet<Entity> Exceptions = new();
	public HashSet<string> Disallowed = new();
	public double BusyTime;
	/// <summary>self.Next.</summary>
	double? Next;

	//################### Init @PiX06,aVoN
	public override void Initialize()
	{
		SetModel( "models/Boba_Fett/props/asgard_console/asgard_console.mdl" );
		PhysicsInit( G.SOLID_VPHYSICS );
		SetMoveType( G.MOVETYPE_VPHYSICS );
		SetSolid( G.SOLID_VPHYSICS );
		Origin = new Vec3( 0, 0, 0 );
		Destination = new Vec3( 0, 0, 0 );
		TeleportEverything = false;
		Exceptions = new(); // Used internal
		AddResource( "energy", 1 ); // GAP: Resource Distribution is not installed (no-op)
		CreateWireInputs( "Origin [VECTOR]", "Origin X", "Origin Y", "Origin Z", "Dest [VECTOR]", "Dest X", "Dest Y", "Dest Z", "Teleport Everything", "Send", "Retrieve", "Disable Use" );
		CreateWireOutputs( "Teleport Distance", "Targets at Origin", "Targets at Destination" );
		Disallowed = new();
		foreach ( var v in StarGateCfg.TrimExplode( StarGateCfg.Get( "asgard_transporter", "classnames", "" ), "," ) )
		{
			Disallowed.Add( v.ToLowerInvariant() );
		}
		BusyTime = StarGateCfg.Get( "asgard_transporter", "busy_time", 5.0 );
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
		}

		SetUseType( G.SIMPLE_USE );
	}

	/// <summary>ENT:SpawnFunction(ply, tr).</summary>
	public static Transporter? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ang = Entity.Angle( ply.GetAimVector() ); ang = ang with { P = 0, R = 0, Y = (ang.Y + 180) % 360 };

		var ent = (Transporter)ents.Create( "transporter" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );
		ent.Owner = ply;

		return ent;
	}

	//################### Update some vars @aVoN
	public override bool Think()
	{
		if ( !IsValid() ) return false;
		double orig = 0, dest = 0;
		double dist = 0;
		if ( Origin != Destination )
		{
			orig = FindObjects( Origin, true ).Count;
			dest = FindObjects( Destination, true ).Count;
			dist = (Destination - Origin).Length;
		}
		SetWire( "Targets at Origin", orig );
		SetWire( "Targets at Destination", dest );
		SetWire( "Teleport Distance", dist );
		//self:SetOverlayText("Asgard Transporter\nTeleport Distance: "..dist);
		NextThink( Gmod.CurTime() + 0.5 );
		return true;
	}

	// Tiny helper function
	static HashSet<Entity> TableValuesToKeys( IEnumerable<Entity> tab )
	{
		var ret = new HashSet<Entity>();
		foreach ( var v in tab )
		{
			ret.Add( v );
		}
		return ret;
	}

	//################### Is the entity we want to teleport valid? @aVoN
	public bool ValidForTeleport( Entity e )
	{
		var phys = e.GetPhysicsObject();
		if ( phys == null || !phys.IsValid() || e.GateSpawnerProtected || e.IsWorld() || Gmod.IsValid( e.GetParent() ) ) return false;
		if ( e.IsWeapon() && e.GetParent() is { } wp && wp.IsPlayer() ) return false; // return (nil)
		var cls = e.GetClass().ToLowerInvariant();
		var mdl = e.GetModel() ?? "";
		if ( !(Disallowed.Contains( cls ) || cls.Contains( "func_" ) || mdl.Contains( "*" ) || cls == "prop_door_rotating") ) return true;
		return false;
	}

	//################### Get valid objects for teleport @aVoN
	public Dictionary<Entity, Entity> FindObjects( Vec3 pos, bool quick = false )
	{
		var objects = new Dictionary<Entity, Entity>();
		foreach ( var e in ents.FindInSphere( pos, 130 ) )
		{
			if ( e.IsValid() )
			{
				// Only players?
				var allow = hook.Call( "StarGate.Transporter.TeleportEnt", e, this );
				if ( allow is false ) continue;
				if ( e.IsPlayer() || e.IsNPC() )
				{
					objects[e] = e;
				}
				// Everything?
				else if ( TeleportEverything && !Exceptions.Contains( e ) )
				{
					var cls = e.GetClass();
					var mdl = e.GetModel() ?? "";
					// Validity checked
					if ( ValidForTeleport( e ) )
					{
						// Is this stuff in whatever kind constrained to other stuff? And is this "other stuff" frozen? If yes, do not allow teleportation.
						// If no, allow teleportation but the whole stuff!
						// FIXME: Use the stargate teleportation code. Look at the top of the file
						var allowed = true;
						if ( !quick )
						{
							var entities = StarGate.GetConstrainedEnts( e );
							if ( entities.Count < 50 ) // So much to teleport? NAH! (Maybe later with the stargate teleport stuff)
							{
								var kept = new List<Entity>( entities ); // entities[k] = nil removes from this
								foreach ( var v in entities )
								{
									if ( Exceptions.Contains( v ) || v == this ) { allowed = false; break; }
									var phys = v.GetPhysicsObject();
									// (the world is a valid, immovable PhysObj in GMod; the shim hands none out for it)
									if ( ((phys != null && phys.IsValid()) || v.IsWorld()) && v != e )
									{
										// One part is frozen: So the whole contraption can't get teleported
										if ( v.IsWorld() || !phys!.IsMoveable() ) { allowed = false; break; }
									}
									else
									{
										kept.Remove( v );
									}
								}
								// Add the whole (small) contration.
								if ( allowed )
								{
									foreach ( var v in kept )
									{
										if ( ValidForTeleport( v ) ) objects[v] = v;
									}
								}
							}
							else
							{
								allowed = false;
							}
						}
						if ( allowed ) objects[e] = e;
					}
				}
			}
		}
		return objects;
	}

	//################### Wire input has been triggered @aVoN
	public override void TriggerInput( string k, object? v )
	{
		var b = util.tobool( v );
		var n = v is double d ? d : v is int vi ? vi : 0.0;
		if ( k == "Origin" )
		{
			// self.Origin = v; (the Lua aliases the wire's vector; here it is a copy)
			if ( v is Vec3 o ) Origin = o;
		}
		else if ( k == "Origin X" )
		{
			Origin = Origin with { X = n };
		}
		else if ( k == "Origin Y" )
		{
			Origin = Origin with { Y = n };
		}
		else if ( k == "Origin Z" )
		{
			Origin = Origin with { Z = n };
		}
		else if ( k == "Dest X" )
		{
			Destination = Destination with { X = n };
		}
		else if ( k == "Dest Y" )
		{
			Destination = Destination with { Y = n };
		}
		else if ( k == "Dest Z" )
		{
			Destination = Destination with { Z = n };
		}
		else if ( k == "Dest" )
		{
			if ( v is Vec3 t ) Destination = t;
		}
		else if ( k == "Send" )
		{
			if ( b )
			{
				Teleport( Origin, Destination );
			}
		}
		else if ( k == "Retrieve" )
		{
			if ( b )
			{
				Teleport( Destination, Origin );
			}
		}
		else if ( k == "Teleport Everything" )
		{
			TeleportEverything = b;
			SetWire( "Teleport Everything", b );
		}
	}

	//################### Do teleport @aVoN
	// Helper function. Out here because it's called by a timer. And we do not want to create new function objects everytime we teleport - This fights an issue with GarbageCollection
	static void DoTeleportTimer( Entity e, Vec3 pos, double r, double g, double b, double a, int rm )
	{
		if ( !Gmod.IsValid( e ) ) return;
		var isplayer = e.IsPlayer();
		int mtype = 0;
		if ( isplayer )
		{
			// Set him noclip for a second. Otherwise he probably gets stuck "on the destination" and GMod seems to have an inbuild mechanism to
			// teleport him "back" to the old positon. So he never moved.
			mtype = e.GetMoveType();
			e.SetMoveType( G.MOVETYPE_NOCLIP );
		}
		e.SetPos( pos );
		e.SetColor( new WireColor( r, g, b, a ) );
		e.SetRenderMode( rm );
		if ( isplayer ) e.SetMoveType( mtype );
	}

	static string Notify( string key, string type, int seconds, string sound )
		=> "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"" + key + "\"), " + type + ", " + seconds + "); surface.PlaySound( \"" + sound + "\" )";

	public void Teleport( Vec3 from, Vec3 to, Entity? ply = null, Entity? gps_ent = null )
	{
		var time = Gmod.CurTime();
		if ( (Next ?? 0) > time )
		{
			if ( Gmod.IsValid( ply ) )
			{
				ply!.SendLua( Notify( "asgardtp_busy", "NOTIFY_ERROR", 3, "buttons/button2.wav" ) );
			}
			return;
		}
		// first check for jammming devices, we can telepor from and to only if jaiming is offline (madman07)
		double radius = 1024; // max range of jamming, we will adjust it later
		var jaiming_online = false;
		foreach ( var v in ents.FindInSphere( from, radius ) )
		{
			if ( Gmod.IsValid( v ) && v["CapJammingDevice"] is true )
			{
				if ( v["IsEnabled"] is true )
				{
					var dist = (from - v.GetPos()).Length;
					if ( v["Size"] is double size && dist < size ) // ow jaiming, we cant do anything
					{
						if ( v["Immunity"] is true && v.OwnerOrDevice() == Owner ) { /* local a; -- but we are the owner so we know codes :D it does nothign, so create some value... */ }
						else jaiming_online = true;
					}
				}
			}
		}
		foreach ( var v in ents.FindInSphere( to, radius ) )
		{
			if ( Gmod.IsValid( v ) && v["CapJammingDevice"] is true )
			{
				if ( v["IsEnabled"] is true )
				{
					var dist = (to - v.GetPos()).Length;
					if ( v["Size"] is double size && dist < size ) // ow jaiming, we cant do anything
					{
						if ( v["Immunity"] is true && v.OwnerOrDevice() == Owner ) { /* local a; -- but we are the owner so we know codes :D it does nothign, so create some value... */ }
						else jaiming_online = true;
					}
				}
			}
		}
		if ( !util.IsInWorld( to ) )
		{
			if ( Gmod.IsValid( ply ) )
			{
				ply!.SendLua( Notify( "asgardtp_wrong", "NOTIFY_ERROR", 3, "buttons/button2.wav" ) );
			}
			return;
		}
		if ( !jaiming_online )
		{
			// Prepare teleport
			Exceptions = TableValuesToKeys( StarGate.GetConstrainedEnts( this ) ); // Not allowed because constrained to this teleporter
			if ( Gmod.IsValid( gps_ent ) ) Exceptions.Add( gps_ent! );
			var entities = FindObjects( from );
			var num = entities.Count;
			if ( num == 0 ) return;
			var distance = (from - to).Length;
			var needed_energy = distance / 5 * num;
			var energy = GetResource( "energy", needed_energy ); // GAP: RD not installed, answers the default
			if ( energy < needed_energy )
			{
				if ( Gmod.IsValid( ply ) )
				{
					ply!.SendLua( Notify( "asgardtp_energy", "NOTIFY_ERROR", 3, "buttons/button2.wav" ) );
				}
				return;
			}
			ConsumeResource( "energy", needed_energy ); // GAP: RD
			Next = time + BusyTime;

			if ( Gmod.IsValid( ply ) )
			{
				ply!.SendLua( Notify( "asgardtp_succ", "NOTIFY_GENERIC", 4, "buttons/button9.wav" ) );
			}

			var rnds = snd[Random.Shared.Next( 1, 3 ) - 1];
			// This here is the actual teleport
			sound.Play( rnds, from, 100, 100 );
			sound.Play( rnds, to, 100, 100 );
			var diff = to - from;
			foreach ( var v in new List<Entity>( entities.Values ) )
			{
				var start = v.GetPos();
				var dest = diff + start; dest = dest with { Z = dest.Z + 1 }; // Offset so you never get stuck in ground
				if ( !util.IsInWorld( dest ) ) continue;
				// Effects for teleport. That's what you actually see. But you seriously should see me coding this shit all around because a teleporter IS NOT ONLY THE EFFECT - idiot!
				var color = v.GetColor();
				var rendmode = v.GetRenderMode();
				v.SetRenderMode( G.RENDERMODE_TRANSALPHA );
				v.SetColor( new WireColor( color.R, color.G, color.B, 0 ) );
				var fx = new EffectData();
				// (v.IsUniverseGate / v.Gate are fields of the stargate_universe SENT; an engine gate hands none out: GAP, fx:SetEntity(v) then)
				if ( v["IsUniverseGate"] is true && v["Gate"] is Entity gate && Gmod.IsValid( gate ) )
				{
					fx.Entity = gate;
				}
				else
				{
					fx.Entity = v;
				}
				fx.Origin = start;
				fx.Scale = 1; // "Suck in" - a.k.a. "beam me up". Suck it!
				util.Effect( "teleport_effect", fx ); // (..., true, true): ignorePredictionOrRecipientFilter, allowOverride
				fx.Origin = dest;
				fx.Scale = 0; // "Spit out" - a.k.a. "beam me down". Don't spit bitch
				// Note to myself: Why am I so damn sarcastic and vogue?
				util.Effect( "teleport_effect", fx );
				timer.Simple( 0.8, () => DoTeleportTimer( v, dest, color.R, color.G, color.B, color.A, rendmode ) );
			}
		}
		else if ( Gmod.IsValid( ply ) )
		{
			ply!.SendLua( Notify( "asgardtp_jamming", "NOTIFY_ERROR", 5, "buttons/button2.wav" ) );
		}
	}

	/// <summary>ENT:PostEntityPaste(ply, Ent, CreatedEntities).</summary>
	public override void PostEntityPaste( Entity? ply, Entity ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( ent.GetClass(), ply ) ) { Remove(); return; }
		StarGate.WireRDPostEntityPaste( this, ply, ent, CreatedEntities ); // GAP: StarGate.WireRD.PostEntityPaste (RD is not installed)
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "transporter", StarGate.CAP_GmodDuplicator, "Data" ) end
	// GAP: the engine layer's duplicator copies the entity (CapEntityDevice) with its keys.

	// util.AddNetworkString("CAP.AsgardTransporter"); -- in Register

	static List<object> GetPlayers()
	{
		var plys = new List<object>();
		foreach ( var v in player.GetAll() )
		{
			if ( v.IsConnected() )
			{
				plys.Add( new object[] { v.EntIndex(), v.Name() } );
			}
		}
		return plys;
	}

	static List<object> GetNPCs()
	{
		var npcs = new List<object>();
		foreach ( var v in ents.FindByClass( "npc_*" ) )
		{
			npcs.Add( new object[] { v.EntIndex(), "[" + v.EntIndex() + "] " + v.GetClass() } );
		}
		return npcs;
	}

	static List<object> GetGPS()
	{
		var gps = new List<object>();
		foreach ( var v in ents.FindByClass( "gmod_wire_gps" ) )
		{
			var name = v.GetNetworkedString( "WireName", v.GetClass() );
			if ( name == "" ) name = v.GetClass();
			gps.Add( new object[] { v.EntIndex(), "[" + v.EntIndex() + "] " + name } );
		}
		return gps;
	}

	public override void Use( Entity? ply )
	{
		if ( GetWire( "Disable Use", 0 ) >= 1 ) return;

		net.Start( "CAP.AsgardTransporter" );
		net.WriteEntity( this );
		net.WriteInt( 0, 8 );
		net.WriteTable( GetPlayers() );
		net.WriteTable( GetNPCs() );
		net.WriteTable( GetGPS() );
		net.Send( ply );
	}

	/// <summary>net.Receive("CAP.AsgardTransporter", function(len, ply) ... end) of the SERVER block.</summary>
	static void ServerReceive( int len, Entity? ply )
	{
		if ( net.ReadEntity() is not Transporter self || !self.IsValid() ) return;
		if ( self.GetWire( "Disable Use", 0 ) >= 1 ) return;
		var type = net.ReadInt( 4 );
		if ( type == 0 )
		{
			var tent = G.Entity( net.ReadInt( 16 ) );
			var dent = G.Entity( net.ReadInt( 16 ) );
			var ents_ = util.tobool( net.ReadBit() );
			var ignore_gps = util.tobool( net.ReadBit() );
			if ( Gmod.IsValid( tent ) && Gmod.IsValid( dent ) )
			{
				self.TeleportEverything = ents_;
				if ( ignore_gps )
				{
					self.Teleport( tent!.GetPos(), dent!.GetPos(), ply, tent );
				}
				else
				{
					self.Teleport( tent!.GetPos(), dent!.GetPos(), ply );
				}
			}
			else
			{
				ply?.SendLua( Notify( "asgardtp_error", "NOTIFY_ERROR", 3, "buttons/button2.wav" ) );
			}
		}
		else if ( type == 1 )
		{
			var dest = util.tobool( net.ReadBit() );
			var t = net.ReadInt( 4 );
			net.Start( "CAP.AsgardTransporter" );
			net.WriteEntity( self );
			net.WriteInt( 1, 8 );
			net.WriteBit( dest );
			if ( t == 2 )
			{
				net.WriteTable( GetNPCs() );
			}
			else if ( t == 3 )
			{
				net.WriteTable( GetGPS() );
			}
			else
			{
				net.WriteTable( GetPlayers() );
			}
			net.Send( ply );
		}
		else if ( type == 2 )
		{
			net.Start( "CAP.AsgardTransporter" );
			net.WriteEntity( self );
			net.WriteInt( 2, 8 );
			net.WriteTable( GetPlayers() );
			net.WriteTable( GetNPCs() );
			net.WriteTable( GetGPS() );
			net.Send( ply );
		}
	}

	// ---------------------------------------------------------------- CLIENT block

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then ENT.Category = SGLanguage.GetMessage("entity_main_cat"); ENT.PrintName = SGLanguage.GetMessage("entity_asgart_trans"); end
	// (the language layer's: GAP, SGLanguage only holds the strings the ported files use)

	/// <summary>ENT.SaveTable (client): targetType, destType, withEnts.</summary>
	public sealed class SaveTableData { public int? targetType, destType; public bool withEnts; }
	public SaveTableData SaveTable = new();

	/// <summary>CLIENT ENT:Initialize().</summary>
	public void ClInitialize()
	{
		SaveTable = new();
	}

	/// <summary>local DermaPanel.</summary>
	public static TransporterPanel? DermaPanel;
	/// <summary>GAMEMODE:AddNotify(text, type, seconds); surface.PlaySound(...) of the client (the UI layer answers).</summary>
	public static Action<string, int, int, string>? AddNotify;

	/// <summary>
	/// net.Receive("CAP.AsgardTransporter", function(len) ... end) of the CLIENT block: the UI layer hands the values of the message it
	/// got (the ones <see cref="net.Send"/> raised through <see cref="GmodWorld.OnNet"/>).
	/// </summary>
	public static void ClientReceive( params object?[] values )
	{
		net.BeginRead( values );
		try { ClientReceiveBody(); } finally { net.EndRead(); }
	}

	static void ClientReceiveBody()
	{
		if ( net.ReadEntity() is not Transporter ent || !ent.IsValid() ) return;

		var type = net.ReadInt( 8 );

		void updateAction()
		{
			var target = DermaPanel!.targetList.GetSelectedLine();
			var dest = DermaPanel.destList.GetSelectedLine();
			if ( target != null && dest != null )
			{
				var tname = DermaPanel.targetList.GetLine( target.Value ).GetColumnText( 1 );
				var dname = DermaPanel.destList.GetLine( dest.Value ).GetColumnText( 1 );
				var withents = "";
				if ( DermaPanel.withEnts.GetChecked() )
				{
					withents = "\n" + SGLanguage.GetMessage( "asgardtp_acte" );
				}
				if ( ent.SaveTable.targetType != null && ent.SaveTable.targetType == 3 )
				{
					DermaPanel.action.SetText( SGLanguage.GetMessage( "asgardtp_act2", tname, dname ) + withents );
				}
				else
				{
					DermaPanel.action.SetText( SGLanguage.GetMessage( "asgardtp_act", tname, dname ) + withents );
				}
				DermaPanel.action.SizeToContents();
				DermaPanel.action.CenterHorizontal();
			}
			else
			{
				DermaPanel.action.SetText( SGLanguage.GetMessage( "asgardtp_none" ) );
				DermaPanel.action.SizeToContents();
				DermaPanel.action.CenterHorizontal();
			}
		}

		if ( type == 1 )
		{
			if ( DermaPanel != null && DermaPanel.IsValid() )
			{
				var dest = util.tobool( net.ReadBit() );
				var list = DermaPanel.targetList;
				if ( dest ) list = DermaPanel.destList;
				var ents_ = ReadLines();
				list.Clear();
				foreach ( var v in ents_ )
				{
					list.AddLine( v.Name, v.Id );
				}
				updateAction();
			}
		}
		else if ( type == 2 )
		{
			if ( DermaPanel != null && DermaPanel.IsValid() )
			{
				var plys = ReadLines();
				var npcs = ReadLines();
				var gps = ReadLines();

				DermaPanel.targetList.Clear();
				var ents_ = plys;
				if ( ent.SaveTable.targetType != null && ent.SaveTable.targetType == 2 )
				{
					ents_ = npcs;
				}
				else if ( ent.SaveTable.targetType != null && ent.SaveTable.targetType == 3 )
				{
					ents_ = gps;
				}
				foreach ( var v in ents_ )
				{
					DermaPanel.targetList.AddLine( v.Name, v.Id );
				}

				DermaPanel.destList.Clear();
				ents_ = plys;
				if ( ent.SaveTable.destType != null && ent.SaveTable.destType == 2 )
				{
					ents_ = npcs;
				}
				else if ( ent.SaveTable.destType != null && ent.SaveTable.destType == 3 )
				{
					ents_ = gps;
				}
				foreach ( var v in ents_ )
				{
					DermaPanel.destList.AddLine( v.Name, v.Id );
				}
				updateAction();
			}
		}
		else if ( type == 0 )
		{
			if ( DermaPanel != null && DermaPanel.IsValid() ) DermaPanel.Close();

			var plys = ReadLines();
			var npcs = ReadLines();
			var gps = ReadLines();

			var panel = DermaPanel = new TransporterPanel( ent, updateAction ); // vgui.Create( "DFrame" ) with its children: GAP, drawn by the UI layer
			panel.SetTitle( "" );
			panel.title = SGLanguage.GetMessage( "asgardtp_title" );
			panel.targetType.ChooseOptionID( ent.SaveTable.targetType ?? 1 );
			panel.destType.ChooseOptionID( ent.SaveTable.destType ?? 1 );

			var ents_ = plys;
			if ( ent.SaveTable.targetType == 2 )
			{
				ents_ = npcs;
			}
			else if ( ent.SaveTable.targetType == 3 )
			{
				ents_ = gps;
			}
			foreach ( var v in ents_ )
			{
				panel.targetList.AddLine( v.Name, v.Id );
			}

			ents_ = plys;
			if ( ent.SaveTable.destType == 2 )
			{
				ents_ = npcs;
			}
			else if ( ent.SaveTable.destType == 3 )
			{
				ents_ = gps;
			}
			foreach ( var v in ents_ )
			{
				panel.destList.AddLine( v.Name, v.Id );
			}

			panel.actionLabel.SetText( SGLanguage.GetMessage( "asgardtp_action" ) );
			panel.action.SetText( SGLanguage.GetMessage( "asgardtp_none" ) ); // DermaPanel.action = act
			panel.withEnts.SetChecked( ent.SaveTable.withEnts );
		}
	}

	/// <summary>net.ReadTable() of a list of {EntIndex, name}.</summary>
	static List<(int Id, string Name)> ReadLines()
	{
		var ret = new List<(int, string)>();
		if ( net.ReadTable() is IEnumerable<object> rows )
			foreach ( var r in rows ) if ( r is object[] { Length: 2 } p ) ret.Add( ((int)p[0], (string)p[1]) );
		return ret;
	}
}

/// <summary>
/// The DermaPanel of the CLIENT block (DFrame 380x390 with refresh button, two DMultiChoice, two DListView, labels, DCheckBoxLabel, Send and
/// Retrieve buttons) as data and the handlers the Lua attaches to its controls. GAP: no vgui in the addon, the UI layer draws it.
/// </summary>
public sealed class TransporterPanel
{
	public sealed class Line { public string Name = ""; public int Id; public string GetColumnText( int col ) => col == 1 ? Name : Id.ToString(); }
	public sealed class ListView
	{
		public readonly List<Line> Lines = new();
		int? selected;
		public Action? OnRowSelected;
		public void Clear() { Lines.Clear(); selected = null; }
		public void AddLine( string name, int id ) { Lines.Add( new Line { Name = name, Id = id } ); }
		public int? GetSelectedLine() => selected;
		public Line GetLine( int i ) => Lines[i];
		public void Select( int i ) { selected = i; OnRowSelected?.Invoke(); }
	}
	public sealed class Label { public string Text = ""; public void SetText( string t ) => Text = t; public void SizeToContents() { } public void CenterHorizontal() { } }
	public sealed class CheckBox { bool v; public Action<bool>? OnChange; public bool GetChecked() => v; public void SetChecked( bool b ) => v = b; public void SetValue( bool b ) { v = b; OnChange?.Invoke( b ); } }
	public sealed class MultiChoice { public int Chosen; public Action<int>? OnSelect; public void ChooseOptionID( int id ) => Chosen = id; public void Choose( int data ) { Chosen = data; OnSelect?.Invoke( data ); } }

	readonly Transporter ent;
	bool closed;
	public string title = "";
	public readonly ListView targetList = new(), destList = new();
	public readonly Label actionLabel = new(), action = new();
	public readonly CheckBox withEnts = new();
	public readonly MultiChoice targetType = new(), destType = new();

	public TransporterPanel( Transporter ent, Action updateAction )
	{
		this.ent = ent;
		targetList.OnRowSelected = updateAction;
		destList.OnRowSelected = updateAction;
		// targetType.OnSelect = function(panel,index,value,data) ...
		targetType.OnSelect = data =>
		{
			ent.SaveTable.targetType = data;
			net.Start( "CAP.AsgardTransporter" );
			net.WriteEntity( ent );
			net.WriteInt( 1, 4 );
			net.WriteBit( false );
			net.WriteInt( data, 4 );
			net.SendToServer();
		};
		destType.OnSelect = data =>
		{
			ent.SaveTable.destType = data;
			net.Start( "CAP.AsgardTransporter" );
			net.WriteEntity( ent );
			net.WriteInt( 1, 4 );
			net.WriteBit( true );
			net.WriteInt( data, 4 );
			net.SendToServer();
		};
		// withEnts.OnChange = function(self,val) ...
		withEnts.OnChange = val =>
		{
			if ( !ent.IsValid() ) return;
			ent.SaveTable.withEnts = val;
			updateAction();
		};
	}

	public bool IsValid() => !closed;
	public void SetTitle( string t ) => title = t;
	public void Close() => closed = true;

	/// <summary>refreshButton.DoClick.</summary>
	public void RefreshClick()
	{
		net.Start( "CAP.AsgardTransporter" );
		net.WriteEntity( ent );
		net.WriteInt( 2, 4 );
		net.SendToServer();
	}

	/// <summary>sendButton.DoClick.</summary>
	public void SendClick()
	{
		if ( !ent.IsValid() ) return;
		var target = targetList.GetSelectedLine();
		var dest = destList.GetSelectedLine();
		if ( target != null && dest != null )
		{
			var tent = targetList.GetLine( target.Value ).Id;
			var dent = destList.GetLine( dest.Value ).Id;
			var ents = withEnts.GetChecked();
			net.Start( "CAP.AsgardTransporter" );
			net.WriteEntity( ent );
			net.WriteInt( 0, 4 );
			net.WriteInt( tent, 16 );
			net.WriteInt( dent, 16 );
			net.WriteBit( ents );
			if ( ent.SaveTable.targetType != null && ent.SaveTable.targetType == 3 )
			{
				net.WriteBit( true );
			}
			else
			{
				net.WriteBit( false );
			}
			net.SendToServer();
		}
		else
		{
			Transporter.AddNotify?.Invoke( SGLanguage.GetMessage( "asgardtp_noact" ), 1, 5, "buttons/button2.wav" );
		}
	}

	/// <summary>retrieveButton.DoClick.</summary>
	public void RetrieveClick()
	{
		if ( !ent.IsValid() ) return;
		var target = targetList.GetSelectedLine();
		var dest = destList.GetSelectedLine();
		if ( target != null && dest != null )
		{
			var tent = targetList.GetLine( target.Value ).Id;
			var dent = destList.GetLine( dest.Value ).Id;
			var ents = withEnts.GetChecked();
			net.Start( "CAP.AsgardTransporter" );
			net.WriteEntity( ent );
			net.WriteInt( 0, 4 );
			net.WriteInt( dent, 16 );
			net.WriteInt( tent, 16 );
			net.WriteBit( ents );
			if ( ent.SaveTable.destType != null && ent.SaveTable.destType == 3 )
			{
				net.WriteBit( true );
			}
			else
			{
				net.WriteBit( false );
			}
			net.SendToServer();
		}
		else
		{
			Transporter.AddNotify?.Invoke( SGLanguage.GetMessage( "asgardtp_noact" ), 1, 5, "buttons/button2.wav" );
		}
	}
}
