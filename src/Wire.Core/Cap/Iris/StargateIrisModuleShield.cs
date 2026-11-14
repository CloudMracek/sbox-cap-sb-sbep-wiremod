using System;
using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Iris;

/// <summary>lua/entities/stargate_iris/modules/shield.lua</summary>
public sealed class IrisModuleShield : IrisAnim
{
	public IrisModuleShield( StargateIris e ) : base( e ) { }

	public override void Load()
	{
		self.Model = "models/zup/stargate/sga_shield.mdl";
		self.Sounds = new StargateIris.IrisSounds
		{
			Open = Sound( "stargate/iris_atlantis_open.mp3" ),
			Close = Sound( "stargate/iris_atlantis_close.mp3" ),
			Hit = Sound( "stargate/iris_atlantis_hit.mp3" ),
			Idle = Sound( "stargate/iris_atlantis_loop.wav" ),
			OpenEnergy = Sound( "stargate/iris_open_atlantis.mp3" ),
			Fail = Sound( "buttons/button19.wav" ),
		};
	}
	static string Sound( string p ) => GmodLib.Sound( p );

	//################# Init function - Do we need to do anything if we init? @aVoN
	public override void Init()
	{
		Entity.SetNoDraw( true );
		var e = ents.Create( "prop_dynamic_override" );
		e.SetModel( self.Model! );
		e.SetPos( Entity.GetPos() );
		e.SetAngles( Entity.GetAngles() );
		e.SetParent( Entity );
		e.DrawShadow( false );
		e.SetColor( GmodLib.Color( 255, 255, 255, 254 ) ); // Alpha need to be lowered a bit, so it's really translucent
		e.Spawn();
		e.Activate();
		e.SetDerive( Entity );
		self.Iris = e;
	}

	//################# Close the Shield (aka Activate) @aVoN
	public override void Close()
	{
		self.Iris!.SetNoDraw( false );
		var id = "ShieldSound." + Entity.EntIndex();
		Entity.EmitSound( self.Sounds.Close!, 90, math.random( 98, 103 ) );
		if ( self.IdleSound != null ) { self.IdleSound.Stop(); }
		self.IdleSound = GmodLib.CreateSound( Entity, self.Sounds.Idle! );
		var snd = self.IdleSound;
		var e = Entity;
		timer.Remove( id );
		timer.Create( id, 1.5, 1,
			() =>
			{
				if ( GmodLib.IsValid( e ) )
				{
					snd!.PlayEx( 90, math.random( 98, 103 ) );
				}
			}
		);
		self.SetBusy( 0.7 );
	}

	//################# Open the Shield (aka Deactivate) @aVoN
	public override void Open( bool energy = false )
	{
		self.Iris!.SetNoDraw( true );
		if ( energy )
		{
			Entity.EmitSound( self.Sounds.OpenEnergy!, 90, math.random( 98, 103 ) );
		}
		else
		{
			Entity.EmitSound( self.Sounds.Open!, 90, math.random( 98, 103 ) );
		}
		timer.Remove( "ShieldSound." + Entity.EntIndex() );
		if ( self.IdleSound != null )
		{
			self.IdleSound.FadeOut( 0.2 );
			self.IdleSound = null;
		}
		self.SetBusy( 0.7 );
	}

	//################# Iris got Hit - Do something @aVoN
	public override void Hit( Entity e, Vec3 pos, Vec3 velo )
	{
		Entity.EmitSound( self.Sounds.Hit!, 90, math.random( 98, 103 ) );
	}

	//################# Called, if you remove this thing @aVoN
	public override void Remove()
	{
		if ( self.IdleSound != null ) { self.IdleSound.Stop(); }
		foreach ( var v in self.Sounds.Values() )
		{
			Entity.StopSound( v );
		}
	}
}
