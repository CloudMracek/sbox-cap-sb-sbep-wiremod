using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>lua/stargate/client/rt_mgr.lua.</summary>
public class RtMgrTests
{
	[Fact]
	public void TheManagerHandsOutAndTakesBackTargets()
	{
		var W = new Wire.WireWorld(); W.Game = new FakeWorld();
		GmodWorld.For( W ).Enter();
		Assert.Null( RT_Manager.GetRTManager( null ) );
		var m = RT_Manager.GetRTManager( "cap", 64, 32, 2 )!;
		var a = m.GetRT()!; var b = m.GetRT()!;
		Assert.Equal( "cap_RT_1", a.Name ); Assert.Equal( "cap_RT_2", b.Name );
		Assert.Equal( 64, a.W ); Assert.Equal( 32, a.H );
		Assert.Null( m.GetRT() ); // All render targets are in use!
		m.FreeRT( a );
		Assert.Same( a, m.GetRT() );
		m.FreeRT( null ); // false == nil does not match an uncreated slot
		Assert.Null( m.GetRT() );
	}
}
