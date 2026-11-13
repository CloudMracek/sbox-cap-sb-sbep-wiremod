using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>gmod_wire_button</summary>
public class WireButton : WireDevice
{
	public override string ClassName => "gmod_wire_button";
	public override string PrintName => "Wire Button";
	public override string WireDebugName => "Button";
	public override bool WantsThink => true;

	public bool Toggle, OutputEntID;
	public double ValueOff, ValueOn, Value;
	public string Description = "";
	public bool EntityOut;
	/// <summary>The networked "On" bool.</summary>
	public bool On { get; private set; }
	public IGamePlayer? EntToOutput;
	public IGamePlayer? PrevUser;
	public bool PodPress;

	public WireButton( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Out" } );
		WireLib.CreateInputs( this, new[] { "Set" } );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Set" && Toggle )
		{
			Switch( (double)value != 0 );
			PrevUser = null;
			PodPress = false;
		}
	}

	public override void Use( IGamePlayer? ply, IGameEntity? caller )
	{
		if ( ply == null || !ply.IsPlayer() ) return;
		if ( PrevUser is { IsValid: true } ) return;
		if ( OutputEntID ) EntToOutput = ply;
		if ( On )
		{
			if ( Toggle ) Switch( false );
			return;
		}
		if ( caller is { IsValid: true } && caller.ClassName == "gmod_wire_pod" ) PodPress = true;
		Switch( true );
		PrevUser = ply;
	}

	public override bool Think()
	{
		if ( !On ) return false;
		if ( PrevUser is not { IsValid: true }
			|| (!PodPress && !PrevUser.KeyDown( 32 )) // IN_USE
			|| (PodPress && !PrevUser.KeyDown( 1 )) ) // IN_ATTACK
		{
			if ( !Toggle ) Switch( false );
			PrevUser = null;
			PodPress = false;
		}
		NextThink( World.CurTime + 0.05 );
		return true;
	}

	public void Setup( bool toggle, double valueOff, double valueOn, string description, bool entityOut )
	{
		Toggle = toggle;
		ValueOff = valueOff;
		ValueOn = valueOn;
		Description = description;
		EntityOut = entityOut;
		if ( entityOut )
		{
			WireLib.AdjustOutputs( this, new[]
			{
				"Out (The button's main output) [NORMAL]",
				"EntID (The entity ID of the player who pressed the button) [NORMAL]",
				"Entity (The player who pressed the button) [ENTITY]",
			} );
			Out( "EntID", 0.0 );
			Out( "Entity", WireEntityRef.Null );
			OutputEntID = true;
		}
		else
		{
			WireLib.AdjustOutputs( this, new[] { "Out" } );
			OutputEntID = false;
		}
		WireLib.AdjustInputs( this, toggle ? new[] { "Set" } : Array.Empty<string>() );
		Switch( On );
	}

	public bool Switch( bool on )
	{
		if ( !IsValid ) return false;
		On = on;
		if ( on )
		{
			ShowOutput( ValueOn );
			Value = ValueOn;
		}
		else
		{
			ShowOutput( ValueOff );
			Value = ValueOff;
			if ( OutputEntID ) EntToOutput = null;
		}
		Out( "Out", Value );
		if ( OutputEntID )
		{
			Out( "EntID", (double)(EntToOutput?.EntIndex ?? 0) );
			Out( "Entity", WireEntityRef.Of( EntToOutput ) );
		}
		return true;
	}

	void ShowOutput( double value ) => SetOverlayText( "(" + T( ValueOff ) + " - " + T( ValueOn ) + ") = " + T( value ) );

	public override Dictionary<string, object> Settings => new()
	{
		["toggle"] = Toggle, ["value_off"] = ValueOff, ["value_on"] = ValueOn, ["description"] = Description, ["entityout"] = EntityOut,
	};
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "toggle", false ), Num( s, "value_off", 0 ), Num( s, "value_on", 1 ), Str( s, "description", "" ), Flag( s, "entityout", false ) );
}

/// <summary>gmod_wire_dynamic_button: a button whose model material and colour follow its state.</summary>
public class WireDynamicButton : WireDevice
{
	public override string ClassName => "gmod_wire_dynamic_button";
	public override string PrintName => "Wire Dynamic Button";
	public override string WireDebugName => "Dynamic Button";
	public override bool WantsThink => true;

	public bool Toggle, OutputEntID, EntityOut;
	public double ValueOff, ValueOn, Value;
	public string Description = "", MaterialOn = "", MaterialOff = "";
	public double OnR, OnG, OnB, OffR, OffG, OffB;
	public bool On { get; private set; }
	public IGamePlayer? EntToOutput, PrevUser;
	public bool PodPress;
	/// <summary>SetMaterial / SetColor results of the last Setup / Switch (the host applies them to the model).</summary>
	public string Material { get; private set; } = "";
	public WireColor Color { get; private set; } = new( 255, 255, 255 );

	public WireDynamicButton( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Out" } );
		WireLib.CreateInputs( this, new[] { "Set" } );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Set" && Toggle )
		{
			Switch( (double)value != 0 );
			PrevUser = null;
			PodPress = false;
		}
	}

	public override void Use( IGamePlayer? ply, IGameEntity? caller )
	{
		if ( ply == null || !ply.IsPlayer() ) return;
		if ( PrevUser is { IsValid: true } ) return;
		if ( OutputEntID ) EntToOutput = ply;
		if ( On )
		{
			if ( Toggle ) Switch( false );
			return;
		}
		if ( caller is { IsValid: true } && caller.ClassName == "gmod_wire_pod" ) PodPress = true;
		Switch( true );
		PrevUser = ply;
	}

	public override bool Think()
	{
		if ( !On ) return false;
		if ( PrevUser is not { IsValid: true } || (!PodPress && !PrevUser.KeyDown( 32 )) || (PodPress && !PrevUser.KeyDown( 1 )) )
		{
			if ( !Toggle ) Switch( false );
			PrevUser = null;
			PodPress = false;
		}
		NextThink( World.CurTime + 0.05 );
		return true;
	}

	public void Setup( bool toggle, double valueOn, double valueOff, string description, bool entityOut, string materialOn, string materialOff,
		double onR, double onG, double onB, double offR, double offG, double offB )
	{
		Toggle = toggle; ValueOff = valueOff; ValueOn = valueOn; Value = valueOff; EntityOut = entityOut;
		Description = description; MaterialOn = materialOn; MaterialOff = materialOff;
		On = false;
		OnR = onR; OnG = onG; OnB = onB; OffR = offR; OffG = offG; OffB = offB;
		ShowOutput( ValueOff );
		Out( "Out", ValueOff );
		Material = MaterialOff;
		Color = new WireColor( OffR, OffG, OffB, 255 );
		if ( entityOut )
		{
			WireLib.AdjustOutputs( this, new[]
			{
				"Out (The button's main output) [NORMAL]",
				"EntID (The entity ID of the player who pressed the button) [NORMAL]",
				"Entity (The player who pressed the button) [ENTITY]",
			} );
			Out( "EntID", 0.0 );
			Out( "Entity", WireEntityRef.Null );
			OutputEntID = true;
		}
		else
		{
			WireLib.AdjustOutputs( this, new[] { "Out" } );
			OutputEntID = false;
		}
		WireLib.AdjustInputs( this, toggle ? new[] { "Set" } : Array.Empty<string>() );
	}

	public bool Switch( bool on )
	{
		if ( !IsValid ) return false;
		On = on;
		if ( on )
		{
			ShowOutput( ValueOn );
			Value = ValueOn;
			if ( MaterialOn != "" ) Material = MaterialOn;
			Color = new WireColor( OnR, OnG, OnB, 255 );
		}
		else
		{
			ShowOutput( ValueOff );
			Value = ValueOff;
			if ( MaterialOff != "" ) Material = MaterialOff;
			Color = new WireColor( OffR, OffG, OffB, 255 );
			if ( OutputEntID ) EntToOutput = null;
		}
		Out( "Out", Value );
		if ( OutputEntID )
		{
			Out( "EntID", (double)(EntToOutput?.EntIndex ?? 0) );
			Out( "Entity", WireEntityRef.Of( EntToOutput ) );
		}
		return true;
	}

	void ShowOutput( double value ) => SetOverlayText( "(" + T( ValueOff ) + " - " + T( ValueOn ) + ") = " + T( value ) );

	public override Dictionary<string, object> Settings => new()
	{
		["toggle"] = Toggle, ["value_on"] = ValueOn, ["value_off"] = ValueOff, ["description"] = Description, ["entityout"] = EntityOut,
		["material_on"] = MaterialOn, ["material_off"] = MaterialOff,
		["on_r"] = OnR, ["on_g"] = OnG, ["on_b"] = OnB, ["off_r"] = OffR, ["off_g"] = OffG, ["off_b"] = OffB,
	};
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "toggle", false ), Num( s, "value_on", 1 ), Num( s, "value_off", 0 ), Str( s, "description", "" ), Flag( s, "entityout", false ),
			Str( s, "material_on", "" ), Str( s, "material_off", "" ),
			Num( s, "on_r", 0 ), Num( s, "on_g", 255 ), Num( s, "on_b", 0 ), Num( s, "off_r", 255 ), Num( s, "off_g", 0 ), Num( s, "off_b", 0 ) );
}
