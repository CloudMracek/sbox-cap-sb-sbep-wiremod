using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Shield;

// lua/entities/shield_identifier.lua
// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
// ENT.Type = "anim"; ENT.Base = "base_anim"; ENT.PrintName = "Shield Identifier"; ENT.Purpose = "Pass throught a shield or not"
// ENT.Author = "Matspyder"; ENT.Contact = "mat.spyder@gmail.com"; ENT.Instructions= "Press E to use and set a frequency with the Wire Advanced"
// ENT.Category = "Stargate Carter Addon Pack: Others"; ENT.WireDebugName = "Shield Identifier"
// --list.Set("CAP.Entity", ENT.PrintName, ENT);
// ENT.Spawnable = false; ENT.AdminSpawnable = false
// if SERVER then
// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end  (GAP: see Register)
// AddCSLuaFile()

public class ShieldIdentifier : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public bool IsEnabled;
	/// <summary>self.Frequency: nil after SetFrequency above MaxFrequency (the MaxFrenquency typo of the Lua is kept).</summary>
	public double? Frequency;
	public double MaxFrequency;
	/// <summary>self.MaxFrenquency: never assigned in the Lua, always nil.</summary>
	public double? MaxFrenquency;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		//self.Entity:SetModel("models/props_lab/reciever01b.mdl")
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		IsEnabled = false;
		Frequency = 0;
		MaxFrequency = 1500;

		if ( WireAddon )
		{
			CreateWireInputs( "Activate", "Frequency", "Disable Use" );
			CreateWireOutputs( "Activated", "ActiveFrequency" );
		}
		ShowOutput( true );
	}

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		/*local PropLimit = GetConVar("CAP_shield_identifier_max"):GetInt()
		if(ply:GetCount("CAP_shield_identifier")+1 > PropLimit) then
			ply:SendLua("GAMEMODE:AddNotify(You have hit the limit of Shield Identifier, NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )");
			return
		end*/

		var ang = SourceMath.VectorAngles( ply.GetAimVector() );
		ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "shield_identifier" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos + Vector( 0, 0, 20 ) );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;
		ply.AddCount( "CAP_shield_identifier", ent );

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		return ent;
	}

	//-----------------------------------WIRE----------------------------------

	public override void TriggerInput( string variable, object? value )
	{
		if ( variable == "Activate" )
		{
			IsEnabled = util.tobool( value );
			SetWire( "Activated", IsEnabled );
		}
		else if ( variable == "Frequency" )
		{
			SetFrequency( math.tonumber( value ) );
		}
	}

	public bool Enabled()
	{
		return IsEnabled;
	}

	public void SetFrequency( double number )
	{
		double? value = number;
		if ( number < 0 ) value = 0;
		if ( number > MaxFrequency ) value = MaxFrenquency; // (sic) MaxFrenquency is nil
		Frequency = value;
		SetWire( "ActiveFrequency", value );
	}

	public double? GetFrequency()
	{
		return Frequency;
	}

	public override void Toggle()
	{
		if ( Enabled() )
		{
			IsEnabled = false;
			SetWire( "Activated", 0 );
		}
		else
		{
			IsEnabled = true;
			SetWire( "Activated", 1 );
		}
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		ShowOutput( true );
		NextThink( CurTime() + 0.25 );
		return true;
	}

	public void ShowOutput( bool active )
	{
		var add = "Off";
		double enabled = 0;
		if ( active )
		{
			add = "On";
			enabled = 1;
		}
		SetOverlayText( "Shield Identifier (" + add + ")" );
	}

	public new void SetOverlayText( string text )
	{
		SetNetworkedString( "GModOverlayText", text );
	}

	//-----------------------------------USE---------------------------------
	// util.AddNetworkString("shieldid_sendinfo")  (done in Register)

	public override void Use( Entity? ply )
	{
		/*if(self.IsEnabled) then
			self.IsEnabled = false;
			self:SetWire("Activated",0);
		else
			self.IsEnabled = true;
			self:SetWire("Activated",1);
		end*/
		if ( GetWire( "Disable Use", 0 ) > 0 ) return;
		net.Start( "shieldid_sendinfo" );
		net.WriteEntity( this );
		net.WriteUInt( Frequency!.Value, 12 ); // nil Frequency is an error in the Lua as well
		net.WriteBool( IsEnabled );
		net.Send( ply );
	}

	static void ReceiveNewInfos( int len, Entity? ply )
	{
		var ent = net.ReadEntity();
		if ( !IsValid( ent ) ) return;
		if ( util.tobool( net.ReadBit() ) )
		{
			( (ShieldIdentifier)ent! ).Toggle();
		}
		else
		{
			( (ShieldIdentifier)ent! ).SetFrequency( net.ReadUInt( 12 ) );
		}
	}

	/// <summary>The file body: scripted_ents.Register of "shield_identifier", util.AddNetworkString and net.Receive (server).</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "shield_identifier", () => new ShieldIdentifier(), ShieldIdentifier.SpawnFunction );
		w.Enter();
		util.AddNetworkString( "shieldid_sendinfo" );
		net.Receive( "shieldid_sendinfo", ReceiveNewInfos );
	}

	// ---- if CLIENT then ----
	// GAP: the Derma menu (vgui DFrame 330x90 "gui/cap_logo" image, SGLanguage "shieldid_title" label, DNumSlider 0..1500 "shieldid_frequency"
	// with tooltip "stool_stargate_shield_ident_text", DButton "shieldid_save" at (180,60) and the on/off DButton "shieldid_on"/"shieldid_off"
	// with icon16/lightbulb[_off].png at (30,60)) is the engine layer's UI. It subscribes to <see cref="OnMenu"/>; its buttons call
	// <see cref="SaveFrequency"/> and <see cref="ToggleActiveClick"/>, which are the Lua DoClick bodies.

	/// <summary>(ent, frequency, active): what shieldid_menuhook read from the net message; the engine layer opens the menu.</summary>
	public static event Action<Entity, int, bool>? OnMenu;

	/// <summary>net.Receive("shieldid_sendinfo", shieldid_menuhook) on the client.</summary>
	public static void shieldid_menuhook( int len, Entity? ply )
	{
		var ent = net.ReadEntity();
		if ( !IsValid( ent ) ) return;
		var SIfrequency = net.ReadUInt( 12 );
		var active = util.tobool( net.ReadBit() );
		OnMenu?.Invoke( ent!, SIfrequency, active );
	}

	/// <summary>saveFrequency(): the "save" button (frequency:GetValue() is the slider value).</summary>
	public static void SaveFrequency( Entity ent, double sliderValue )
	{
		net.Start( "shieldid_sendinfo" );
		net.WriteEntity( ent );
		net.WriteBit( false );
		net.WriteUInt( math.Round( sliderValue ), 12 );
		net.SendToServer();
	}

	/// <summary>ToggleActive.DoClick: returns the new state of "active" (the button then swaps its icon and text).</summary>
	public static bool ToggleActiveClick( Entity ent, bool active )
	{
		net.Start( "shieldid_sendinfo" );
		net.WriteEntity( ent );
		net.WriteBit( true );
		net.SendToServer();
		active = !active;
		return active;
	}
}
