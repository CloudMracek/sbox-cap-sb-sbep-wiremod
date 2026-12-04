using Wire.Cap.GateExtras;
using Wire.Cap.Molecular;
using Wire.Entities;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

public class MolecularConstructionDeviceTests
{
	[Fact]
	public void CreatesAnEntityOnTheDeviceAndFinishesTheConstruction()
	{
		var w = new WireWorld();
		var gw = GateExtrasClasses.Register( w );
		gw.Enter();
		var m = (MolecularConstructionDeviceEntity)ents.Create( "molecular_construction_device" );
		m.SetPos( new Vec3( 0, 0, 0 ) );
		m.Spawn();
		Assert.True( m.Forw );
		m.StartCreate( "arthur_mantle", null );
		Assert.True( m.Create_ );
		Assert.NotNull( m.Ent );
		Assert.Equal( "arthur_mantle", m.Ent!.GetClass() );
		for ( var i = 0; i < 20000 && m.Create_; i++ ) { m.Think(); }
		Assert.False( m.Create_ );
	}
}
