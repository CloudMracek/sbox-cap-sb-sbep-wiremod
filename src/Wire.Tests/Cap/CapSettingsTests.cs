using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Settings;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The server half of stargate/shared/cap_settings.lua: _sg_convars, _sg_config, the backups of stargate/cfg.</summary>
public class CapSettingsTests
{
	static (GmodWorld gw, Entity ply, List<(string name, object?[] args)> sent) Server( bool admin = true )
	{
		var w = new WireWorld();
		w.Game = new FakeWorld(); w.TickInterval = 0.05;
		var gw = GmodWorld.For( w );
		gw.Enter();
		var fp = new FakePlayer( 1, "ply" ) { Pos = new Vec3( 0, 0, 0 ), HealthValue = 100, Admin = admin };
		( (FakeWorld)w.Game ).Players.Add( fp ); ( (FakeWorld)w.Game ).All.Add( fp );
		var ply = gw.Wrap( fp );
		var sent = new List<(string, object?[])>();
		gw.OnNet += ( n, _, a ) => sent.Add( (n, a.ToArray()) );
		CapSettings.Load( gw );
		return (gw, ply, sent);
	}

	[Fact]
	public void Convars_get_sends_every_limit_with_value_and_default()
	{
		var (gw, ply, sent) = Server();
		gw.ReceiveNet( "_sg_convars", ply, true );
		var m = sent.Single( s => s.name == "_sg_convars" ).args;
		Assert.Equal( 0, m[0] );
		var count = (int)m[1]!;
		Assert.Equal( StarGate.CAP_Convars.Keys.Union( StarGate.CAP_SGConvars.Keys ).Count() + 1, count ); // + stargate_has_rd; both tables are static, other tests fill CAP_SGConvars
		Assert.Equal( 29, StarGate.CAP_Convars.Count );
		Assert.Equal( 2 + count * 3, m.Length );
		var idx = System.Array.IndexOf( m, "CAP_ioncannon_max" );
		Assert.True( idx > 1 );
		Assert.Equal( 6, m[idx + 2] ); // default
	}

	[Fact]
	public void Convars_from_a_non_admin_are_ignored()
	{
		var (gw, ply, sent) = Server( false );
		gw.ReceiveNet( "_sg_convars", ply, true );
		Assert.Empty( sent );
	}

	[Fact]
	public void Config_write_of_groups_rotates_the_backup_and_writes_the_file()
	{
		var (gw, ply, sent) = Server();
		for ( var round = 1; round <= 2; round++ )
		{
			gw.ReceiveNet( "_sg_config", ply, 1, "g", 1, "k", 2, "v" + round );
			gw.ReceiveNet( "_sg_config", ply, 6 );
		}
		var txt = gmfile.Read( "stargate/cfg/custom_groups.txt", "DATA" )!;
		Assert.Contains( "[g]\r\nk = v2\r\n", txt );
		Assert.Contains( "k = v1", gmfile.Read( "stargate/cfg/backup/custom_groups1.txt", "DATA" ) );
		Assert.True( gmfile.IsDir( "stargate/cfg/backup", "DATA" ) );
	}

	[Fact]
	public void Backup_list_view_and_delete_only_touch_backup_names()
	{
		var (gw, ply, sent) = Server();
		gmfile.Write( "stargate/cfg/backup/custom_config1.txt", "# x" );
		gmfile.Write( "stargate/cfg/backup/evil.txt", "no" );
		gw.ReceiveNet( "_sg_config", ply, 11, 2, "custom_config1.txt" );
		var view = sent.Last( s => s.name == "_sg_config" ).args;
		Assert.Equal( new object?[] { 5, 1, "# x" }, view );
		sent.Clear();
		gw.ReceiveNet( "_sg_config", ply, 11, 2, "evil.txt" );
		Assert.Empty( sent );
		gw.ReceiveNet( "_sg_config", ply, 11, 1, new Dictionary<string, object?> { ["custom_config1.txt"] = true, ["evil.txt"] = true } );
		Assert.False( gmfile.Exists( "stargate/cfg/backup/custom_config1.txt", "DATA" ) );
		Assert.True( gmfile.Exists( "stargate/cfg/backup/evil.txt", "DATA" ) );
	}

	[Fact]
	public void Convars_file_is_written_from_the_categories_and_deleted_when_empty()
	{
		var (gw, ply, _) = Server();
		gw.ReceiveNet( "_sg_config", ply, 9, 1, "cap_convars", 1, "CAP_ioncannon_max", 9.0 );
		Assert.Contains( "[cap_convars]\r\nCAP_ioncannon_max = 9\r\n", gmfile.Read( "stargate/cfg/convars.txt", "DATA" ) );
		gw.ReceiveNet( "_sg_config", ply, 10 );
		Assert.False( gmfile.Exists( "stargate/cfg/convars.txt", "DATA" ) );
	}
}
