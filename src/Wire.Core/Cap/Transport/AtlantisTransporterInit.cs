namespace Wire.Cap.Transport;

using System;
using System.Collections.Generic;
using Wire.Gmod;
using Gmod = Wire.Gmod.Gmod;
using G = Wire.Gmod.GmodGlobals;

/// <summary>
/// lua/entities/atlantis_transporter/init.lua (SERVER). GAPS (the Lua call next to each): CPPI (CPPISetOwner only records the owner),
/// StarGate.WireRD.PreEntityCopy / PostEntityPaste (no Resource Distribution), duplicator.RegisterEntityClass, the scripted doors and buttons
/// have no engine body (they are Entities of the shim the engine layer sees through GmodWorld.OnSpawned), umsg/net reach the UI layer through
/// GmodWorld.OnUmsg / OnNet, ent:EmitSound / ResetSequence through OnEmitSound / OnSequence.
/// </summary>
public partial class AtlantisTransporter
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end
	// AddCSLuaFile("shared.lua"); AddCSLuaFile("cl_init.lua"); include("shared.lua");

	/// <summary>scripted_ents.Register + util.AddNetworkString("UpdateAtlTP") / ("atlantis_transport") + net.Receive("atlantis_transport").</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "atlantis_transporter", () => new AtlantisTransporter(), AtlantisTransporter.SpawnFunction );
		util.AddNetworkString( "UpdateAtlTP" );
		util.AddNetworkString( "atlantis_transport" );
		net.Receive( "atlantis_transport", ServerReceive );
	}

	// stuff in here cannnot be teleported
	static readonly HashSet<string> protected_entities = new()
	{
		"ramp",
		"func_door",
		"func_door_rotating",
		"func_movelinear",
		"func_rot_button",
		"func_rotating",
		"prop_door_rotating",
		"atlantis_transporter",
		"atlantis_transporter_doors",
		// ring_* and stargate_* protected too
	};

	/// <summary>ENT:SpawnFunction(p, tr).</summary>
	public static AtlantisTransporter? SpawnFunction( Entity p, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var e = (AtlantisTransporter)ents.Create( "atlantis_transporter" );
		e.SetPos( tr.HitPos + new Vec3( 0, 0, 7 ) );
		e.SetAngles( new Ang( 0, p.EyeAngles().Y - 180, 0 ) );
		e.Spawn();
		e.Activate();
		e.CreateDoors( p );
		e.OnReloaded();
		return e;
	}

	// util.AddNetworkString("UpdateAtlTP"); -- in Register

	// ENT.Sound = Sound("tech/atlantis_transport.wav")
	public string Sound = "tech/atlantis_transport.wav";

	public string TName = "";
	public bool TPrivate;
	public string Destination = "";
	public double NextAnim;
	public AtlantisTransporter? Target;
	public bool DisMenu, DisEditMenu, OnlyClosed, NoAutoOpen, NoAutoClose, ShouldClose, DoorsLocked, ConsoleLocked, Fail;
	public HashSet<Entity> Ents = new(), EntsTP = new();
	public bool TLocal;
	public string TGroup = "ATL";
	public HashSet<string> Disallowed = new();
	public PhysObj? Phys;
	/// <summary>self.Doors = {d, d2}.</summary>
	public AtlantisTransporterDoors[]? Doors;
	public PhysObj?[]? DoorPhys;
	public Entity? Button1, Button2;
	/// <summary>self.Open: the console is open (its "open" sequence plays).</summary>
	public bool Open;

	public override void Initialize()
	{
		SetModel( "models/Tiny/ATL_Transporter/atl_transporter.mdl" );
		PhysicsInit( G.SOLID_VPHYSICS );
		SetMoveType( G.MOVETYPE_VPHYSICS );
		SetSolid( G.SOLID_VPHYSICS );
		SetUseType( G.SIMPLE_USE );

		CreateWireInputs( "Teleport", "Destination [STRING]", "Group [STRING]", "Toggle Doors", "Lock Doors", "Lock Console", "Should be closed", "Disable auto-open", "Disable auto-close", "Disable Dial Menu", "Disable Edit Menu" );
		CreateWireOutputs( "Active", "Doors Opened" );

		TName = "";
		TPrivate = false;
		Destination = "";
		NextAnim = Gmod.CurTime();
		Target = null;
		DisMenu = false;
		DisEditMenu = false;
		OnlyClosed = false;
		NoAutoOpen = false;
		NoAutoClose = false;
		ShouldClose = false;
		DoorsLocked = false;
		ConsoleLocked = false;
		Fail = false;
		Busy = false;
		Ents = new();
		EntsTP = new();

		TLocal = false;
		TGroup = "ATL";

		Disallowed = new();
		foreach ( var v in StarGateCfg.TrimExplode( StarGateCfg.Get( "atlantis_transporter", "classnames", "" ), "," ) )
		{
			Disallowed.Add( v.ToLowerInvariant() );
		}

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.SetMass( 500 );
		}
		Phys = phys;
	}

	public void ToggleDoors()
	{
		// (the Lua indexes self.Doors unguarded: a transporter without doors raises there)
		if ( Doors != null && Gmod.IsValid( Doors[0] ) )
		{
			Doors[0].Toggle();
		}
		if ( Doors != null && Gmod.IsValid( Doors[1] ) )
		{
			Doors[1].Toggle();
		}
	}

	public bool IsDoorsOpen()
	{
		if ( Doors != null && Gmod.IsValid( Doors[0] ) )
		{
			return Doors[0].Open;
		}
		else
		{
			return false;
		}
	}

	public bool IsDoorsBusy()
	{
		if ( Doors != null && Gmod.IsValid( Doors[0] ) )
		{
			return !Doors[0].CanDoAnim;
		}
		else
		{
			return false;
		}
	}

	public override void OnRemove()
	{
		if ( Doors != null )
		{
			if ( Gmod.IsValid( Doors[0] ) ) Doors[0].Remove();
			if ( Gmod.IsValid( Doors[1] ) ) Doors[1].Remove();
		}
		if ( Gmod.IsValid( Button1 ) ) Button1!.Remove();
		if ( Gmod.IsValid( Button2 ) ) Button2!.Remove();
		net.Start( "UpdateAtlTP" );
		net.WriteInt( EntIndex(), 16 );
		net.WriteInt( 0, 4 );
		net.Broadcast();
	}

	public void CreateDoors( Entity? ply, bool spawner = false, bool protect = false )
	{
		var d = (AtlantisTransporterDoors)ents.Create( "atlantis_transporter_doors" );
		var e = this;
		d.SetPos( e.GetPos() + e.GetForward() * (-0.5) + e.GetUp() * (-3) + e.GetRight() * (-1) );
		d.SetAngles( e.GetAngles() + new Ang( 0, 90, 0 ) );
		d.Spawn();
		d.Activate();
		d.DrawShadow( false );
		if ( /* CPPI and */ Gmod.IsValid( ply ) /* and d.CPPISetOwner */ ) d.CPPISetOwner( ply ); // GAP: CPPI only records the owner
		d.BaseTP = this;
		var d2 = (AtlantisTransporterDoors)ents.Create( "atlantis_transporter_doors" );
		d2.SetPos( e.GetPos() + e.GetForward() * (-0.5) + e.GetUp() * (-3) + e.GetRight() * (-1) );
		d2.SetAngles( e.GetAngles() + new Ang( 0, 270, 0 ) );
		d2.Spawn();
		d2.Activate();
		d2.DrawShadow( false );
		if ( Gmod.IsValid( ply ) ) d2.CPPISetOwner( ply );
		d2.BaseTP = this;
		d2.Sound = false;
		//constraint.NoCollide(e,d,0,0);
		//constraint.NoCollide(d,game.GetWorld(),0,0);
		constraint.Weld( d, e, 0, 0, 0, true ); // i don't want use weld here
		constraint.Weld( d2, e, 0, 0, 0, true ); // i don't want use weld here
		constraint.NoCollide( d, d2, 0, 0, 0, true );
		Doors = new[] { d, d2 };
		DoorPhys = new[] { Doors[0].GetPhysicsObject(), Doors[1].GetPhysicsObject() };
		if ( DoorPhys[0] != null && DoorPhys[0]!.IsValid() )
		{
			DoorPhys[0]!.EnableMotion( false );
			DoorPhys[0]!.SetMass( 100 );
		}
		if ( DoorPhys[1] != null && DoorPhys[1]!.IsValid() )
		{
			DoorPhys[1]!.EnableMotion( false );
			DoorPhys[1]!.SetMass( 100 );
		}

		var b = (CapDoorsContr)ents.Create( "cap_doors_contr" );
		b.SetModel( "models/Boba_Fett/props/buttons/atlantis_button.mdl" );
		b.SetPos( e.GetPos() + e.GetRight() * (-37) + e.GetUp() * 45 + e.GetForward() * 3 );
		b.SetAngles( e.GetAngles() + new Ang( 90, 0, 0 ) );
		//d:SetParent(self.Entity);
		b.Spawn();
		b.Activate();
		if ( Gmod.IsValid( ply ) ) b.CPPISetOwner( ply );
		if ( spawner )
		{
			b.GateSpawnerSpawned = true;
			b.SetNetworkedBool( "GateSpawnerSpawned", true );
			b.GateSpawnerProtected = protect;
			b.SetNetworkedBool( "GateSpawnerProtected", protect );
		}
		b.Atlantis = true;
		b.AtlTP = this;
		b.AtlDoor = Doors;
		constraint.NoCollide( e, b, 0, 0 );
		constraint.NoCollide( Doors[0], b, 0, 0 );
		constraint.NoCollide( Doors[1], b, 0, 0 );
		//constraint.NoCollide(d,game.GetWorld(),0,0);
		constraint.Weld( b, e, 0, 0, 0, true );
		Button1 = b;

		var b2 = (CapDoorsContr)ents.Create( "cap_doors_contr" );
		b2.SetModel( "models/Boba_Fett/props/buttons/atlantis_button.mdl" );
		b2.SetPos( e.GetPos() + e.GetRight() * 37 + e.GetUp() * 55 + e.GetForward() * (-4) );
		b2.SetAngles( e.GetAngles() + new Ang( 90, 0, 180 ) );
		//d:SetParent(self.Entity);
		b2.Spawn();
		b2.Activate();
		if ( Gmod.IsValid( ply ) ) b2.CPPISetOwner( ply );
		if ( spawner )
		{
			b2.GateSpawnerSpawned = true;
			b2.SetNetworkedBool( "GateSpawnerSpawned", true );
			b2.GateSpawnerProtected = protect;
			b2.SetNetworkedBool( "GateSpawnerProtected", protect );
		}
		b2.Atlantis = true;
		b2.AtlTP = this;
		b2.AtlDoor = Doors;
		constraint.NoCollide( e, b2, 0, 0 );
		constraint.NoCollide( Doors[0], b2, 0, 0 );
		constraint.NoCollide( Doors[1], b2, 0, 0 );
		//constraint.NoCollide(d,game.GetWorld(),0,0);
		constraint.Weld( b2, e, 0, 0, 0, true );
		Button2 = b2;
	}

	public void SetAtlNameGrp( string? name, string? grp, Entity? ply, bool wire = false )
	{
		if ( !IsValid() ) return;
		name ??= "";
		name = name.Trim();

		grp ??= "";
		grp = grp.Trim();

		if ( name != "" )
		{
			// No multiple rings please!
			foreach ( var v in ents.FindByClass( "atlantis_transporter" ) )
			{
				if ( (v as AtlantisTransporter)?.TName == name && v != this )
				{
					if ( !wire ) ply?.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"atl_tp_error\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
					return;
				}
			}

			TName = name;
			net.Start( "UpdateAtlTP" );
			net.WriteInt( EntIndex(), 16 );
			net.WriteInt( 1, 4 );
			net.WriteString( name );
			net.Broadcast();
		}

		TGroup = grp;
		net.Start( "UpdateAtlTp" );
		net.WriteInt( EntIndex(), 16 );
		net.WriteInt( 4, 4 );
		net.WriteString( grp );
		net.Broadcast();
	}

	public void SetAtlName( string? name )
	{
		if ( !IsValid() ) return;
		name ??= "";
		name = name.Trim();
		if ( name != "" )
		{
			// No multiple rings please!
			foreach ( var v in ents.FindByClass( "atlantis_transporter" ) )
			{
				if ( (v as AtlantisTransporter)?.TName == name && v != this )
				{
					return;
				}
			}
		}
		TName = name;
		net.Start( "UpdateAtlTP" );
		net.WriteInt( EntIndex(), 16 );
		net.WriteInt( 1, 4 );
		net.WriteString( name );
		net.Broadcast();
	}

	public void SetAtlGrp( string? grp )
	{
		if ( !IsValid() ) return;
		grp ??= "";
		grp = grp.Trim();
		if ( grp != "" )
		{
			// No multiple rings please!
			foreach ( var v in ents.FindByClass( "atlantis_transporter" ) )
			{
				if ( (v as AtlantisTransporter)?.TName == TName && v != this )
				{
					return;
				}
			}
		}

		TGroup = grp;
		net.Start( "UpdateAtlTp" );
		net.WriteInt( EntIndex(), 16 );
		net.WriteInt( 4, 4 );
		net.WriteString( grp );
		net.Broadcast();
	}

	public void SetAtlLocal( object? loc )
	{
		if ( !IsValid() ) return;
		var l = util.tobool( loc );
		TLocal = l;
		net.Start( "UpdateAtlTP" );
		net.WriteInt( EntIndex(), 16 );
		net.WriteInt( 5, 4 );
		net.WriteBit( l );
		net.Broadcast();
	}

	public void SetAtlPrivate( object? @private )
	{
		if ( !IsValid() ) return;
		var p = util.tobool( @private );
		TPrivate = p;
		net.Start( "UpdateAtlTP" );
		net.WriteInt( EntIndex(), 16 );
		net.WriteInt( 2, 4 );
		net.WriteBit( p );
		net.Broadcast();
	}

	public void OnReloaded()
	{
		timer.Simple( 0.1, () =>
		{
			if ( IsValid() )
			{
				net.Start( "UpdateAtlTP" );
				net.WriteInt( EntIndex(), 16 );
				net.WriteInt( 3, 4 );
				net.WriteString( TName );
				net.WriteBit( TPrivate );
				net.WriteString( TGroup );
				net.WriteBit( TLocal );
				net.Broadcast();
			}
		} );
	}

	public override void TriggerInput( string k, object? value )
	{
		// wire hands the numbers as doubles and the strings as strings
		var v = value is double d ? d : value is int vi ? vi : 0.0;
		if ( k == "Teleport" )
		{
			if ( v > 0 )
			{
				Teleport();
			}
		}
		else if ( k == "Destination" )
		{
			Destination = value as string ?? "";
		}
		else if ( k == "Toggle Doors" && v > 0 )
		{
			ToggleDoors();
		}
		else if ( k == "Disable Dial Menu" )
		{
			DisMenu = v > 0;
		}
		else if ( k == "Disable Edit Menu" )
		{
			DisEditMenu = v > 0;
		}
		else if ( k == "Should be closed" )
		{
			OnlyClosed = v > 0;
		}
		else if ( k == "Disable auto-open" )
		{
			NoAutoOpen = v > 0;
		}
		else if ( k == "Disable auto-close" )
		{
			NoAutoClose = v > 0;
		}
		else if ( k == "Lock Doors" )
		{
			DoorsLocked = v > 0;
			if ( v > 0 )
			{
				if ( IsDoorsOpen() )
				{
					ToggleDoors();
				}
			}
		}
		else if ( k == "Lock Console" )
		{
			ConsoleLocked = v > 0;
		}
	}

	// util.AddNetworkString("atlantis_transport"); -- in Register

	public bool GetAimingConsole( Entity p )
	{
		var e = this;
		var c = new[] { new Vec3( -73.10, 0.87, 62.89 ) };
		var t = p.GetEyeTrace();
		var cv = e.WorldToLocal( t.HitPos );
		var btn = false;
		double lastd = 5;
		var toP = p.GetPos() - e.GetPos();
		var len = toP.Length;
		if ( p.GetAimVector().Dot( len > 0 ? toP / len : toP ) < 0 ) return false;
		for ( var k = 0; k < c.Length; k++ )
		{
			var da = (cv - c[k]).Length;
			if ( da < 15 )
			{
				btn = true; break;
			}
		}
		return btn;
	}

	public override void Use( Entity? ply )
	{
		if ( Busy ) return;
		if ( ply == null ) return;
		if ( GetAimingConsole( ply ) )
		{
			if ( Open && !DisMenu && !ConsoleLocked && (!IsDoorsOpen() || !OnlyClosed) && !IsDoorsBusy() )
			{
				umsg.Start( "AtlantisTransporterShowWindow", ply );
				umsg.Entity( this );
				umsg.End();
			}
			return;
		}
		if ( DisEditMenu ) return;
		if ( !CAP_CanModify( ply ) ) return;
		umsg.Start( "AtlantisTransporterEditWindow", ply );
		umsg.Entity( this );
		umsg.String( TName );
		umsg.Bool( TPrivate );
		umsg.String( TGroup );
		umsg.Bool( TLocal );
		umsg.End();
	}

	public bool CAP_CanModify( Entity? ply )
	{
		if ( !Gmod.IsValid( ply ) ) return false;
		var allowed = true;
		if ( hook.Call( "StarGate.Player.CanModify.AtlantisTransporter", ply, this ) is false )
		{
			allowed = false;
		}
		else if ( GateSpawnerProtected )
		{
			var r = hook.Call( "StarGate.Player.CanModifyProtected.AtlantisTransporter", ply, this );
			if ( r == null ) allowed = ply!.IsAdmin() || game.SinglePlayer(); else allowed = util.tobool( r );
		}
		return allowed;
	}

	/// <summary>net.Receive("atlantis_transport", function(len, ply) ... end).</summary>
	static void ServerReceive( int len, Entity? ply )
	{
		if ( net.ReadEntity() is not AtlantisTransporter self || !self.IsValid() ) return;
		if ( util.tobool( net.ReadBit() ) )
		{
			self.Destination = net.ReadString();
			self.Teleport();
		}
		else
		{
			if ( !self.CAP_CanModify( ply ) ) return;
			self.SetAtlNameGrp( net.ReadString(), net.ReadString(), ply );
			self.SetAtlPrivate( net.ReadBit() );
			self.SetAtlLocal( net.ReadBit() );
		}
	}

	public override bool Think()
	{
		var player = FindPlayer();
		if ( NextAnim < Gmod.CurTime() )
		{
			if ( player && (!IsDoorsOpen() || !OnlyClosed) && !ConsoleLocked && !Busy )
			{
				if ( !Open )
				{
					var seq = LookupSequence( "open" );
					ResetSequence( seq );
					Open = true;
					NextAnim = Gmod.CurTime() + 1;
				}
			}
			else
			{
				if ( Open )
				{
					var seq = LookupSequence( "close" );
					ResetSequence( seq );
					Open = false;
					NextAnim = Gmod.CurTime() + 1;
				}
			}
		}

		if ( !player && ShouldClose )
		{
			timer.Remove( "AtlTP.ShouldClose" + EntIndex() );
			timer.Create( "AtlTP.ShouldClose" + EntIndex(), 3.0, 1, () =>
			{
				if ( IsValid() )
				{
					var player2 = FindPlayer();
					if ( !player2 )
					{
						ToggleDoors();
					}
					else
					{
						ShouldClose = true;
					}
				}
			} );
			ShouldClose = false;
		}

		// fix for physics
		if ( Phys != null && Phys.IsValid() && DoorPhys != null && DoorPhys[0] != null && DoorPhys[0]!.IsValid() && DoorPhys[1] != null && DoorPhys[1]!.IsValid() )
		{
			var mot = Phys.IsMotionEnabled();
			var dmot = DoorPhys[0]!.IsMotionEnabled();

			if ( !mot && dmot )
			{
				DoorPhys[0]!.EnableMotion( false );
				DoorPhys[1]!.EnableMotion( false );
			}
			else if ( mot && !dmot )
			{
				DoorPhys[0]!.EnableMotion( true );
				DoorPhys[1]!.EnableMotion( true );
			}

			//self.DoorPhys:SetPos(self.Doors:GetPos());
			//self.DoorPhys:SetAngles(self.Doors:GetAngles());
		}

		if ( DoorsLocked && IsDoorsOpen() )
		{
			ToggleDoors();
		}

		NextThink( Gmod.CurTime() + 0.1 );
		return true;
	}

	public AtlantisTransporter? FindTransporter( string? name )
	{
		if ( string.IsNullOrEmpty( name ) )
		{
			double dist = 999999999999999; // lolwut
			AtlantisTransporter? nEnt = null;
			var entt = ents.FindByClass( "atlantis_transporter" );
			foreach ( var ee in entt )
			{
				if ( ee is AtlantisTransporter e && e != this && !e.TPrivate && (e.TGroup == TGroup || (!TLocal && !e.TLocal)) )
				{
					var nDist = (GetPos() - e.GetPos()).Length;
					if ( nDist < dist )
					{
						dist = nDist;
						nEnt = e;
					}
				}
			}
			return nEnt;
		}
		else
		{
			var entt = ents.FindByClass( "atlantis_transporter" );
			foreach ( var ee in entt )
			{
				if ( Gmod.IsValid( ee ) && ee is AtlantisTransporter e && e != this && e.TName != "" )
				{
					if ( e.TName == name && (e.TGroup == TGroup || (!TLocal && !e.TLocal)) )
					{
						return e;
					}
				}
			}
			return null;
		}
	}

	public bool CanTeleport( Entity ent )
	{
		var cls = ent.GetClass();
		if ( (ent.GetModel() ?? "").Contains( "*" ) ) return false; // Do not cloak brushes (like athmospheres in spacebuild)
		if ( !Disallowed.Contains( cls ) && !cls.Contains( "stargate_" ) && !cls.Contains( "ring_" ) && !protected_entities.Contains( cls ) && ent != game.GetWorld() && !Ents.Contains( ent ) && !ent.NotTeleportable && !Gmod.IsValid( ent.GetParent() ) && !ent.GateSpawnerProtected )
		{
			return true;
		}
		return false;
	}

	/// <summary>One entry of the list GetBones returns ({Entity=bone}).</summary>
	public sealed record Bone( PhysObj Entity );

	//################# Get's an entities bone's for suckup (taken from my teleportation module) @aVoN
	public List<Bone> GetBones( Entity e )
	{
		// And as well, get the bones of an object
		var bones = new List<Bone>();
		if ( e.IsVehicle() || e.GetClass() == "prop_ragdoll" )
		{
			for ( var i = 0; i <= e.GetPhysicsObjectCount() - 1; i++ )
			{
				var bone = e.GetPhysicsObjectNum( i );
				if ( bone != null && bone.IsValid() )
				{
					bones.Add( new Bone( bone ) );
				}
			}
		}
		return bones;
	}

	public void DoTeleport( bool target = false )
	{
		var min = GetPos() + GetRight() * 50;
		var max = GetPos() + GetForward() * -70 + GetUp() * 120 + GetRight() * -40;

		if ( Gmod.IsValid( Target ) )
		{
			Target!.Fail = true;
			foreach ( var v in ents.FindInBox( min, max ) )
			{
				if ( Gmod.IsValid( v ) && !Target.EntsTP.Contains( v ) )
				{
					var rotation_matrix = MMatrix.RotationMatrix( Target.GetUp(), 0 );
					var pos = Target.LocalToWorld( rotation_matrix * WorldToLocal( v.GetPos() ) );
					if ( v.IsPlayer() )
					{
						var allow = hook.Call( "StarGate.AtlantisTransporter.TeleportEnt", v, this );
						if ( allow is false ) { Ents.Add( v ); continue; }
						var ang = Entity.Angle( v.GetAimVector() );
						var ang2 = Target.GetAngles().Y - GetAngles().Y;
						v["__PreviousMoveType"] = v["__PreviousMoveType"] ?? v.GetMoveType();
						v.SetMoveType( G.MOVETYPE_NOCLIP ); // Needed, or person dont get teleported correctly
						timer.Simple( 0,
							() =>
							{
								if ( Gmod.IsValid( v ) )
								{
									v.SetMoveType( v["__PreviousMoveType"] is int pm ? pm : 2 );
									v["__PreviousMoveType"] = null;
								}
							}
						);
						// fix by AlexALX
						v.SetPos( pos + new Vec3( 0, 0, 4 ) );
						if ( !v.IsNPC() )
						{
							umsg.Start( "AtlantisTransporterTele", v );
							umsg.Bool( false );
							umsg.End();
							v.SetEyeAngles( ang + new Ang( 0, ang2, 0 ) );
						}
						else
						{
							v.SetAngles( ang + new Ang( 0, ang2, 0 ) );
						}
						EntsTP.Add( v );
						Target.Fail = false;
					}
					else if ( (CanTeleport( v ) && v.GetPhysicsObject() is { } vp && vp.IsValid()) || v.IsNPC() )
					{
						Ents.Add( v );
						var allow = hook.Call( "StarGate.AtlantisTransporter.TeleportEnt", v, this );
						if ( allow is false ) continue;
						if ( constraint.HasConstraints( v ) )
						{
							var entities = StarGate.GetConstrainedEnts( v, 2 );
							var cont = false;
							if ( entities != null )
							{
								foreach ( var b in entities )
								{
									if ( b.IsWorld() )
									{
										cont = true;
										break;
									}
								}
							}
							if ( cont ) continue;
						}
						var ang = v.GetAngles();
						var ang2 = Target.GetAngles().Y - GetAngles().Y;
						var ent = v;
						// ragdoll fix by AlexALX
						var Bones = GetBones( ent );
						foreach ( var bone in Bones )
						{
							if ( bone.Entity.IsValid() )
							{
								var rotation_matrix2 = MMatrix.RotationMatrix( Target.GetUp(), 0 );
								var bone_pos = Target.LocalToWorld( rotation_matrix2 * WorldToLocal( bone.Entity.GetPos() ) );
								var bone_ang = bone.Entity.GetAngles();

								bone.Entity.SetPos( bone_pos );
								bone.Entity.SetAngles( bone_ang + new Ang( 0, ang2, 0 ) );
								bone.Entity.ApplyForceCenter( new Vec3( 0, 0, 0 ) );
							}
						}
						ent.SetPos( pos );
						ent.SetAngles( ang + new Ang( 0, ang2, 0 ) );
						EntsTP.Add( v );
						if ( v.IsNPC() )
						{
							Target.Fail = false;
						}
					}
				}
			}
		}

		if ( Gmod.IsValid( Target ) )
		{
			var effectdata = new EffectData();
			effectdata.Origin = LocalToWorld( OBBCenter() - new Vec3( 0, 0, 20 ) );
			effectdata.Magnitude = 0;
			util.Effect( "transportcore", effectdata );
		}

		Ents = new();
		SetWire( "Active", 1 );

		if ( Gmod.IsValid( Target ) )
		{
			timer.Simple( 0.1, () => { if ( IsValid() ) EmitSound( Sound, 100, 100 ); } );
		}

		if ( Gmod.IsValid( Target ) && target && !Fail && !NoAutoOpen )
		{
			timer.Simple( 1.6, () => { if ( IsValid() ) { ToggleDoors(); if ( !NoAutoClose ) ShouldClose = true; } } );
		}
		timer.Simple( 1.6, () => { if ( IsValid() ) { Busy = false; Fail = false; SetWire( "Active", 0 ); } } );
	}

	public void Teleport()
	{
		if ( (IsDoorsOpen() && OnlyClosed) || Busy || IsDoorsBusy() ) return;

		Target = FindTransporter( Destination );
		if ( !Gmod.IsValid( Target ) || Target!.IsDoorsBusy() || Target.Busy ) { EmitSound( "common/warning.wav", 100, 70 ); return; }

		Target.Target = this;
		Busy = true;
		Target.Busy = true;
		ShouldClose = false;

		var dly = 1.3;

		if ( IsDoorsOpen() )
		{
			ToggleDoors();
			dly = 2.2;
		}

		if ( Target.IsDoorsOpen() )
		{
			Target.ToggleDoors();
			dly = 2.2;
		}

		EntsTP = new();
		Target.EntsTP = new();

		var entz = constraint.GetAllConstrainedEntities( this );
		foreach ( var ent in entz )
		{
			Ents.Add( ent );
		}

		var entz2 = constraint.GetAllConstrainedEntities( Target );
		foreach ( var ent in entz2 )
		{
			Target.Ents.Add( ent );
		}

		var target = Target;
		timer.Simple( dly, () =>
		{
			if ( IsValid() )
			{
				DoTeleport();
			}
			if ( Gmod.IsValid( target ) )
			{
				target.DoTeleport( true );
			}
		} );
	}

	public bool FindPlayer()
	{
		var min = GetPos() + GetRight() * 50;
		var max = GetPos() + GetForward() * -70 + GetUp() * 120 + GetRight() * -40;

		foreach ( var v in ents.FindInBox( min, max ) )
		{
			if ( Gmod.IsValid( v ) )
			{
				if ( v.IsPlayer() || v.IsNPC() )
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>The AtlantisTPDupeInfo entity modifier table.</summary>
	public sealed class DupeInfo
	{
		public int[]? Doors;
		public int? Button1, Button2;
		public string? Name;
		public bool? Private, Local;
		public string? Group;
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new DupeInfo();

		if ( Doors != null && Gmod.IsValid( Doors[0] ) && Gmod.IsValid( Doors[1] ) )
		{
			dupeInfo.Doors = new[] { Doors[0].EntIndex(), Doors[1].EntIndex() };
		}

		if ( Gmod.IsValid( Button1 ) )
		{
			dupeInfo.Button1 = Button1!.EntIndex();
		}

		if ( Gmod.IsValid( Button2 ) )
		{
			dupeInfo.Button2 = Button2!.EntIndex();
		}

		dupeInfo.Name = TName;
		dupeInfo.Private = TPrivate;
		dupeInfo.Local = TLocal;
		dupeInfo.Group = TGroup;

		duplicator.StoreEntityModifier( this, "AtlantisTPDupeInfo", dupeInfo );
		// StarGate.WireRD.PreEntityCopy(self)  -- GAP: no Resource Distribution
	}

	public void PostEntityPaste( Entity? ply, Entity Ent, IReadOnlyDictionary<int, Entity> CreatedEntities )
	{
		var dupeInfo = (DupeInfo)Ent.EntityMods["AtlantisTPDupeInfo"]!;

		if ( dupeInfo.Doors != null )
		{
			Doors = new[] { (AtlantisTransporterDoors)CreatedEntities[dupeInfo.Doors[0]], (AtlantisTransporterDoors)CreatedEntities[dupeInfo.Doors[1]] };
			Doors[0].DrawShadow( false );
			Doors[0].BaseTP = this;
			Doors[1].DrawShadow( false );
			Doors[1].BaseTP = this;
			Doors[1].Sound = false;
			DoorPhys = new[] { Doors[0].GetPhysicsObject(), Doors[1].GetPhysicsObject() };
			if ( DoorPhys[0] != null && DoorPhys[0]!.IsValid() )
			{
				//self.DoorPhys:EnableMotion(true);
				DoorPhys[0]!.SetMass( 100 );
			}
			if ( DoorPhys[1] != null && DoorPhys[1]!.IsValid() )
			{
				//self.DoorPhys:EnableMotion(true);
				DoorPhys[1]!.SetMass( 100 );
			}
		}

		if ( dupeInfo.Button1 != null )
		{
			Button1 = CreatedEntities[dupeInfo.Button1.Value];
			((CapDoorsContr)Button1).Atlantis = true;
			((CapDoorsContr)Button1).AtlTP = this;
			((CapDoorsContr)Button1).AtlDoor = Doors;
			//self.Button1:SetParent(self);
		}

		if ( dupeInfo.Button2 != null )
		{
			Button2 = CreatedEntities[dupeInfo.Button2.Value];
			((CapDoorsContr)Button2).Atlantis = true;
			((CapDoorsContr)Button2).AtlTP = this;
			((CapDoorsContr)Button2).AtlDoor = Doors;
			//self.Button2:SetParent(self);
		}

		SetAtlNameGrp( dupeInfo.Name ?? "", dupeInfo.Group ?? TGroup, null, true );
		//self.TName = dupeInfo.Name or "";
		//self:SetNetworkedString("TName",self.TName);
		//self.TGroup = dupeInfo.Group or self.TGroup;

		TPrivate = dupeInfo.Private ?? false;
		TLocal = dupeInfo.Local ?? false;

		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		OnReloaded();
		StarGate.WireRDPostEntityPaste( this, ply, Ent, CreatedEntities ); // GAP: no Resource Distribution
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "atlantis_transporter", StarGate.CAP_GmodDuplicator, "Data" ) end
	// GAP: the engine layer's duplicator copies the entity.

	public List<(string Name, string Group)> WireGetAddresses()
	{
		var list = new List<(string, string)>();
		var entt = ents.FindByClass( "atlantis_transporter" );
		foreach ( var ee in entt )
		{
			if ( Gmod.IsValid( ee ) && ee is AtlantisTransporter e && e != this && e.TName != "" && !e.TPrivate && (e.TGroup == TGroup || (!TLocal && !e.TLocal)) )
			{
				list.Add( (e.TName, e.TGroup) );
			}
		}
		return list;
	}
}
