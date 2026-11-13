using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>core/remote.lua: the "remote" event, passing a table (not copied) to other chips.</summary>
public static class RemoteLib
{
	public static void Register( E2Registry r )
	{
		r.RegisterEvent( "remote", new[] { ("Sender", "e"), ("Player", "e"), ("Payload", "t") } );

		r.SetCost( 100 );
		r.Def( "void entity:sendRemoteEvent(table payload)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( Game( s ).NodeOf( e! ) is not E2Chip chip || chip.ClassName != "gmod_wire_expression2" )
				return s.Throw<object?>( "Expected an E2 chip, got Entity", null );
			chip.ExecuteEvent( "remote", new object?[] { Ref( s, ChipEntity( s ) ), Ref( s, Player( s ) ), a[1] } );
			return null;
		} );

		r.SetCost( 200 );
		r.Def( "void broadcastRemoteEvent(table payload)", ( s, a, t ) =>
		{
			TriggerEvent( World( s ), "remote", new object?[] { Ref( s, ChipEntity( s ) ), Ref( s, Player( s ) ), a[0] }, s.Entity as E2Chip );
			return null;
		} );
	}
}
