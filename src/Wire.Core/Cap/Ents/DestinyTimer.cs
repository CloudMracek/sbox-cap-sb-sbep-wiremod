using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/destiny_timer.lua (Destiny Timer, Madman07, gui by AlexALX): shared part and the SERVER block. ENT.Type = "anim", ENT.Base = "base_anim".
/// GAPS: Resource Distribution does not exist; WireLib.BuildDupeInfo / ApplyDupeInfo are not carried (the engine layer's duplicator copies wire links);
/// ENT.Touch needs the engine layer's touch probe (WantsTouch); the CLIENT half is DestinyTimerCl.
/// </summary>
public class DestinyTimerEntity : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// Use the Stargate addon to add LS, RD and Wire support to this entity
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public bool HasWire = true;

	public string PrintName = "Destiny Timer";
	public string WireDebugName = "Destiny Timer";
	public string Author = "Madman07, Rafael De Jongh, AlexALX";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (Register)

	public int RenderGroup = GmodConstShieldCore.RENDERGROUP_BOTH;
	public bool AutomaticFrameAdvance = true;

	public static readonly (string Start, string Stop) SoundsT = ( Sound( "destiny/timer_start.wav" ), Sound( "destiny/timer_stop.wav" ) );
	public (string Start, string Stop) Sounds = SoundsT;

	public bool Count;
	public int Minutes, Seconds, MiliSeconds;
	public double WireCount;
	public double WireMinutes, WireSeconds;
	public bool WireReset, WirePause;
	public bool AutoStart, AutoStop, AutoClose, CountUp;
	public Entity? LockedGate;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		util.PrecacheModel( "models/Iziraider/destinytimer/timer.mdl" );
		SetModel( "models/Iziraider/destinytimer/timer.mdl" );

		SetName( "Destiny Timer" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetUseType( SIMPLE_USE );

		CreateWireInputs( "Count", "Pause", "Reset", "Minutes", "Seconds", "Normal Font", "Auto Start", "Auto Reset", "Auto Close", "Count Up", "Disable Use" );
		CreateWireOutputs( "End", "Close Stargate", "Minutes", "Seconds" );

		Count = true;
		Minutes = 0;
		Seconds = 0;
		MiliSeconds = 0;

		WireCount = 0;
		WireMinutes = 0;
		WireSeconds = 0;
		WireReset = false;
		WirePause = false;

		AutoStart = false;
		AutoStop = false;
		AutoClose = false;
		CountUp = false;

		WantsTouch = true; // the entity defines ENT:Touch
	}

	public override void Use( Entity? ply )
	{
		if ( GetWire( "Disable Use", 0.0 ) >= 1 ) return;

		net.Start( "CAP.DestinyTimer" );
		net.WriteEntity( this );
		net.WriteInt( (int)WireMinutes, 16 );
		net.WriteInt( (int)WireSeconds, 16 );
		net.WriteBit( AutoStart );
		net.WriteBit( AutoStop );
		net.WriteBit( AutoClose );
		net.WriteBit( CountUp );
		net.WriteBit( GetNWBool( "Font", false ) );
		net.Send( ply );
	}

	// net.Receive("CAP.DestinyTimer", function(len, ply) ... end)
	static void DestinyTimerReceive( int len, Entity? ply )
	{
		var self = net.ReadEntity() as DestinyTimerEntity;
		if ( !IsValid( self ) ) return;
		if ( self!.GetWire( "Disable Use", 0.0 ) >= 1 ) return;
		var type = net.ReadInt( 4 );
		if ( type == 0 )
		{
			var t = net.ReadInt( 8 );
			if ( t == 0 )
			{
				self.WireMinutes = math.Clamp( net.ReadInt( 8 ), 0, 59 );
				self.WireReset = true;
			}
			else if ( t == 1 )
			{
				self.WireSeconds = math.Clamp( net.ReadInt( 8 ), 0, 59 );
				self.WireReset = true;
			}
			else if ( t == 2 )
			{
				self.AutoStart = util.tobool( net.ReadBit() );
			}
			else if ( t == 3 )
			{
				self.AutoStop = util.tobool( net.ReadBit() );
			}
			else if ( t == 4 )
			{
				self.AutoClose = util.tobool( net.ReadBit() );
			}
			else if ( t == 5 )
			{
				self.CountUp = util.tobool( net.ReadBit() );
				self.WireReset = true;
			}
			else if ( t == 6 )
			{
				self.SetNWBool( "Font", util.tobool( net.ReadBit() ) );
			}
		}
		else if ( type == 1 )
		{
			if ( self.AutoStop )
			{
				var gate = self.FindGate( null );
				if ( IsValid( gate ) && !( (StargateBase)gate! ).IsOpen )
				{
					ply!.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"destimer_error\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
					return;
				}
			}
			if ( self.WireCount == 0 && self.Count )
			{
				self.WireCount = 1;
				self.EmitSound( self.Sounds.Start, 500, math.random( 90, 110 ) );
				self.WirePause = false;
			}
		}
		else if ( type == 2 )
		{
			self.WireCount = 0;
			self.WirePause = true;
		}
		else if ( type == 3 )
		{
			self.WireReset = true;
		}
		else if ( type == 4 )
		{
			self.CloseGate( null );
		}
	}

	public Entity? FindGate( Entity? gt )
	{
		if ( IsValid( gt ) ) return gt;
		if ( IsValid( LockedGate ) ) return LockedGate;
		Entity? gate = null;
		double dist = 1024;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( v.IsStargate && v.GetClass() != "stargate_supergate" && ( !IsValid( v["LockedDTimer"] as Entity ) || v["LockedDTimer"] == (object)this ) )
			{
				var sg_dist = ( pos - v.GetPos() ).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gate = v;
				}
			}
		}
		return gate;
	}

	public void CloseGate( Entity? gt )
	{
		var gate = FindGate( gt );
		if ( IsValid( gate ) )
		{
			( (StargateBase)gate! ).AbortDialling();
		}
	}

	public override void Touch( Entity ent )
	{
		if ( !IsValid( LockedGate ) )
		{
			if ( ent.GetClass().Contains( "stargate" ) )
			{
				var gate = FindGate( null );
				if ( IsValid( gate ) && gate == ent && !IsValid( gate!["LockedDTimer"] as Entity ) )
				{
					LockedGate = gate;
					gate!["LockedDTimer"] = this;
					var ed = new EffectData();
					ed.SetEntity( this );
					util.Effect( "propspawn", ed, true, true );
				}
			}
		}
	}

	public override void OnRemove()
	{
		if ( IsValid( LockedGate ) )
		{
			LockedGate!["LockedDTimer"] = null;
		}
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "destiny_timer" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();

		var phys = ent.GetPhysicsObject();
		if ( Entity.IsValid( phys ) ) phys!.EnableMotion( false );

		return ent;
	}

	//-----------------------------------WIRE----------------------------------

	public override void TriggerInput( string variable, object? value )
	{
		var num = value is bool vb ? ( vb ? 1.0 : 0.0 ) : value is IConvertible ? Convert.ToDouble( value ) : 0.0; // the Lua reads the wire value as a number
		if ( variable == "Count" )
		{
			if ( WireCount == 0 && Count )
			{
				WireCount = num;
				EmitSound( Sounds.Start, 500, math.random( 90, 110 ) );
				WirePause = false;
			}
		}
		else if ( variable == "Pause" ) WirePause = util.tobool( value );
		else if ( variable == "Reset" ) WireReset = util.tobool( value );
		else if ( variable == "Minutes" ) WireMinutes = math.Clamp( num, 0, 59 );
		else if ( variable == "Seconds" ) WireSeconds = math.Clamp( num, 0, 59 );
		else if ( variable == "Auto Start" ) AutoStart = util.tobool( value );
		else if ( variable == "Auto Reset" ) AutoStop = util.tobool( value );
		else if ( variable == "Auto Close" ) AutoClose = util.tobool( value );
		else if ( variable == "Count Up" ) { CountUp = util.tobool( value ); WireReset = true; }
		else if ( variable == "Normal Font" ) SetNWBool( "Font", util.tobool( value ) );
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		var NextThink_ = CurTime() + 0.1;
		Entity? gate = null;

		if ( WireReset )
		{
			WireReset = false;
			WirePause = false;
			Count = true;
			WireCount = 0;

			SetWire( "End", 0 );

			if ( CountUp )
			{
				MiliSeconds = 9;
				Seconds = 0;
				Minutes = 0;
			}
			else
			{
				MiliSeconds = 0;
				Seconds = (int)WireSeconds;
				Minutes = (int)WireMinutes;
			}

			SetWire( "Seconds", Seconds );
			SetWire( "Minutes", Minutes );

			var time = Minutes * 60 + Seconds;
			SetNetworkedInt( "time", time );

			var maxtime = (int)( WireMinutes * 60 + WireSeconds );
			if ( CountUp )
			{
				SetNWInt( "maxtime", maxtime );
			}
			else
			{
				SetNWInt( "maxtime", 0 );
			}
		}
		else if ( Count && WireCount == 0 && AutoStart && !WirePause )
		{
			gate = FindGate( gate );
			if ( IsValid( gate ) && ( (StargateBase)gate! ).IsOpen )
			{
				WireCount = 1;
				EmitSound( Sounds.Start, 500, math.random( 90, 110 ) );
			}
		}

		if ( WireCount == 0 && Count )
		{
			if ( Minutes == 0 && Seconds == 0 && !CountUp )
			{
				Seconds = (int)WireSeconds;
				Minutes = (int)WireMinutes;

				SetWire( "Seconds", Seconds );
				SetWire( "Minutes", Minutes );

				var time = Minutes * 60 + Seconds;
				SetNWInt( "time", time );
			}
			/*elseif (self.Minutes == 60 and self.Seconds == 60 and self.CountUp) then
				self.Seconds = 0;
				self.Minutes = 0;

				self:SetWire("Seconds",self.Seconds);
				self:SetWire("Minutes",self.Minutes);

				local time = self.Minutes*60 + self.Seconds;
				self.Entity:SetNWInt("time",time)*/
		}

		if ( AutoStop )
		{
			gate = FindGate( gate );
			if ( IsValid( gate ) && !( (StargateBase)gate! ).IsOpen )
			{
				WireReset = true;
			}
		}

		if ( WireCount == 1 && Count && !WirePause )
		{
			MiliSeconds = MiliSeconds - 1;
			if ( MiliSeconds == -1 )
			{
				if ( CountUp )
				{
					Seconds = Seconds + 1;
				}
				else
				{
					Seconds = Seconds - 1;
				}

				// damn madman, this was your bug, wire gets -1 instead 59...
				if ( Seconds == 60 )
				{
					SetWire( "Seconds", 0 );
					SetWire( "Minutes", Minutes + 1 );
				}
				else if ( Seconds == -1 )
				{
					SetWire( "Seconds", 59 );
					SetWire( "Minutes", Minutes - 1 );
				}
				else
				{
					SetWire( "Seconds", Seconds );
					SetWire( "Minutes", Minutes );
				}

				var time = Minutes * 60 + Seconds;
				var maxtime = (int)( WireMinutes * 60 + WireSeconds );
				SetNWInt( "time", time );
				if ( CountUp )
				{
					SetNWInt( "maxtime", maxtime );
				}
				else
				{
					SetNWInt( "maxtime", 0 );
				}

				if ( Seconds == -1 || CountUp && ( Seconds == 60 || time >= maxtime ) )
				{
					if ( CountUp )
					{
						Minutes = Minutes + 1;
					}
					else
					{
						Minutes = Minutes - 1;
					}
					if ( Minutes == -1 || CountUp && ( Minutes == 60 || time >= maxtime ) )
					{
						Seconds = 0;
						Minutes = 0;
						MiliSeconds = 0;
						WireCount = 0;
						Count = false;

						SetWire( "End", 1 );
						SetWire( "Close Stargate", 1 );
						if ( AutoClose ) CloseGate( gate );

						if ( CountUp )
						{
							SetWire( "Seconds", WireSeconds );
							SetWire( "Minutes", WireMinutes );
							SetNWInt( "time", maxtime );
						}
						else
						{
							SetWire( "Seconds", 0 );
							SetWire( "Minutes", 0 );
							SetNWInt( "time", 0 );
						}

						timer.Simple( 0.1, () => { if ( IsValid( this ) ) SetWire( "Close Stargate", 0 ); } );
						EmitSound( Sounds.Stop, 500, math.random( 90, 110 ) );
					}
					else
					{
						if ( CountUp )
						{
							Seconds = 0;
						}
						else
						{
							Seconds = 59;
						}
						MiliSeconds = 9;
					}
				}
				else
				{
					MiliSeconds = 9;
				}
			}
		}

		NextThink( NextThink_ );
		return true;
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}
		// if WireAddon then dupeInfo.WireData = WireLib.BuildDupeInfo( self.Entity ) end  -- GAP: carried by the engine layer

		dupeInfo["Minutes"] = WireMinutes;
		dupeInfo["Seconds"] = WireSeconds;
		dupeInfo["AutoStart"] = AutoStart;
		dupeInfo["AutoStop"] = AutoStop;
		dupeInfo["AutoClose"] = AutoClose;
		dupeInfo["CountUp"] = CountUp;
		dupeInfo["Font"] = GetNWBool( "Font", false );

		if ( IsValid( LockedGate ) )
		{
			dupeInfo["LockedGate"] = LockedGate!.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "TimerDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "TimerDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["TimerDupeInfo"]!;
		var created = CreatedEntities as IDictionary<int, Entity>;

		// self.Entity = CreatedEntities[ dupeInfo.EntID ]  -- the entity is itself here
		// if(Ent.EntityMods and Ent.EntityMods.TimerDupeInfo.WireData) then WireLib.ApplyDupeInfo(...) end  -- GAP: carried by the engine layer

		WireMinutes = Convert.ToDouble( dupeInfo["Minutes"] ?? 0.0 );
		WireSeconds = Convert.ToDouble( dupeInfo["Seconds"] ?? 0.0 );
		AutoStart = (bool)( dupeInfo["AutoStart"] ?? false );
		AutoStop = (bool)( dupeInfo["AutoStop"] ?? false );
		AutoClose = (bool)( dupeInfo["AutoClose"] ?? false );
		CountUp = (bool)( dupeInfo["CountUp"] ?? false );
		SetNWBool( "Font", dupeInfo.TryGetValue( "Font", out var f ) && f is true );

		if ( dupeInfo.TryGetValue( "LockedGate", out var lg ) && lg is int lgi && created != null && created.TryGetValue( lgi, out var lge ) )
		{
			LockedGate = lge;
			lge["LockedDTimer"] = this;
		}

		WireReset = true;

		Owner = ply;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "destiny_timer", StarGate.CAP_GmodDuplicator, "Data" ) end

	/// <summary>The file body: scripted_ents.Register of "destiny_timer" (both halves), util.AddNetworkString and net.Receive of both sides.</summary>
	public static void Register( GmodWorld w )
	{
		util.AddNetworkString( "CAP.DestinyTimer" );
		net.Receive( "CAP.DestinyTimer", DestinyTimerReceive );
		list.Set( "CAP.Entity", "Destiny Timer", "destiny_timer" );
		w.Register( "destiny_timer", () => new DestinyTimerEntity(), SpawnFunction );
		w.Register( "destiny_timer#cl", () => new DestinyTimerCl() );
		DestinyTimerCl.Hooks();
	}
}
