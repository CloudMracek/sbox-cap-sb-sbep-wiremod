using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_balloondeployer.lua, whole, in the order of the Lua file.

public class GmodWireBalloondeployer : BaseWireEntity
{
	// AddCSLuaFile()
	// ENT.Base = "base_wire_entity"
	public GmodWireBalloondeployer()
	{
		PrintName = "Wire Balloon Deployer";
		WireDebugName = "Balloon Deployer";
	}

	// if CLIENT then return end

	public double? Force;
	public double? Length;
	public object? Weld;
	public object? Popable;
	public double? BalloonType;
	public double? NextDeploy;
	public bool? Deployed;
	public Entity? Balloon;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		WireLib.CreateInputs( this, new[] { "Force", "Length", "Weld?", "Popable?", "BalloonType", "Deploy" } );
		WireLib.CreateOutputs( this, new[] { "Deployed", "BalloonEntity [ENTITY]" } );
	}

	public void Setup( object? force, object? length, object? weld, object? popable, object? balloontype )
	{
		Force = Lua.Truthy( force ) ? math.Clamp( Lua.ToNumber( force )!.Value, -1E34, 1E34 ) : 500;
		Length = Lua.Truthy( length ) ? Lua.ToNumber( length ) : 64;
		Weld = weld;
		Popable = popable;
		BalloonType = Lua.ToNumber( balloontype );
		WireLib.TriggerOutput( this, "Deployed", 0.0 );
	}

	// WireLib.AddInputAlias("Lenght", "Length") is run in Load (the alias belongs to the class, not to the instance)

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Deploy" )
		{
			if ( Lua.ToNumber( value ) != 0 )
			{
				if ( Deployed != true && (NextDeploy ?? 0) <= CurTime() )
				{
					DeployBalloon();
					NextDeploy = CurTime() + 0.5;
					Deployed = true;
				}

				WireLib.TriggerOutput( this, "Deployed", 1.0 );
			}
			else
			{
				if ( Deployed == true )
				{
					RetractBalloon();
					Deployed = false;
				}

				WireLib.TriggerOutput( this, "Deployed", 0.0 );
			}
		}
		else if ( iname == "Force" )
		{
			Force = math.Clamp( Lua.ToNumber( value )!.Value, -1E34, 1E34 );

			if ( IsValid( Balloon ) )
			{
				((GmodBalloon)Balloon!).SetForce( Force.Value );
			}
		}
		else if ( iname == "Length" )
		{
			Length = Lua.ToNumber( value );
		}
		else if ( iname == "Weld?" )
		{
			Weld = Lua.ToNumber( value ) != 0;
		}
		else if ( iname == "Popable?" )
		{
			Popable = Lua.ToNumber( value ) != 0;

			if ( IsValid( Balloon ) )
			{
				((GmodBalloon)Balloon!).Indestructible = !Lua.Truthy( Popable );
			}
		}
		else if ( iname == "BalloonType" )
		{
			BalloonType = Lua.ToNumber( value )!.Value + 1;
		}
	}

	static readonly string[] balloon_types = {
		"models/maxofs2d/balloon_classic.mdl",
		"models/balloons/balloon_classicheart.mdl",
		"models/balloons/balloon_dog.mdl",
		"models/balloons/balloon_star.mdl",
		"models/maxofs2d/balloon_gman.mdl",
		"models/maxofs2d/balloon_mossman.mdl"
	};

	/// <summary>balloon_types[i] for a Lua table index: nil unless i is a whole number in 1..6.</summary>
	static string? BalloonTypeAt( double? i )
	{
		if ( i is { } d && d == System.Math.Floor( d ) && d >= 1 && d <= balloon_types.Length ) return balloon_types[(int)d - 1];
		return null;
	}

	public void DeployBalloon()
	{
		var balloon = (GmodBalloon)ents.Create( "gmod_balloon" );

		var model = BalloonTypeAt( BalloonType ) ?? balloon_types[0];
		balloon.SetModel( model );
		balloon.Force = Force!.Value; // the engine body is made in Spawn, with the force the balloon has by then
		balloon.Spawn();

		var pos = GetPos() + GetUp() * 25;
		balloon.SetPos( pos );

		balloon.SetPlayer( GetPlayer() );
		balloon.SetColor( ColorRand() );
		balloon.SetForce( Force.Value );
		balloon.Indestructible = !Lua.Truthy( Popable );

		var hit_entity = (Entity)this;
		var hit_pos = LocalToWorld( new Vec3( 0, 0, OBBMaxs().Z ) );

		var trace = util.TraceLine( new Trace
		{
			start = hit_pos,
			endpos = pos,
			filter = new List<Entity> { balloon }
		} );

		if ( constraint.CanConstrain( trace.Entity, trace.PhysicsBone ) )
		{
			var phys = trace.Entity!.GetPhysicsObjectNum( (int)trace.PhysicsBone );

			if ( phys!.IsValid() )
			{
				hit_entity = trace.Entity;
				hit_pos = trace.HitPos;
			}
		}

		if ( Lua.Truthy( Weld ) )
		{
			var @const = constraint.Weld( balloon, hit_entity, 0, (int)trace.PhysicsBone, 0 );

			if ( @const != null )
			{
				balloon.DeleteOnRemove( @const );
			}
		}
		else
		{
			var (@const, rope) = constraint.Rope( balloon, hit_entity, 0, (int)trace.PhysicsBone, balloon.WorldToLocal( pos ), hit_entity.WorldToLocal( hit_pos ), 0, math.Clamp( Length!.Value, 0, 1024 ), 0, 1.5, "cable/rope" );

			if ( @const != null )
			{
				balloon.DeleteOnRemove( @const );
				if ( rope != null ) balloon.DeleteOnRemove( rope );
			}
		}

		DeleteOnRemove( balloon );
		Balloon = balloon;

		WireLib.TriggerOutput( this, "BalloonEntity", balloon );
	}

	public void RetractBalloon()
	{
		if ( Balloon!.IsValid() )
		{
			var effectdata = new EffectData();
			effectdata.SetOrigin( Balloon.GetPos() );

			var color = Balloon.GetColor();
			effectdata.SetStart( new Vec3( color.R, color.G, color.B ) );
			util.Effect( "balloon_pop", effectdata );

			Balloon.Remove();
		}
		else
		{
			Balloon = null;
		}
	}

	public override bool HasPrepareOverlayData => true;
	public override void PrepareOverlayData()
	{
		SetOverlayText( "Deployed = " + (Deployed == true ? "yes" : "no") );
	}

	// the fields of the entity table the tests and the tool read
	protected override object? TblMember( string key ) => key switch { "Force" => Force, "Length" => Length, "Weld" => Weld, "Popable" => Popable, "BalloonType" => BalloonType, "Deployed" => Deployed, "Balloon" => Balloon, _ => null };

	// ent:Setup by name (WireLib.MakeWireEnt)
	public override bool Has( string name ) => name is "Setup" or "DeployBalloon" or "RetractBalloon" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( A( args, 0 ), A( args, 1 ), A( args, 2 ), A( args, 3 ), A( args, 4 ) ); return null; }
		if ( name == "DeployBalloon" ) { DeployBalloon(); return null; }
		if ( name == "RetractBalloon" ) { RetractBalloon(); return null; }
		return base.Call( name, args );
	}
	static object? A( object?[] a, int i ) => i < a.Length ? a[i] : null;

	/// <summary>
	/// The file level after the ENT table: WireLib.AddInputAlias, duplicator.RegisterEntityClass("gmod_wire_balloondeployer", WireLib.MakeWireEnt,
	/// "Data", "Force", "Length", "Weld", "Popable", "BallonType") (sic: the Lua key is misspelt, so the balloon type is never saved by the
	/// duplicator) and scripted_ents.Alias("sent_deployableballoons", "gmod_wire_balloondeployer"). gmod_balloon is the engine's entity.
	/// </summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_balloon", () => new GmodBalloon() );
		GmodWorld.Current.Register( "gmod_wire_balloondeployer", () => new GmodWireBalloondeployer() );
		WireLib.AddInputAlias( "gmod_wire_balloondeployer", "Lenght", "Length" ); // the class form of AddInputAlias("Lenght", "Length"): there is no ENT table in Load
		duplicator.RegisterEntityClass( "gmod_wire_balloondeployer", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "Force", "Length", "Weld", "Popable", "BallonType" );
		scripted_ents.Alias( "sent_deployableballoons", "gmod_wire_balloondeployer" );
	}
}
