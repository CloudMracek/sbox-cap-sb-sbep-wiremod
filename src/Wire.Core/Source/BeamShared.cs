namespace Wire.Source;

// beam_shared.cpp (Source SDK 2013, !CLIENT_DLL part): CInfoTarget. The beam itself (CBeam) is not translated.

/// <summary>Lightning target, just alias landmark</summary>
public class CInfoTarget : CPointEntity
{
	//info targets are like point entities except you can force them to spawn on the client
	public override void SpawnSrc()
	{
		base.SpawnSrc();

		if ( HasSpawnFlags( 0x01 ) )
		{
			// SetEFlags( EFL_FORCE_CHECK_TRANSMIT ); GAP: PVS transmit rules have no counterpart
		}
	}
}
