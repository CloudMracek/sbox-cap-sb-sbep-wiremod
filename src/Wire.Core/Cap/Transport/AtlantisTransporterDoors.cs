namespace Wire.Cap.Transport;

using System;
using Wire.Gmod;
using Gmod = Wire.Gmod.Gmod;
using G = Wire.Gmod.GmodGlobals;

/// <summary>
/// lua/entities/atlantis_transporter_doors.lua. GAPS: StarGate.LifeSupportAndWire (no Resource Distribution), the client
/// SetRenderClipPlane / SetRenderClipPlaneEnabled (a render call the UI layer performs from the ClipStart / ClipStop umsg this class raises),
/// duplicator.RegisterEntityClass (the engine layer's), SetNotSolid is the shim's.
/// </summary>
public class AtlantisTransporterDoors : Entity
{
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public const string PrintName = "Atlantis Transporter Doors";
	public const string Author = "Madman07, Cartman300, AlexALX";
	public const string Category = "Stargate Carter Addon Pack";

	public const bool Spawnable = false;
	public const bool AdminSpawnable = false;

	// ENT.AutomaticFrameAdvance = true
	// ENT.Untouchable = true
	public AtlantisTransporterDoors()
	{
		AutomaticFrameAdvance = true;
		Untouchable = true;
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "atlantis_transporter_doors", () => new AtlantisTransporterDoors() );
	}

	// ---------------------------------- CLIENT ----------------------------------

	/// <summary>self.ClipEnabled (client): set by the ClipStart hook, cleared by ClipStop.</summary>
	public bool ClipEnabled;
	/// <summary>The plane SetRenderClipPlane(norm, norm:Dot(pos-norm)) was given last (the UI layer applies it).</summary>
	public (Vec3 Normal, double Distance)? RenderClipPlane;
	public bool RenderClipPlaneEnabled;

	// function ENT:Draw() -- if (self.ClipEnabled) then ... self:SetRenderClipPlane(norm, norm:Dot(self:GetPos()-norm)); end self:DrawModel()
	public override void Draw()
	{
		if ( ClipEnabled )
		{
			var norm = GetForward() * (-50);
			RenderClipPlane = (norm, norm.Dot( GetPos() - norm ));
		}
		// self:DrawModel() -- the engine renders the model
	}

	/// <summary>usermessage.Hook("StarGate.AtlantisTP.ClipStart", function(um) ... end).</summary>
	public static void ClipStartHook( Entity? e )
	{
		if ( !Gmod.IsValid( e ) || e is not AtlantisTransporterDoors d ) return;
		var norm = d.GetForward() * (-50);
		d.ClipEnabled = true;
		d.RenderClipPlaneEnabled = true;
		d.RenderClipPlane = (norm, norm.Dot( d.GetPos() - norm ));
	}

	/// <summary>usermessage.Hook("StarGate.AtlantisTP.ClipStop", function(um) ... end).</summary>
	public static void ClipStopHook( Entity? e )
	{
		if ( !Gmod.IsValid( e ) || e is not AtlantisTransporterDoors d ) return;
		d.ClipEnabled = false;
		d.RenderClipPlaneEnabled = false;
	}

	// ---------------------------------- SERVER ----------------------------------

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end

	public bool CanDoAnim;
	public double Delay;
	public bool Sound;
	public string OpenSound = "", CloseSound = "";
	public double PlaybackRate;
	public bool Shake;
	public AtlantisTransporter? BaseTP;
	public bool Open;

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Atlantis Doors" );
		SetModel( "models/Madman07/doors/atl_door2_part.mdl" );
		PhysicsInit( G.SOLID_VPHYSICS );
		SetMoveType( G.MOVETYPE_VPHYSICS );
		SetSolid( G.SOLID_VPHYSICS );
		CanDoAnim = true;
		Delay = 2.0;
		Sound = true;
		OpenSound = "door/atlantis_door_open.wav";
		CloseSound = "door/atlantis_door_close.wav";
		PlaybackRate = 1;
		Shake = false;
		BaseTP = BaseTP; // self.BaseTP = self.BaseTP or NULL
	}

	public override bool Think()
	{
		if ( !CanDoAnim ) // run often only if doors are busy
		{
			NextThink( Gmod.CurTime() );
			return true;
		}
		return false;
	}

	public Entity GetSelf() => this;

	public override void Toggle()
	{
		if ( CanDoAnim )
		{
			CanDoAnim = false;
			timer.Create( "Close" + EntIndex(), Delay, 1, () => // How long until we can do the anim again?
			{
				CanDoAnim = true;
			} );
			//if self.Shake then util.ScreenShake(self:GetPos(),2,6,4,400); end
			SetPlaybackRate( PlaybackRate );
			if ( Open )
			{
				timer.Create( "Close2" + EntIndex(), Delay, 1, () =>
				{
					if ( IsValid() )
					{
						Open = false;
						umsg.Start( "StarGate.AtlantisTP.ClipStop" );
						umsg.Entity( this );
						umsg.End();
					}
				} );
				if ( Gmod.IsValid( BaseTP ) )
				{
					BaseTP!.SetWire( "Doors Opened", 0 );
					BaseTP.ShouldClose = false;
				}
				SetNotSolid( false );
				ResetSequence( LookupSequence( "close" ) ); // play the sequence
				if ( Sound )
				{
					EmitSound( CloseSound, 100, Random.Shared.Next( 90, 111 ) );
				}
			}
			else
			{
				if ( Gmod.IsValid( BaseTP ) && BaseTP!.DoorsLocked ) return;
				Open = true;
				if ( Gmod.IsValid( BaseTP ) )
				{
					BaseTP!.SetWire( "Doors Opened", 1 );
				}
				umsg.Start( "StarGate.AtlantisTP.ClipStart" );
				umsg.Entity( this );
				umsg.End();
				SetNotSolid( true );
				ResetSequence( LookupSequence( "open" ) ); // play the sequence
				if ( Sound )
				{
					EmitSound( OpenSound, 100, Random.Shared.Next( 90, 111 ) );
				}
			}
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "atlantis_transporter_doors", StarGate.CAP_GmodDuplicator, "Data" ) end
	// GAP: the engine layer's duplicator copies the entity.
}
