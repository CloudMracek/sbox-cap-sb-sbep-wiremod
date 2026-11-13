using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Rings;

/// <summary>lua/entities/ring_panel_goauld.lua (Goauld Panel, Copyright (C) 2010 Madman07). ENT.Base = "ring_panel", PrintName "Ring Panel (Goauld)".</summary>
public sealed class RingPanelGoauld : RingPanel
{
	// ENT.PrintName = "Ring Panel (Goauld)"; ENT.Author = "Madman07, Rafael De Jongh, Catdaemon, aVoN"
	// ENT.Category = "Stargate Carter Addon Pack: Gates and Rings"
	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public static readonly Dictionary<object, Vec3> ButtonPosTable = new()
	{
		[1] = new Vec3( 2.55, -3.3, 12.1 ),
		[2] = new Vec3( 2.55, 3.3, 12.1 ),
		[3] = new Vec3( 2.55, -3.3, 9.1 ),
		[4] = new Vec3( 2.55, 3.3, 9.1 ),
		[5] = new Vec3( 2.55, -3.3, 6.1 ),
		["DIAL"] = new Vec3( 2.55, 3.3, 6.1 ),
	};
	public override Dictionary<object, Vec3> ButtonPos => ButtonPosTable;

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	readonly string[] sounds = { Sound( "button/ring_button1.mp3" ), Sound( "button/ring_button2.mp3" ) };
	public override string[] Sounds => sounds;

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/Madman07/ring_panel/goauld_panel.mdl" );
		base.Initialize(); // self.BaseClass.Initialize(self);
	}

	// -----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		return SpawnPanel<RingPanelGoauld>( "ring_panel_goauld", ply, tr );
	}

	// -----------------------------------PRESS BUTTON----------------------------------

	public override void PressButton( object button, Entity ply )
	{

		CantDial = true;

		if ( button is "DIAL" )
		{

			if ( DialAdress.Count == 0 )
			{
				ply["RingDialEnt"] = this;
				DoCallback( 0, "" );
			}
			else
			{
				ply["RingDialEnt"] = this;
				DoCallback( 50, string.Concat( DialAdress ) );
			}

			DialAdress.Add( 6 );
			var str = string.Join( ",", DialAdress );
			SetNetworkedString( "ADDRESS", str );

			Fire( "skin", 6 );
			timer.Create( EntIndex() + "Skin", 0.5, 1, () =>
			{
				if ( IsValid( this ) )
				{
					Fire( "skin", 7 );
				}
			} );
			EmitSound( Sounds[0] );

			timer.Create( EntIndex() + "Dial", 2, 1, () =>
			{
				if ( IsValid( this ) )
				{
					DialAdress = new();
					CantDial = false;
					SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );
				}
			} );

			timer.Destroy( EntIndex() + "Counting" );

		}
		else
		{
			var btn = (int)button;

			if ( DialAdress.Contains( btn ) ) return;

			if ( DialAdress.Count == 0 )
			{
				timer.Create( EntIndex() + "Counting", 3, 1, () =>
				{
					if ( IsValid( this ) )
					{
						DialAdress = new();
						CantDial = false;
						SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );
					}
				} );
			}
			else
			{
				if ( timer.Exists( EntIndex() + "Counting" ) ) timer.Destroy( EntIndex() + "Counting" );
				timer.Create( EntIndex() + "Counting", 3, 1, () =>
				{
					if ( IsValid( this ) )
					{
						DialAdress = new();
						CantDial = false;
						SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );
					}
				} );
			}

			DialAdress.Add( btn );

			SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );

			Fire( "skin", btn );
			timer.Create( EntIndex() + "Skin", 0.5, 1, () =>
			{
				if ( IsValid( this ) )
				{
					Fire( "skin", 7 );
					CantDial = false;
				}
			} );
			EmitSound( Sounds[1] );

		}

	}

	// duplicator.RegisterEntityClass( "ring_panel_goauld", StarGate.CAP_GmodDuplicator, "Data" ): the duplicator of the engine layer

	// if CLIENT: ENT.Category / ENT.PrintName from SGLanguage; ENT.ButtonPos (the DIAL is [6]), ENT.Middle = Vector(2.55, 0, 12.1), ENT.ButtCount = 6
}
