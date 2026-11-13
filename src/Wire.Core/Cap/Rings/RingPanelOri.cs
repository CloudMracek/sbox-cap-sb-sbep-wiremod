using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Rings;

/// <summary>lua/entities/ring_panel_ori.lua (Ori Panel, Copyright (C) 2010 Madman07). ENT.Base = "ring_panel", PrintName "Ring Panel (Ori)".</summary>
public sealed class RingPanelOri : RingPanel
{
	// ENT.PrintName = "Ring Panel (Ori)"; ENT.Author = "Madman07, Rafael De Jongh, Catdaemon, aVoN"
	// ENT.Category = "Stargate Carter Addon Pack: Gates and Rings"
	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public static readonly Dictionary<object, Vec3> ButtonPosTable = new()
	{
		[1] = new Vec3( 1.40, -9.97, 3.31 ),
		[2] = new Vec3( 1.36, -8.98, 5.82 ),
		[3] = new Vec3( 1.38, -7.46, 7.76 ),
		[4] = new Vec3( 1.42, -5.17, 9.24 ),
		[5] = new Vec3( 1.46, -2.95, 10.12 ),
		["DIAL"] = new Vec3( 2.15, 0.09, 2.25 ),
	};
	public override Dictionary<object, Vec3> ButtonPos => ButtonPosTable;

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	readonly string[] sounds = { Sound( "button/ancient_button1.wav" ), Sound( "button/ancient_button2.wav" ) };
	public override string[] Sounds => sounds;

	public int SkinCountaa;

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/ZsDaniel/ori-ringpanel/panel.mdl" );
		base.Initialize(); // self.BaseClass.Initialize(self);
		SkinCountaa = 1;
	}

	// -----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		return SpawnPanel<RingPanelOri>( "ring_panel_ori", ply, tr );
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
				Fire( "skin", 6 );
			}
			else
			{
				ply["RingDialEnt"] = this;
				DoCallback( 50, string.Concat( DialAdress ) );
				Fire( "skin", 7 );
			}

			DialAdress.Add( 9 );
			var str = string.Join( ",", DialAdress );
			SetNetworkedString( "ADDRESS", str );

			timer.Create( EntIndex() + "Skin", 0.5, 1, () =>
			{
				if ( IsValid( this ) )
				{
					Fire( "skin", 8 );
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
					Fire( "skin", 8 );
					CantDial = false;
				}
			} );
			EmitSound( Sounds[1] );

		}

	}

	// duplicator.RegisterEntityClass( "ring_panel_ori", StarGate.CAP_GmodDuplicator, "Data" ): the duplicator of the engine layer

	// if CLIENT: ENT.Category / ENT.PrintName from SGLanguage; ENT.ButtonPos (the DIAL is [6]), ENT.Middle = Vector(2.15, 0.09, 2.25), ENT.ButtCount = 6
}
