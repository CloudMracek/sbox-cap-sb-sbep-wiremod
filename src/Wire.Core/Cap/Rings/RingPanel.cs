using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Rings;

/// <summary>What <c>ply.RingDialEnt</c> can be: a ring_panel or (ring caller, property menu) a ring_base. Both have ENT:DoCallback(range, address).</summary>
public interface IRingDialer
{
	void DoCallback( object? range, string address );
}

/// <summary>
/// lua/entities/ring_panel.lua (Ring Panel, Copyright (C) 2010 Madman07). ENT.Type = "anim", PrintName "Ring Control Panel", Author "Catdaemon",
/// Instructions "Touch once to a Ring Transporter Base to pair, USE to begin.", Category "Stargate", Spawnable false.
/// The three panels (ring_panel_ancient / goauld / ori) derive from it (ENT.Base = "ring_panel").
/// </summary>
public abstract class RingPanel : Entity, IRingDialer
{
	public bool IsRingPanel = true;

	/// <summary>ENT.ButtonPos of the panel class (the server table: buttons 1..N plus "DIAL").</summary>
	public abstract Dictionary<object, Vec3> ButtonPos { get; }
	/// <summary>ENT.Sounds[1], ENT.Sounds[2] (server).</summary>
	public abstract string[] Sounds { get; }
	public abstract void PressButton( object button, Entity ply );

	/// <summary>function ENT:GetAimingButton(p)</summary>
	public object? GetAimingButton( Entity p )
	{
		var e = this;
		var c = ButtonPos;
		var t = p.GetEyeTrace();
		var cv = WorldToLocal( t.HitPos );
		object? btn = null;
		double lastd = 5;
		foreach ( var k in c.Keys )
		{
			var da = ( cv - c[k] ).Length;
			if ( da < 1.5 )
			{
				if ( da < lastd )
				{
					lastd = da;
					btn = k;
				}
			}
		}
		return btn;
	}

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	// ---- self.* members ----
	public List<int> DialAdress = new();
	public bool CantDial;
	/// <summary>self.RingBase: the ring base the panel found (the panel itself until one is found).</summary>
	public Entity? RingBase;
	public double Range;
	public bool AllowMenu;

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{

		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetUseType( SIMPLE_USE );

		DialAdress = new();
		CantDial = false;

		RingBase = this;
		Range = 500;

		SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );

		AllowMenu = StarGateCfg.Get( "ring_panel", "menu", true );

	}

	// -----------------------------------THINK----------------------------------

	public override bool Think()
	{

		if ( IsValid( this ) && IsValid( RingBase ) && RingBase != this )
		{

			if ( timer.Exists( EntIndex() + "Dial" ) && RingBase!.Busy )
			{

				timer.Destroy( EntIndex() + "Dial" );
				timer.Create( EntIndex() + "Dial", 2, 1, () =>
				{
					if ( IsValid( this ) )
					{
						DialAdress = new();
						CantDial = false;
						SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );
					}
				} );

			}


		}

		NextThink( CurTime() + 1 );
		return true;
	}

	// -----------------------------------FIND RINGS----------------------------------

	public Entity? FindRing()
	{
		Entity? ring = null;
		var dist = Range;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "ring_base*" ) )
		{
			var ring_dist = ( pos - v.GetPos() ).Length;
			if ( dist >= ring_dist )
			{
				dist = ring_dist;
				ring = v;
			}
		}
		return ring;
	}

	// -----------------------------------USE---------------------------------

	public override void Use( Entity? ply )
	{

		if ( IsValid( ply ) && ply!.IsPlayer() )
		{

			var e = FindRing();
			if ( !IsValid( e ) ) return;
			RingBase = e;

			if ( CantDial || e!.Busy ) return;
			else
			{
				var button = GetAimingButton( ply );
				if ( button != null ) PressButton( button, ply );
				else if ( AllowMenu )
				{
					umsg.Start( "RingTransporterShowWindowCap", ply );
					umsg.End();
					ply["RingDialEnt"] = this;
				}
			}
		}

	}

	// -----------------------------------CATDAEMON STUFF----------------------------------

	/// <summary>function ENT:DoCallback(range, address); a numeric address is the string of it (if type(address) == "number" then address = tostring(address) end).</summary>
	public void DoCallback( object? range, string address )
	{

		if ( RingBase == this ) return; // well that was a bloody waste of time

		if ( !RingBase!.Busy )
		{
			var laserCode = StarGateCfg.Get( "ring", "code", "3571" );
			if ( double.TryParse( laserCode, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var code ) && code > 0 && laserCode == address )
			{
				var allowedsClasses = StarGateCfg.TrimExplode( StarGateCfg.Get( "ring", "class", "ancient" ), "," );
				for ( var i = 0; i < allowedsClasses.Length; i++ )
				{
					var current = allowedsClasses[i];
					if ( !( current == "ori" ) )
					{
						if ( "ring_base_" + allowedsClasses[i] == RingBase.GetClass() )
						{
							var ringBaseClass = "ring_base_" + allowedsClasses[i];
							var nearest_ring = ( (RingBase)RingBase ).FindNearest( "" );
							if ( nearest_ring == null ) return; // (nearest_ring == false)
							if ( nearest_ring.GetClass() == ringBaseClass )
							{
								nearest_ring.StartLaser();
								if ( timer.Exists( EntIndex() + "Dial" ) ) timer.Destroy( EntIndex() + "Dial" );
							}
							return;
						}
					}
				}
			}
			else
			{
				( (RingBase)RingBase ).SetRange = range;
				( (RingBase)RingBase ).Dial( address );
			}
		}

	}

	/// <summary>function RingsDiallingCallback(ply,cmd,args)</summary>
	public static void RingsDiallingCallback( Entity ply, string cmd, string[] args )
	{
		if ( ply["RingDialEnt"] is Entity dialEnt && dialEnt.IsValid() )
		{
			if ( args.Length > 0 )
			{
				( (IRingDialer)dialEnt ).DoCallback( 50, args[0] );
			}
			else
			{
				( (IRingDialer)dialEnt ).DoCallback( 0, "" );
			}
			dialEnt.EmitSound( Sound( "button/ring_button1.mp3" ) ); // "Dial Button" Sound @aVoN
			ply["RingDialEnt"] = null;
		}
	}

	/// <summary>The file level part of ring_panel.lua: concommand.Add("doringsdial"), duplicator.RegisterEntityModifier("RingPanelDupeInfo").</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		concommand.Add( "doringsdial", RingsDiallingCallback );
		duplicator.RegisterEntityModifier( "RingPanelDupeInfo", ( _, __, ___ ) => { } );
	}

	// -----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		if ( IsValid( this ) )
		{
			dupeInfo["EntityID"] = EntIndex();
		}
		duplicator.StoreEntityModifier( this, "RingPanelDupeInfo", dupeInfo );
	}

	public void PostEntityPaste( Entity? ply, Entity Ent, IDictionary<int, Entity>? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		var dupeInfo = Ent.EntityMods["RingPanelDupeInfo"] as Dictionary<string, object?>;

		// if dupeInfo.EntityID then self.Entity = CreatedEntities[ dupeInfo.EntityID ] end: the entity the table points to is the pasted copy,
		// which is this object (a scripted entity here has no separate "Entity" field to retarget)

		RingBase = this;

	}

	//######################## @Alex, aVoN -- snap gates to cap ramps
	public void CartersRampsRPanel( TraceRes t )
	{
		var e = t.Entity;
		if ( !IsValid( e ) ) return;
		var RampOffset = StarGate.RampOffsetRingP;
		var mdl = e!.GetModel().ToLowerInvariant();
		if ( RampOffset.TryGetValue( mdl, out var off ) )
		{
			if ( off.Ang is { } a )
			{
				SetAngles( e.GetAngles() + a );
			}
			else
			{
				SetAngles( e.GetAngles() );
			}
			SetPos( e.LocalToWorld( off.Pos ) );
			constraint.Weld( e, this, 0, 0, 0, true );
			// Is this needed?
			//e.CDSIgnore = true; -- Fixes Combat Damage System destroying Ramps - http://mantis.39051.vs.webtropia.com/view.php?id=45
			//return e;
		}
	}

	/// <summary>The SpawnFunction of the three panels: the angle of the aim turned around, 50 units off the surface.</summary>
	protected static T SpawnPanel<T>( string cls, Entity ply, TraceRes tr ) where T : RingPanel
	{
		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, ( ang.Y + 180 ) % 360, 0 );

		var ent = (T)ents.Create( cls );
		ent.SetPos( tr.HitPos + tr.HitNormal * 50 );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );
		ent.CartersRampsRPanel( tr );

		return ent;
	}

	// ---- if CLIENT: what the client side of ring_panel.lua and its variants knows (ENT.ButtonPos with the DIAL as the last number, ENT.Middle, ENT.ButtCount) ----
	// The Draw (the 3D2D labels, "DHD_font") and the vgui window "RingDestinationEntryCap" are the client's: sbox/Code/CapRingPanel.cs.

	/// <summary>The server table ENT.ButtonPos of a panel class (the plain ring_panel has none: the Goauld one stands in for it as before).</summary>
	public static IReadOnlyDictionary<string, Vec3> ButtonPosOf( string cls )
	{
		var t = cls switch
		{
			"ring_panel_ancient" => RingPanelAncient.ButtonPosTable,
			"ring_panel_ori" => RingPanelOri.ButtonPosTable,
			_ => RingPanelGoauld.ButtonPosTable,
		};
		return t.ToDictionary( kv => kv.Key.ToString()!, kv => kv.Value );
	}

	/// <summary>ENT.ButtCount of the client part (ancient 9, goauld 6, ori 6; ring_panel 6).</summary>
	public static int ButtCount( string cls ) => cls switch { "ring_panel_ancient" => 9, _ => 6 };

	/// <summary>ENT.Middle of the client part: the labels show when the aim is within 20 units of it.</summary>
	public static Vec3 Middle( string cls ) => cls switch
	{
		"ring_panel_ancient" => new Vec3( 1.53, 0, 11.98 ),
		"ring_panel_ori" => new Vec3( 2.15, 0.09, 2.25 ),
		_ => new Vec3( 2.55, 0, 12.1 ),
	};

	/// <summary>The skin that shows no button lit (the "Skin" timer's target: ancient 10, ori 8, goauld 7).</summary>
	public static int IdleSkin( string cls ) => cls switch { "ring_panel_ancient" => 10, "ring_panel_ori" => 8, _ => 7 };

	/// <summary>ENT:GetAimingButton on the client: the nearest button within 1.5 units of the local hit position, its key ("DIAL" for the dial); null for none.</summary>
	public static string? Aiming( string cls, Vec3 local )
	{
		string? btn = null;
		double lastd = 5;
		foreach ( var (k, v) in ButtonPosOf( cls ) )
		{
			var da = ( local - v ).Length;
			if ( da < 1.5 && da < lastd ) { lastd = da; btn = k; }
		}
		return btn;
	}
}
