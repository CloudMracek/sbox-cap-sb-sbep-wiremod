using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using GmodMatrix = Wire.Gmod.Matrix; // the S&box engine has its own Matrix
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_cameracontroller.lua, whole, in the order of the Lua file.

public class GmodWireCameracontroller : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireCameracontroller()
	{
		PrintName = "Wire Camera Controller";
		WireDebugName = "Camera Controller";
	}

	// Helper function, code for both client and serverside camera rotation adjustments
	static (Vec3, Ang) doRotate( Vec3 curpos, Ang curang, Entity ply, Entity? parent, bool AutoMove, bool LocalMove, double distance )
	{
		if ( AutoMove )
		{
			// TODO: remove this check at some point in the future when LocalEyeAngles is available in the stable version of gmod
			if ( PlyHasLocalEyeAngles ) // ply.LocalEyeAngles
			{
				curang = ply.LocalEyeAngles();
			}
			else
			{
				curang = ply.EyeAngles();
				var veh = ply.GetVehicle();
				if ( !GmodWorld.Current.IsClient && IsValid( veh ) ) curang = veh!.WorldToLocalAngles( curang ); // if SERVER and IsValid( veh )
			}

			if ( IsValid( parent ) )
			{
				if ( LocalMove )
				{
					curpos = parent!.LocalToWorld( curpos - curang.Forward() * distance );
					curang = parent.LocalToWorldAngles( curang );
				}
				else
				{
					curpos = parent!.LocalToWorld( curpos ) - curang.Forward() * distance;
				}
			}
			else
			{
				curpos = curpos - curang.Forward() * distance;
			}
		}
		else
		{
			if ( IsValid( parent ) )
			{
				curpos = parent!.LocalToWorld( curpos - curang.Forward() * distance );
				curang = parent.LocalToWorldAngles( curang );
			}
		}

		return (curpos, curang);
	}

	/// <summary>`ply.LocalEyeAngles` is a function in the stable GMod, which is the branch the translation takes; the else branch of doRotate stays as it is in the Lua.</summary>
	static readonly bool PlyHasLocalEyeAngles = true;

	// if CLIENT then
	/// <summary>
	/// The locals of the CLIENT block of the file (enabled, self, pos, smoothpos ... Parent), one set per world; the hooks and the net receivers close over it.
	/// </summary>
	public sealed class Client
	{
		public bool enabled = false;
		public Entity? self;

		public Entity? clientprop;

		// Position
		public Vec3 pos = new( 0, 0, 0 );
		public Vec3 smoothpos = new( 0, 0, 0 );

		// Distance & zooming
		public double distance = 0;
		public double curdistance = 0;
		public double oldcurdistance = 0;
		public double smoothdistance = 0;
		public double maxdistance = 16000;
		public bool adjustmaxdistance = false;

		public double zoomdistance = 0;
		public double zoombind = 0;

		// Angle
		public Ang ang = new( 0, 0, 0 );
		public Ang smoothang = new( 0, 0, 0 );

		public Ang oldeyeang = new( 0, 0, 0 );
		public bool unroll = false;

		// Options
		public bool ParentLocal = false;
		public bool AutoMove = false;
		public bool FreeMove = false;
		public bool LocalMove = false;
		public bool AutoUnclip = false;
		public bool AutoUnclip_IgnoreWater = false;
		public bool AllowZoom = false;
		public bool DrawPlayer = true;
		public bool DrawParent = true;

		// View calculations
		public bool resetViewAngles = false;

		public ConVar pos_speed_convar = null!;

		public Entity? Parent;
		public int? WaitingForID;
		public ConVar mouse_sensitvity = null!;

		public (Entity?, bool) GetParent()
		{
			return (Parent, IsValid( Parent ));
		}

		public Vec3 DoAutoUnclip( Vec3 curpos, Entity? parent, bool HasParent )
		{
			Vec3 start, endpos;

			if ( !AutoMove )
			{
				if ( HasParent )
				{
					start = parent!.GetPos();
				}
				else
				{
					start = self!.GetPos();
				}

				endpos = curpos;
			}
			else
			{
				if ( HasParent )
				{
					start = parent!.LocalToWorld( pos );
				}
				else
				{
					start = pos;
				}

				endpos = curpos;
			}

			var tr = new Trace
			{
				start = start,
				endpos = endpos,
				mask = AutoUnclip_IgnoreWater ? CONTENTS_SOLID : (MASK_WATER | CONTENTS_SOLID), // bit.bor(MASK_WATER, CONTENTS_SOLID)
				mins = new Vec3( -8, -8, -8 ),
				maxs = new Vec3( 8, 8, 8 ),
			};

			var trace = util.TraceHull( tr );

			if ( trace.Hit )
			{
				return trace.HitPos;
			}

			return curpos;
		}

		void ReadPositions()
		{
			// pos/ang
			var x = net.ReadFloat();
			var y = net.ReadFloat();
			var z = net.ReadFloat();
			pos = new Vec3( x, y, z );
			var p = net.ReadFloat();
			var yaw = net.ReadFloat();
			var r = net.ReadFloat();
			ang = new Ang( p, yaw, r );

			unroll = net.ReadBit(); // net.ReadBit() ~= 0

			// distance
			distance = math.Clamp( net.ReadFloat(), -16000, 16000 );
			maxdistance = net.ReadFloat();
			if ( AllowZoom && AutoMove )
			{
				adjustmaxdistance = true;
			}

			// Parent
			WaitingForID = net.ReadInt( 32 );

			if ( WaitingForID != -1 && IsValid( GmodGlobals.Entity( WaitingForID.Value ) ) )
			{
				Parent = GmodGlobals.Entity( WaitingForID.Value );
				WaitingForID = null;
			}
			else if ( WaitingForID == -1 )
			{
				WaitingForID = null;
			}
		}

		public void Load()
		{
			pos_speed_convar = GetConVar( "wire_cam_smooth_amount" );

			hook.Remove( "CalcView", "wire_camera_controller_calcview" );
			hook.Add( "CalcView", "wire_camera_controller_calcview", _ =>
			{
				if ( !enabled ) return null;
				if ( !IsValid( self ) ) { enabled = false; return null; }

				var pos_speed = pos_speed_convar.GetFloat();
				var ang_speed = pos_speed - 2;

				var curpos = pos;
				var curang = ang;
				var curdistance = distance;

				var (parent, HasParent) = GetParent();

				var newview = new Dictionary<string, object?>();

				// AutoMove
				if ( AutoMove )
				{
					// smooth the position
					smoothpos = LerpVector( FrameTime() * pos_speed, smoothpos, curpos );

					pos_speed = pos_speed_convar.GetFloat(); // local pos_speed = pos_speed_convar:GetFloat()
					ang_speed = pos_speed - 2; // local ang_speed = pos_speed - 2

					if ( AllowZoom )
					{
						if ( zoombind != 0 || adjustmaxdistance )
						{
							zoomdistance = math.Clamp( zoomdistance + zoombind * FrameTime() * 100 * math.max( (math.abs( curdistance ) + math.abs( zoomdistance )) / 10, 10 ), 0, math.min( 16000 - curdistance, maxdistance ) );
							zoombind = 0;
							adjustmaxdistance = false;
						}
						curdistance = curdistance + zoomdistance;
					}

					smoothdistance = Lerp( FrameTime() * pos_speed, smoothdistance, curdistance );
					(curpos, curang) = doRotate( curpos, curang, LocalPlayer(), parent, AutoMove, LocalMove, smoothdistance );

					if ( AutoUnclip )
					{
						curpos = DoAutoUnclip( curpos, parent, HasParent );
					}

					// apply view
					newview["origin"] = curpos;
					newview["angles"] = curang;
				}
				else if ( HasParent )
				{
					// smooth BEFORE using toWorld
					smoothpos = LerpVector( FrameTime() * pos_speed, smoothpos, curpos );
					smoothang = LerpAngle( FrameTime() * ang_speed, smoothang, curang );

					(curpos, curang) = doRotate( smoothpos, smoothang, LocalPlayer(), parent, AutoMove, LocalMove, curdistance );

					// now check for auto unclip
					if ( AutoUnclip )
					{
						curpos = DoAutoUnclip( curpos, parent, HasParent );
					}

					// apply view
					newview["origin"] = curpos;
					newview["angles"] = curang;
				}
				else
				{
					// check auto unclip first
					if ( AutoUnclip )
					{
						curpos = DoAutoUnclip( curpos, parent, HasParent );
					}

					// there's no parent, just smooth it
					smoothpos = LerpVector( FrameTime() * pos_speed, smoothpos, curpos );
					smoothang = LerpAngle( FrameTime() * ang_speed, smoothang, curang );
					newview["origin"] = smoothpos;
					newview["angles"] = smoothang;
				}

				newview["drawviewer"] = DrawPlayer; // this doesn't work (probably because I use SetViewEntity serverside)
				return newview;
			} );

			hook.Add( "PlayerBindPress", "wire_camera_controller_zoom", a => // function(ply, bind, pressed)
			{
				var bind = a.Length > 1 ? a[1] as string : null;
				if ( enabled && AllowZoom )
				{
					if ( bind == "invprev" )
					{
						zoombind = -1;
						return true;
					}
					else if ( bind == "invnext" )
					{
						zoombind = 1;
						return true;
					}
				}
				return null;
			} );

			mouse_sensitvity = GetConVar( "sensitivity" );

			hook.Remove( "InputMouseApply", "wire_camera_controller_input_unlock" );
			hook.Add( "InputMouseApply", "wire_camera_controller_input_unlock", a => // function(cmd, x, y, ang)
			{
				var cmd = (CUserCmd)a[0]!;
				var x = System.Convert.ToDouble( a[1] );
				var y = System.Convert.ToDouble( a[2] );
				var ang = (Ang)a[3]!;
				if ( resetViewAngles )
				{
					cmd.SetViewAngles( new Ang( 0, ang.Y, 0 ) );
					resetViewAngles = false;
					return true;
				}

				if ( !enabled ) return null;
				if ( !FreeMove ) return null;
				if ( !IsValid( self ) ) { enabled = false; return null; }
				// feels correct, might not be, but raw values were definitely too fast
				var smooth = mouse_sensitvity.GetFloat() * FrameTime();
				var matrix = new GmodMatrix();
				matrix.SetAngles( ang );
				// could make this a number instead
				if ( unroll )
				{
					var (parent, hasParent) = GetParent();
					if ( hasParent )
					{
						var parentMatrix = new GmodMatrix();
						parentMatrix.SetAngles( parent!.GetAngles() );
						var diffAngles = (matrix.GetInverseTR() * parentMatrix).GetAngles();
						if ( math.abs( diffAngles.Y ) > 90 ) diffAngles = diffAngles with { R = -diffAngles.R };
						matrix.Rotate( new Ang( y * smooth, -x * smooth, diffAngles.R * smooth ) );
					}
					else
					{
						matrix.Rotate( new Ang( y * smooth, -x * smooth, -ang.R * smooth ) );
					}
				}
				else
				{
					matrix.Rotate( new Ang( y * smooth, -x * smooth, 0 ) );
				}
				cmd.SetViewAngles( matrix.GetAngles() );
				return true;
			} );

			//--------------------------------------------------
			// Receiving data from server
			//--------------------------------------------------

			// if the camera is parented to an entity that was very recently
			// created, there is a chance it doesn't exist on the client yet,
			// so we use this hook to wait for it to be created
			hook.Add( "NetworkEntityCreated", "wire_camera_controller_network_entity", a => // function( ent )
			{
				var ent = (Entity)a[0]!;
				if ( WaitingForID != null && ent.EntIndex() == WaitingForID )
				{
					Parent = ent;
					WaitingForID = null;
				}
				return null;
			} );

			net.Receive( "wire_camera_controller_toggle", ( int len ) =>
			{
				var enable = net.ReadBit(); // net.ReadBit() ~= 0
				var cam = net.ReadEntity();

				if ( cam != self && enabled ) return; // another camera controller is already enabled

				self = cam;

				// make the previous parent visible
				// (this also makes the parent visible when you turn off the cam controller)
				var (parent, HasParent) = GetParent();
				if ( HasParent )
				{
					parent!.SetNoDraw( false );
				}

				if ( enable )
				{
					ParentLocal = net.ReadBit();
					AutoMove = net.ReadBit();
					FreeMove = net.ReadBit();
					LocalMove = net.ReadBit();
					AllowZoom = net.ReadBit();
					AutoUnclip = net.ReadBit();
					AutoUnclip_IgnoreWater = net.ReadBit();
					DrawPlayer = net.ReadBit();
					DrawParent = net.ReadBit();
					ReadPositions();

					// Hide the parent if that's what the user wants
					var (parent2, HasParent2) = GetParent();
					if ( HasParent2 && !DrawParent )
					{
						parent2!.SetNoDraw( true );
					}

					// If we switched on, set current positions and angles
					if ( !enabled )
					{
						// Copy them
						smoothpos = new Vec3( pos.X, pos.Y, pos.Z );
						smoothang = new Ang( ang.P, ang.Y, ang.R );
						curdistance = distance;
						smoothdistance = distance;
						zoomdistance = 0;
					}
				}
				else
				{
					WaitingForID = null;
					if ( enabled ) // only do this if it was enabled
					{
						resetViewAngles = true;
					}
				}

				enabled = enable;
			} );

			net.Receive( "wire_camera_controller_sync", ( int len ) =>
			{
				if ( !enabled || !IsValid( self ) ) return;
				var cam = net.ReadEntity();
				if ( cam != self ) return; // another cam controller is trying to hijack us

				ReadPositions();
			} );
		}
	}

	/// <summary>The CLIENT block of the file: <see cref="Client.Load"/> registers its hooks and net receivers. The ENT functions below do not exist on the client (return -- No more client).</summary>
	public static Client LoadClient()
	{
		var c = new Client();
		c.Load();
		return c;
	}
	// return -- No more client

	//--------------------------------------------------
	// Initialize
	//--------------------------------------------------

	public bool Activated; // Whether or not to activate the cam controller for all players sitting in linked vehicles, or as soon as a player sits in a linked vehicle
	public bool Active; // Whether the player is currently being shown the camera view.
	public double? FOV; // The FOV of the player's view. (By default, do not change the FOV.)
	public bool FLIR; // Whether infrared view is turned on.

	public Vec3 Position;
	public Ang Angle;
	public double Distance;
	public double MaxDistance;
	public bool UnRoll;

	public List<Entity> Players = new();
	public List<Entity> Vehicles = new();

	public double NextGetContraption;
	public double NextUpdateOutputs;

	public List<Entity> Entities = new();
	public Entity? Parent;
	public bool ParentLocal, AutoMove, FreeMove, LocalMove, AllowZoom, AutoUnclip, AutoUnclip_IgnoreWater, DrawPlayer, DrawParent;
	public bool? OldDupe;
	public bool NeedsSyncSettings, NeedsSyncPositions;

	public override void Initialize()
	{
		base.Initialize(); // BaseClass.Initialize(self)
		WireLib.CreateOutputs( this, new[]
		{
			"On",
			"HitPos (The hitpos of a trace emitted from the user) [VECTOR]",
			"CamPos (The position of the camera.\nTakes clientside rotation into account, but not clientside zooming.) [VECTOR]",
			"CamDir (The direction of the camera, in vector form.\nTakes clientside rotation into account.) [VECTOR]",
			"CamAng (The direction of the camera, in angle form.\nTakes clientside rotation into account.) [ANGLE]",
			"Trace (A trace emitted from the user) [RANGER]",
		} );
		WireLib.CreateInputs( this, new[]
		{
			"Activated",
			"Direction (Sets the direction of the camera, in vector form.\nIf clientside movement is enabled, this is ignored.) [VECTOR]",
			"Angle (Sets the direction of the camera, in angle form.\nIf clientside movement is enabled, this is ignored.) [ANGLE]",
			"Position (Sets the position of the camera.\nIf clientside movement is enabled, this specifies the center of the camera's orbit.) [VECTOR]",
			"Distance (Sets the 'distance' of the camera.\nIn other words, the camera will be moved away from the specified position by this amount.\nIf clientside zooming is enabled, this is the farthest you can zoom in.)",
			"MaxDistance (Sets the max distance the camera can zoom out to.\n Needs clientside movement and clientside zooming to be enabled.)",
			"UnRoll (If free movement is enabled, this resets the roll back to zero.)",
			"Parent (Parents the camera to this entity.) [ENTITY]",
			"FilterEntities (In addition to ignoring the contraption of the 'Parent' entity, or the cam controller itself\nif parent isn't used, entities in this list will be ignored by the 'HitPos' and 'Trace' outputs) [ARRAY]",
			"FLIR",
			"FOV",
			"Vehicles (Links all vehicles of passed array to this cam controller) [ARRAY]",
		} );

		Activated = false; // Whether or not to activate the cam controller for all players sitting in linked vehicles, or as soon as a player sits in a linked vehicle
		Active = false; // Whether the player is currently being shown the camera view.
		FOV = null; // The FOV of the player's view. (By default, do not change the FOV.)
		FLIR = false; // Whether infrared view is turned on.

		Position = new Vec3( 0, 0, 0 );
		Angle = new Ang( 0, 0, 0 );
		Distance = 0;
		MaxDistance = 16000;
		UnRoll = false;

		Players = new List<Entity>();
		Vehicles = new List<Entity>();

		NextGetContraption = 0;
		NextUpdateOutputs = 0;

		GetCameraFilterEntities();

		ColorByLinkStatus( LINK_STATUS_UNLINKED );
	}

	//--------------------------------------------------
	// UpdateOverlay
	//--------------------------------------------------

	public void UpdateOverlay()
	{
		var unclip = AutoUnclip ? "Yes" : "No";
		if ( AutoUnclip_IgnoreWater ) unclip = unclip + " (Ignores water)";

		SetOverlayText(
			string.Format( "Local Coordinates: {0}\nClient side movement: {1}\nFree movement: {2}\nCL movement local to parent: {3}\nClient side zooming: {4}\nAuto unclip: {5}\nDraw player: {6}\nDraw parent: {7}\n\nActivated: {8}",
				ParentLocal ? "Yes" : "No",
				AutoMove ? "Yes" : "No",
				FreeMove ? "Yes" : "No",
				LocalMove ? "Yes" : "No",
				AllowZoom ? "Yes" : "No",
				unclip,
				DrawPlayer ? "Yes" : "No",
				DrawParent ? "Yes" : "No",
				Activated ? "Yes" : "No"
			)
		);
	}

	/// <summary>ipairs(t) of a table argument: the values of the array part, in order (a list, or a table keyed 1, 2, 3 ...).</summary>
	static IEnumerable<object?> Ipairs( object? t )
	{
		if ( t is IDictionary d )
		{
			for ( double i = 1; d.Contains( i ); i++ ) yield return d[i];
		}
		else if ( t is IEnumerable e and not string )
		{
			foreach ( var v in e ) yield return v;
		}
	}

	//--------------------------------------------------
	// Setup
	//--------------------------------------------------

	public void Setup( object? ParentLocal, object? AutoMove, object? FreeMove, object? LocalMove, object? AllowZoom, object? AutoUnclip, object? DrawPlayer, object? AutoUnclip_IgnoreWater, object? DrawParent, object? Vehicles )
	{
		this.ParentLocal = tobool( ParentLocal );
		this.AutoMove = tobool( AutoMove );
		this.FreeMove = tobool( FreeMove );
		this.LocalMove = tobool( LocalMove );
		this.AllowZoom = tobool( AllowZoom );
		this.AutoUnclip = tobool( AutoUnclip );
		this.AutoUnclip_IgnoreWater = tobool( AutoUnclip_IgnoreWater );
		this.DrawPlayer = tobool( DrawPlayer );
		this.DrawParent = tobool( DrawParent );

		if ( Lua.Truthy( Vehicles ) )
		{
			foreach ( var v in Ipairs( Vehicles ) )
			{
				if ( TypeID( v ) != TYPE_ENTITY ) continue;
				if ( !IsValid( v as Entity ) ) continue;
				LinkEnt( (Entity)v! );
			}
		}

		UpdateOverlay();
	}

	//--------------------------------------------------
	// Data sending
	//--------------------------------------------------

	static void SendPositions( Vec3 pos, Ang ang, double dist, Entity? parent, bool unroll, double maxdist )
	{
		// pos/ang
		net.WriteFloat( pos.X );
		net.WriteFloat( pos.Y );
		net.WriteFloat( pos.Z );
		net.WriteFloat( ang.P );
		net.WriteFloat( ang.Y );
		net.WriteFloat( ang.R );

		net.WriteBit( unroll );

		// distance
		net.WriteFloat( dist );
		net.WriteFloat( maxdist );

		// parent
		var id = IsValid( parent ) ? parent!.EntIndex() : -1;
		net.WriteInt( id, 32 );
	}

	public void SyncSettings( Entity? ply = null, bool? active = null )
	{
		var Active = active ?? this.Active; // if active == nil then active = self.Active end
		net.Start( "wire_camera_controller_toggle" );
		net.WriteBit( Active );
		net.WriteEntity( this );
		if ( this.Active )
		{
			net.WriteBit( ParentLocal );
			net.WriteBit( AutoMove );
			net.WriteBit( FreeMove );
			net.WriteBit( LocalMove );
			net.WriteBit( AllowZoom );
			net.WriteBit( AutoUnclip );
			net.WriteBit( AutoUnclip_IgnoreWater );
			net.WriteBit( DrawPlayer );
			net.WriteBit( DrawParent );
			SendPositions( Position, Angle, Distance, Parent, UnRoll, MaxDistance );
		}
		if ( IsValid( ply ) ) net.Send( ply ); else net.Send( Players ); // if not IsValid(ply) then ply = self.Players end
	}

	public void SyncPositions( Entity? ply = null )
	{
		net.Start( "wire_camera_controller_sync", true );
		net.WriteEntity( this );
		SendPositions( Position, Angle, Distance, Parent, UnRoll, MaxDistance );
		if ( IsValid( ply ) ) net.Send( ply ); else net.Send( Players ); // if not IsValid(ply) then ply = self.Players end
	}

	//--------------------------------------------------
	// GetContraption
	// Used in UpdateOutputs to make the traces ignore the contraption
	//--------------------------------------------------
	public void GetCameraFilterEntities()
	{
		if ( CurTime() < NextGetContraption ) return;
		NextGetContraption = CurTime() + 5;

		Entities = new List<Entity>();

		Entity parent = this;
		if ( IsValid( Parent ) ) parent = Parent!;

		var ents = constraint.GetAllConstrainedEntities( parent );
		foreach ( var v in ents ) // for k,v in pairs( ents ) do
		{
			Entities.Add( v );
		}
		if ( Inputs != null && Inputs.TryGetValue( "FilterEntities", out var fi ) && fi is Dictionary<string, object?> fe && Lua.Truthy( fe["Value"] ) ) // self.Inputs.FilterEntities and self.Inputs.FilterEntities.Value
		{
			foreach ( var v in PairsValues( fe["Value"] ) ) // for k,v in pairs( self.Inputs.FilterEntities.Value ) do
			{
				if ( v is Entity ve && IsValid( ve ) ) // IsEntity( v ) and IsValid( v )
				{
					Entities.Add( ve );
				}
			}
		}
	}

	/// <summary>pairs(t) values of an array wire value (a table keyed 1, 2, 3 ... or a list).</summary>
	static IEnumerable<object?> PairsValues( object? t )
	{
		if ( t is IDictionary d ) return d.Values.Cast<object?>().ToArray();
		if ( t is IEnumerable e and not string ) return e.Cast<object?>().ToArray();
		return System.Array.Empty<object?>();
	}

	//--------------------------------------------------
	// UpdateOutputs
	//--------------------------------------------------
	public void UpdateOutputs()
	{
		if ( CurTime() < NextUpdateOutputs ) return;
		NextUpdateOutputs = CurTime() + 0.1;

		var ply = Players.Count > 0 ? Players[0] : null;

		if ( Active && IsValid( ply ) )
		{
			var parent = Parent;
			var HasParent = IsValid( parent );

			var (pos, ang) = (Position, Angle);

			var curpos = pos;
			var curang = ang;
			(curpos, curang) = doRotate( curpos, curang, ply!, parent, AutoMove, LocalMove, Distance );

			// AutoUnclip
			if ( AutoUnclip )
			{
				Vec3 start, endpos;

				if ( !AutoMove )
				{
					if ( HasParent )
					{
						start = parent!.GetPos();
					}
					else
					{
						start = GetPos();
					}

					endpos = curpos;
				}
				else
				{
					if ( HasParent )
					{
						start = parent!.LocalToWorld( pos );
					}
					else
					{
						start = pos;
					}

					endpos = curpos;
				}

				var tr = new Trace
				{
					start = start,
					endpos = endpos,
					mask = AutoUnclip_IgnoreWater ? CONTENTS_SOLID : (MASK_WATER | CONTENTS_SOLID), // bit.bor(MASK_WATER, CONTENTS_SOLID)
					mins = new Vec3( -8, -8, -8 ),
					maxs = new Vec3( 8, 8, 8 ),
				};

				var trace2 = util.TraceHull( tr );

				if ( trace2.Hit )
				{
					curpos = trace2.HitPos;
				}
			}

			var trace = util.TraceLine( new Trace { start = curpos, endpos = curpos + curang.Forward() * 999999999, filter = Entities } );
			trace.RealStartPos = curpos;
			var hitPos = trace.HitPos; // trace.HitPos or Vector(0,0,0)

			if ( OldDupe == true )
			{
				WireLib.TriggerOutput( this, "X", hitPos.X );
				WireLib.TriggerOutput( this, "Y", hitPos.Y );
				WireLib.TriggerOutput( this, "Z", hitPos.Z );
			}

			WireLib.TriggerOutput( this, "HitPos", hitPos );
			WireLib.TriggerOutput( this, "CamPos", curpos );
			WireLib.TriggerOutput( this, "CamDir", curang.Forward() );
			WireLib.TriggerOutput( this, "CamAng", curang );
			WireLib.TriggerOutput( this, "Trace", trace );
		}
		else
		{
			if ( OldDupe == true )
			{
				WireLib.TriggerOutput( this, "X", 0.0 );
				WireLib.TriggerOutput( this, "Y", 0.0 );
				WireLib.TriggerOutput( this, "Z", 0.0 );
			}

			WireLib.TriggerOutput( this, "HitPos", new Vec3( 0, 0, 0 ) );
			WireLib.TriggerOutput( this, "CamPos", new Vec3( 0, 0, 0 ) );
			WireLib.TriggerOutput( this, "CamDir", new Vec3( 0, 0, 0 ) );
			WireLib.TriggerOutput( this, "CamAng", new Ang( 0, 0, 0 ) );
			WireLib.TriggerOutput( this, "Trace", null );
		}
	}

	//--------------------------------------------------
	// Think
	//--------------------------------------------------
	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		if ( NeedsSyncSettings )
		{
			NeedsSyncSettings = false;
			SyncSettings();
		}
		if ( NeedsSyncPositions )
		{
			NeedsSyncPositions = false;
			SyncPositions();
		}

		GetCameraFilterEntities();
		UpdateOutputs();

		NextThink( CurTime() );
		return true;
	}

	//--------------------------------------------------
	// PVS Hook
	//--------------------------------------------------
	// hook.Add("SetupPlayerVisibility", "gmod_wire_cameracontroller", ...) is in Load

	//--------------------------------------------------
	// OnRemove
	//--------------------------------------------------

	public override void OnRemove()
	{
		if ( IsValid( Parent ) )
		{
			Parent!.RemoveCallOnRemove( "wire_camera_controller_remove_parent" );
		}

		ClearEntities();
		base.OnRemove(); // BaseClass.OnRemove(self)
	}

	//--------------------------------------------------
	// DisableCam
	//--------------------------------------------------

	public void DisableCam( Entity? ply = null )
	{
		if ( Vehicles.Count == 0 && ply == null ) // if the cam controller isn't linked, it controls the owner's view
		{
			ply = GetPlayer();
		}

		SetFOV( ply, false );
		SetFLIR( ply, false );

		SyncSettings( ply, false );

		if ( IsValid( ply ) )
		{
			for ( var i = 0; i < Players.Count; i++ )
			{
				if ( Players[i] == ply )
				{
					Players.RemoveAt( i ); // table.remove( self.Players, i )
					break;
				}
			}

			ply!["CamController"] = null;
		}
		else
		{
			Players = new List<Entity>();
		}

		if ( Players.Count == 0 )
		{
			WireLib.TriggerOutput( this, "On", 0.0 );
			Active = false;
			ColorByLinkStatus( LINK_STATUS_LINKED );
		}
	}

	//--------------------------------------------------
	// EnableCam
	//--------------------------------------------------

	public void EnableCam( Entity? ply = null )
	{
		// if we're in the middle of being pasted, then there may be linked vehicles
		// that we don't know about yet so we just ignore the call. See wiremod/wire#1062
		if ( DuplicationInProgress == true ) return;

		if ( Vehicles.Count == 0 && ply == null ) // if the cam controller isn't linked, it controls the owner's view
		{
			ply = GetPlayer();
		}

		if ( IsValid( ply ) )
		{
			for ( var i = 0; i < Players.Count; i++ )
			{
				if ( Players[i] == ply ) return; // check if this player is already active
			}

			Players.Add( ply! );
			ply!["CamController"] = this;

			SetFOV( ply );
			SetFLIR( ply );

			WireLib.TriggerOutput( this, "On", 1.0 );
			Active = true;

			ColorByLinkStatus( LINK_STATUS_ACTIVE );

			SyncSettings( ply );
		}
		else // No player specified, activate cam for everyone not already active
		{
			var lookup = new HashSet<Entity>();
			for ( var i = 0; i < Players.Count; i++ ) lookup.Add( Players[i] );

			for ( var i = Vehicles.Count - 1; i >= 0; i-- )
			{
				var veh = Vehicles[i];
				if ( IsValid( veh ) )
				{
					var ply2 = veh.GetDriver();
					if ( IsValid( ply2 ) )
					{
						if ( !lookup.Contains( ply2! ) )
						{
							EnableCam( ply2 );
						}
					}
				}
				else
				{
					UnlinkEnt( veh );
				}
			}
		}
	}

	//--------------------------------------------------
	// SetFOV
	//--------------------------------------------------

	public void SetFOV( Entity? ply, bool? b = null )
	{
		if ( b == null && FOV != null ) b = true;
		if ( FOV == 0 ) b = false;

		if ( IsValid( ply ) )
		{
			if ( b == true )
			{
				if ( !Lua.Truthy( ply!["Wire_Cam_DefaultFOV"] ) )
				{
					ply["Wire_Cam_DefaultFOV"] = ply.GetFOV();
				}

				if ( ply.GetFOV() != FOV )
				{
					ply.SetFOV( FOV!.Value, 0 );
				}
			}
			else if ( Lua.Truthy( ply!["Wire_Cam_DefaultFOV"] ) )
			{
				var def = System.Convert.ToDouble( ply["Wire_Cam_DefaultFOV"] );
				if ( ply.GetFOV() != def )
				{
					ply.SetFOV( def, 0 );
				}
				ply["Wire_Cam_DefaultFOV"] = null;
			}
		}
		else
		{
			for ( var i = Players.Count - 1; i >= 0; i-- )
			{
				var ply2 = Players[i];
				if ( IsValid( ply2 ) )
				{
					SetFOV( ply2, b );
				}
				else
				{
					Players.RemoveAt( i ); // table.remove( self.Players, i )
				}
			}
		}
	}

	//--------------------------------------------------
	// SetFLIR
	//--------------------------------------------------

	public void SetFLIR( Entity? ply, bool? b = null )
	{
		b ??= FLIR; // if b == nil then b = self.FLIR end

		if ( IsValid( ply ) )
		{
			if ( b == true )
			{
				Wire.Gmod.FLIR.start( ply );
			}
			else
			{
				Wire.Gmod.FLIR.stop( ply );
			}
		}
		else
		{
			for ( var i = Players.Count - 1; i >= 0; i-- )
			{
				var ply2 = Players[i];
				if ( IsValid( ply2 ) )
				{
					SetFLIR( ply2, b );
				}
				else
				{
					Players.RemoveAt( i ); // table.remove( self.Players, i )
				}
			}
		}
	}

	//--------------------------------------------------
	// LocalizePositions
	//--------------------------------------------------

	public void LocalizePositions( bool b )
	{
		if ( ParentLocal ) return;
		// Localize the position if we have a parent
		if ( IsValid( Parent ) )
		{
			var parent = Parent!;
			if ( b )
			{
				Position = parent.WorldToLocal( Position );
				Angle = parent.WorldToLocalAngles( Angle );
			}
			else
			{
				Position = parent.LocalToWorld( Position );
				Angle = parent.LocalToWorldAngles( Angle );
			}
		}
	}

	//--------------------------------------------------
	// TriggerInput
	//--------------------------------------------------

	public override void TriggerInput( string name, object? value )
	{
		if ( name == "Activated" )
		{
			Activated = Lua.ToNumber( value ) != 0; // value ~= 0
			if ( Activated ) EnableCam(); else DisableCam();
			UpdateOverlay();
		}
		else if ( name == "Zoom" || name == "FOV" )
		{
			FOV = math.Clamp( Lua.ToNumber( value )!.Value, 0, 90 );
			if ( !Activated ) return;
			SetFOV( null );
		}
		else if ( name == "FLIR" )
		{
			FLIR = Lua.ToNumber( value ) != 0; // value ~= 0
			if ( !Activated ) return;
			SetFLIR( null );
		}
		else if ( name == "Vehicles" )
		{
			ClearEntities();
			foreach ( var v in Ipairs( value ) ) // for k, v in ipairs( value ) do
			{
				if ( TypeID( v ) != TYPE_ENTITY ) continue;
				if ( !IsValid( v as Entity ) ) continue;
				LinkEnt( (Entity)v! );
			}
		}
		else
		{
			LocalizePositions( false );

			if ( name == "Parent" )
			{
				Parent = value as Entity;
			}
			else if ( name == "Position" )
			{
				Position = (Vec3)value!;
			}
			else if ( name == "Distance" )
			{
				Distance = Lua.ToNumber( value )!.Value;
			}
			else if ( name == "MaxDistance" )
			{
				MaxDistance = Lua.ToNumber( value )!.Value;
			}
			else if ( name == "UnRoll" )
			{
				UnRoll = tobool( value );
			}
			else if ( name == "Direction" )
			{
				Angle = SourceMath.VectorAngles( (Vec3)value! ); // value:Angle()
			}
			else if ( name == "Angle" )
			{
				Angle = (Ang)value!;
			}
			else if ( name == "X" )
			{
				Position = Position with { X = Lua.ToNumber( value )!.Value };
			}
			else if ( name == "Y" )
			{
				Position = Position with { Y = Lua.ToNumber( value )!.Value };
			}
			else if ( name == "Z" )
			{
				Position = Position with { Z = Lua.ToNumber( value )!.Value };
			}
			else if ( name == "Pitch" )
			{
				Angle = Angle with { P = Lua.ToNumber( value )!.Value };
			}
			else if ( name == "Yaw" )
			{
				Angle = Angle with { Y = Lua.ToNumber( value )!.Value };
			}
			else if ( name == "Roll" )
			{
				Angle = Angle with { R = Lua.ToNumber( value )!.Value };
			}

			LocalizePositions( true );
			NeedsSyncPositions = true;
		}
	}

	//--------------------------------------------------
	// HiSpeed Access
	//--------------------------------------------------

	static readonly string?[] hispeed_ports =
	{
		null, // the table is 1 based
		// camera settings
		"Activated", // [1]
		"Parent", // [2]
		"Zoom", // [3]
		"FOV", // [4]
		"FLIR", // [5]

		// camera position
		"X", // [6]
		"Y", // [7]
		"Z", // [8]
		"Distance", // [9]

		// camera angle (direction omitted as angle is the same thing)
		"Pitch", // [10]
		"Yaw", // [11]
		"Roll", // [12]
		"UnRoll", // [13]

		// controller settings
		"ParentLocal", // [14]
		"AutoMove", // [15]
		"FreeMove", // [16]
		"LocalMove", // [17]
		"AllowZoom", // [18]
		"AutoUnclip", // [19]
		"AutoUnclip_IgnoreWater", // [20]
		"DrawPlayer", // [21]
		"DrawParent", // [22]
	};

	/// <summary>self[key] of the controller settings the high speed port writes (key is one of hispeed_ports 14..22).</summary>
	bool SettingGet( string key ) => key switch
	{
		"ParentLocal" => ParentLocal, "AutoMove" => AutoMove, "FreeMove" => FreeMove, "LocalMove" => LocalMove, "AllowZoom" => AllowZoom,
		"AutoUnclip" => AutoUnclip, "AutoUnclip_IgnoreWater" => AutoUnclip_IgnoreWater, "DrawPlayer" => DrawPlayer, _ => DrawParent,
	};
	void SettingSet( string key, bool v )
	{
		switch ( key )
		{
			case "ParentLocal": ParentLocal = v; break;
			case "AutoMove": AutoMove = v; break;
			case "FreeMove": FreeMove = v; break;
			case "LocalMove": LocalMove = v; break;
			case "AllowZoom": AllowZoom = v; break;
			case "AutoUnclip": AutoUnclip = v; break;
			case "AutoUnclip_IgnoreWater": AutoUnclip_IgnoreWater = v; break;
			case "DrawPlayer": DrawPlayer = v; break;
			default: DrawParent = v; break;
		}
	}

	public bool WriteCell( double address, object? value )
	{
		// hispeed_ports[address] is nil for an address that is no integer key
		if ( address != math.floor( address ) || address < 1 || address >= hispeed_ports.Length ) return false;

		var key = hispeed_ports[(int)address]!;
		if ( address < 14 )
		{
			if ( address == 2 ) value = GmodGlobals.Entity( (int)Lua.ToNumber( value )!.Value ); // special case: parent entity by entid
			TriggerInput( key, value );
			return true;
		}
		else
		{
			var v = tobool( value );
			if ( SettingGet( key ) != v )
			{
				SettingSet( key, v );
				NeedsSyncSettings = true;
				return true;
			}
		}

		return false;
	}

	//--------------------------------------------------
	// Enter/exit vehicle hooks
	//--------------------------------------------------
	// hook.Add("PlayerEnteredVehicle" / "PlayerLeaveVehicle", "gmod_wire_cameracontroller", ...) are in Load

	//--------------------------------------------------
	// Leave camera manually
	//--------------------------------------------------
	// concommand.Add( "wire_cameracontroller_leave", ...) is in Load

	//--------------------------------------------------
	// Linking to vehicles
	//--------------------------------------------------

	public void UpdateMarks()
	{
		WireLib.SendMarks( this, Vehicles );
	}

	public bool ClearEntities()
	{
		DisableCam();

		for ( var i = 0; i < Vehicles.Count; i++ )
		{
			var vehicle = Vehicles[i];
			if ( IsValid( vehicle ) )
			{
				vehicle.RemoveCallOnRemove( "wire_camera_controller_remove_pod" );
				vehicle["CamController"] = null;
			}
		}

		Vehicles = new List<Entity>();
		UpdateMarks();
		return true;
	}

	/// <summary>`return false, "Must link to a vehicle"` is (false, message); `return false` is (false, null).</summary>
	public (bool, string?) LinkEnt( Entity? pod )
	{
		pod = WireLib.GetClosestRealVehicle( pod, GetPos(), GetPlayer() );

		if ( !IsValid( pod ) || !pod!.IsVehicle() ) return (false, "Must link to a vehicle");
		for ( var i = 0; i < Vehicles.Count; i++ )
		{
			if ( Vehicles[i] == pod )
			{
				return (false, null);
			}
		}

		pod["CamController"] = this;
		var pod2 = pod;
		pod.CallOnRemove( "wire_camera_controller_remove_pod", _ =>
		{
			UnlinkEnt( pod2 );
		} );

		Vehicles.Add( pod );
		Players = new List<Entity>();

		if ( !Active )
		{
			if ( Vehicles.Count > 0 )
			{
				ColorByLinkStatus( LINK_STATUS_LINKED );
			}
			else
			{
				ColorByLinkStatus( LINK_STATUS_UNLINKED );
			}
		}

		if ( IsValid( pod.GetDriver() ) )
		{
			EnableCam( pod.GetDriver() );
		}

		UpdateMarks();
		return (true, null);
	}

	public bool UnlinkEnt( Entity pod )
	{
		var idx = 0;
		for ( var i = 1; i <= Vehicles.Count; i++ )
		{
			if ( Vehicles[i - 1] == pod )
			{
				idx = i;
				break;
			}
		}
		if ( idx == 0 ) return false;

		if ( IsValid( pod.GetDriver() ) )
		{
			DisableCam( pod.GetDriver() );
		}

		pod.RemoveCallOnRemove( "wire_camera_controller_remove_pod" );
		Vehicles.RemoveAt( idx - 1 ); // table.remove( self.Vehicles, idx )
		pod["CamController"] = null;

		if ( !Active )
		{
			if ( Vehicles.Count > 0 )
			{
				ColorByLinkStatus( LINK_STATUS_LINKED );
			}
			else
			{
				ColorByLinkStatus( LINK_STATUS_UNLINKED );
			}
		}

		UpdateMarks();
		return true;
	}

	//--------------------------------------------------
	// Dupe support
	//--------------------------------------------------

	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self)
		var veh = new List<object?>();
		for ( var i = 0; i < Vehicles.Count; i++ )
		{
			veh.Add( (double)Vehicles[i].EntIndex() );
		}
		info["Vehicles"] = veh;

		info["OldDupe"] = OldDupe;

		// Other options are saved using duplicator.RegisterEntityClass

		return info;
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		if ( Lua.Truthy( info.GetValueOrDefault( "cam" ) ) || Lua.Truthy( info.GetValueOrDefault( "pod" ) ) || Lua.Truthy( info.GetValueOrDefault( "OldDupe" ) ) ) // OLD DUPE DETECTED
		{
			if ( Lua.Truthy( info.GetValueOrDefault( "cam" ) ) )
			{
				var CamEnt = GetEntByID( info["cam"] );
				if ( IsValid( CamEnt ) ) CamEnt!.Remove();
			}

			if ( Lua.Truthy( info.GetValueOrDefault( "pod" ) ) )
			{
				var pod = GetEntByID( info["pod"] );
				if ( Vehicles.Count == 0 ) Vehicles.Add( pod! ); else Vehicles[0] = pod!; // self.Vehicles[1] = GetEntByID( info.pod )
			}

			WireLib.AdjustSpecialInputs( this, new List<string>
			{
				"Activated", "X", "Y", "Z", "Pitch", "Yaw", "Roll",
				"Angle [ANGLE]", "Position [VECTOR]", "Distance", "UnRoll", "Direction [VECTOR]",
				"Parent [ENTITY]", "FLIR", "FOV",
			} );

			WireLib.AdjustSpecialOutputs( this, new List<string>
			{
				"On", "X", "Y", "Z", "HitPos [VECTOR]",
				"CamPos [VECTOR]", "CamDir [VECTOR]", "CamAng [ANGLE]",
				"Trace [RANGER]",
			} );

			OldDupe = true;
		}
		else
		{
			var veh = info.GetValueOrDefault( "Vehicles" ) as IList;
			if ( veh != null )
			{
				for ( var i = 0; i < veh.Count; i++ )
				{
					LinkEnt( GetEntByID( veh[i] ) );
				}
			}
		}

		timer.Simple( 0.1, () => { if ( IsValid( this ) ) UpdateMarks(); } ); // timers solve everything (the entity isn't valid on the client at first, so we wait a bit)
	}

	// the fields the duplicator saves (ParentLocal ... Vehicles) and the ones the tests and tools read
	protected override object? TblMember( string key ) => key switch
	{
		"ParentLocal" => ParentLocal, "AutoMove" => AutoMove, "FreeMove" => FreeMove, "LocalMove" => LocalMove, "AllowZoom" => AllowZoom,
		"AutoUnclip" => AutoUnclip, "DrawPlayer" => DrawPlayer, "AutoUnclip_IgnoreWater" => AutoUnclip_IgnoreWater, "DrawParent" => DrawParent,
		"Vehicles" => Vehicles, "Players" => Players, "Marks" => Vehicles, "Activated" => Activated, "Active" => Active, "FOV" => FOV, "FLIR" => FLIR,
		"Position" => Position, "Angle" => Angle, "Distance" => Distance, "MaxDistance" => MaxDistance, "UnRoll" => UnRoll, "Parent" => Parent, "OldDupe" => OldDupe,
		_ => null,
	};

	// ent:Setup / LinkEnt / UnlinkEnt / ClearEntities / WriteCell by name (WireLib.MakeWireEnt, the link stools, the memory callers)
	public override bool Has( string name ) => name is "Setup" or "LinkEnt" or "UnlinkEnt" or "ClearEntities" or "WriteCell" or "EnableCam" or "DisableCam" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => args.Length > i ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ), A( 3 ), A( 4 ), A( 5 ), A( 6 ), A( 7 ), A( 8 ), A( 9 ) ); return null; }
		if ( name == "LinkEnt" ) { var (ok, err) = LinkEnt( A( 0 ) as Entity ); return err == null ? new object?[] { ok } : new object?[] { ok, err }; }
		if ( name == "UnlinkEnt" ) return UnlinkEnt( (Entity)A( 0 )! );
		if ( name == "ClearEntities" ) return ClearEntities();
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( A( 0 ) ), A( 1 ) );
		if ( name == "EnableCam" ) { EnableCam( A( 0 ) as Entity ); return null; }
		if ( name == "DisableCam" ) { DisableCam( A( 0 ) as Entity ); return null; }
		return base.Call( name, args );
	}

	/// <summary>
	/// The file level after the ENT table, in the order of the Lua file: the net strings, the hooks of the server half (SetupPlayerVisibility,
	/// PlayerEnteredVehicle, PlayerLeaveVehicle), the console command, the aliases and duplicator.RegisterEntityClass. A client world runs the CLIENT block instead.
	/// </summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_cameracontroller", () => new GmodWireCameracontroller() );
		if ( GmodWorld.Current.IsClient )
		{
			LoadClient();
			return;
		}

		util.AddNetworkString( "wire_camera_controller_toggle" );
		util.AddNetworkString( "wire_camera_controller_sync" );

		hook.Add( "SetupPlayerVisibility", "gmod_wire_cameracontroller", a => // function(player)
		{
			var player = (Entity)a[0]!;
			var cam = player["CamController"] as GmodWireCameracontroller;
			if ( IsValid( cam ) )
			{
				var pos = cam!.Position;
				if ( IsValid( cam.Parent ) ) pos = cam.Parent!.LocalToWorld( pos );
				Wire.Gmod.Gmod.AddOriginToPVS( pos );
			}
			return null;
		} );

		hook.Add( "PlayerEnteredVehicle", "gmod_wire_cameracontroller", a => // function(player, vehicle)
		{
			var (player, vehicle) = ((Entity)a[0]!, (Entity)a[1]!);
			if ( vehicle["CamController"] is GmodWireCameracontroller cam && IsValid( cam ) && cam.Activated )
			{
				cam.EnableCam( player );
			}
			return null;
		} );
		hook.Add( "PlayerLeaveVehicle", "gmod_wire_cameracontroller", a => // function(player, vehicle)
		{
			var (player, vehicle) = ((Entity)a[0]!, (Entity)a[1]!);
			if ( vehicle["CamController"] is GmodWireCameracontroller cam && IsValid( cam ) && cam.Activated )
			{
				cam.DisableCam( player );
			}
			return null;
		} );

		concommand.Add( "wire_cameracontroller_leave", ( player, cmd, args ) =>
		{
			if ( player["CamController"] is GmodWireCameracontroller cam && IsValid( cam ) )
			{
				cam.DisableCam( player );
			}
		} );

		WireLib.AddInputAlias( "gmod_wire_cameracontroller", "Zoom", "FOV" ); // the file level ENT is the class being registered
		WireLib.AddOutputAlias( "gmod_wire_cameracontroller", "XYZ", "HitPos" );

		duplicator.RegisterEntityClass( "gmod_wire_cameracontroller", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "ParentLocal", "AutoMove", "FreeMove", "LocalMove", "AllowZoom", "AutoUnclip", "DrawPlayer", "AutoUnclip_IgnoreWater", "DrawParent", "Vehicles" );
	}
}
