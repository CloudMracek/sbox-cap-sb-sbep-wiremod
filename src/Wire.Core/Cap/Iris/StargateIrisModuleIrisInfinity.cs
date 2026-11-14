using System;
using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Iris;

/// <summary>lua/entities/stargate_iris/modules/iris_infinity.lua</summary>
public sealed class IrisModuleIrisInfinity : IrisAnim
{
	public IrisModuleIrisInfinity( StargateIris e ) : base( e ) { }

	public override void Load()
	{
		self.Model = "models/cos/stargate/iris.mdl";
		self.Sounds = new StargateIris.IrisSounds
		{
			Open = Sound( "stargate/iris_open.mp3" ),
			Close = Sound( "stargate/iris_close.mp3" ),
			Hit = Sound( "stargate/iris_hit.mp3" ),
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
		e.Spawn();
		e.Activate();
		e.SetDerive( Entity );
		self.Iris = e;
	}

	//################# Close the Iris @aVoN
	public override void Close()
	{
		self.Iris!.SetNoDraw( false );
		timer.Remove( "Iris.Open." + Entity.EntIndex() );
		self.Iris.Fire( "SetAnimation", "iris_close", 0.2 ); // Delay it to make it synced with the sound
		Entity.EmitSound( self.Sounds.Close!, 90, math.random( 98, 103 ) );
		self.SetBusy( 3.8 );
	}

	//################# Open the Iris @aVoN
	public override void Open( bool deactivate = false )
	{
		self.Iris!.Fire( "SetAnimation", "iris_open", 0 );
		Entity.EmitSound( self.Sounds.Open!, 90, math.random( 98, 103 ) );
		var id = "Iris.Open." + Entity.EntIndex();
		var iris = self.Iris;
		timer.Remove( id );
		timer.Create( "Iris.Open." + Entity.EntIndex(), 3.6, 1,
			() =>
			{
				if ( GmodLib.IsValid( iris ) ) { iris.SetNoDraw( true ); }
			}
		);
		self.SetBusy( 3.6 );
	}

	//################# Iris got Hit - Do something @aVoN
	public override void Hit( Entity e, Vec3 pos, Vec3 velo )
	{
		Entity.EmitSound( self.Sounds.Hit!, 90, math.random( 98, 103 ) );
	}

	//################# Called, if you remove this thing @aVoN
	public override void Remove()
	{
		foreach ( var v in self.Sounds.Values() )
		{
			Entity.StopSound( v );
		}
	}
}
