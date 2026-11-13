using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Rings;

/// <summary>lua/entities/ring_panel_ancient.lua (Ancient Panel, Copyright (C) 2010 Madman07). ENT.Base = "ring_panel", PrintName "Ring Panel (Ancient)".</summary>
public sealed class RingPanelAncient : RingPanel
{
	// ENT.PrintName = "Ring Panel (Ancient)"; ENT.Author = "Madman07, Rafael De Jongh, Catdaemon, aVoN"
	// ENT.Category = "Stargate Carter Addon Pack: Gates and Rings"
	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public static readonly Dictionary<object, Vec3> ButtonPosTable = new()
	{
		[1] = new Vec3( 1.53, -1.5, 19.38 ),
		[2] = new Vec3( 1.53, 1.5, 19.38 ),
		[3] = new Vec3( 1.53, 0, 15.68 ),
		[4] = new Vec3( 1.53, -1.5, 11.98 ),
		[5] = new Vec3( 1.53, 1.5, 11.98 ),
		[6] = new Vec3( 1.53, -2.5, 4.57 ),
		[7] = new Vec3( 1.53, 0, 4.57 ),
		[8] = new Vec3( 1.53, 2.5, 4.57 ),
		["DIAL"] = new Vec3( 1.53, 0, 8.28 ),
	};
	public override Dictionary<object, Vec3> ButtonPos => ButtonPosTable;

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	readonly string[] sounds = { Sound( "button/ancient_button1.wav" ), Sound( "button/ancient_button2.wav" ) };
	/// <summary>ENT.Sounds: [1] is Sounds[0], [2] is Sounds[1].</summary>
	public override string[] Sounds => sounds;

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/Madman07/ring_panel/ancient_panel.mdl" );
		base.Initialize(); // self.BaseClass.Initialize(self);
	}

	// -----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		return SpawnPanel<RingPanelAncient>( "ring_panel_ancient", ply, tr );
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

			DialAdress.Add( 9 );
			var str = string.Join( ",", DialAdress );
			SetNetworkedString( "ADDRESS", str );

			Fire( "skin", 6 );
			timer.Create( EntIndex() + "Skin", 0.5, 1, () =>
			{
				if ( IsValid( this ) )
				{
					Fire( "skin", 10 );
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

			if ( btn > 5 ) btn = btn + 1;
			Fire( "skin", btn );
			timer.Create( EntIndex() + "Skin", 0.5, 1, () =>
			{
				if ( IsValid( this ) )
				{
					Fire( "skin", 10 );
					CantDial = false;
				}
			} );
			EmitSound( Sounds[1] );

		}

	}

	// duplicator.RegisterEntityClass( "ring_panel_ancient", StarGate.CAP_GmodDuplicator, "Data" ): the duplicator of the engine layer

	// if CLIENT: ENT.Category / ENT.PrintName from SGLanguage; ENT.ButtonPos (the DIAL is [9]), ENT.Middle = Vector(1.53, 0, 11.98), ENT.ButtCount = 9
	// (RingPanel.ButtonPosOf / Middle / ButtCount, read by sbox/Code/CapRingPanel.cs)
}
