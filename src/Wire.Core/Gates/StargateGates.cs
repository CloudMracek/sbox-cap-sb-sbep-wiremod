using System.Collections.Generic;
using static Wire.Gates.G;
using static Wire.Gates.Ents;

namespace Wire.Gates;

/// <summary>
/// Carter Addon Pack lua/wire/gates/stargate.lua (category "StarGate"). Every gate reads a WIRELINK input and resolves it
/// to the stargate-family entity through <see cref="IGameWorld.CapDeviceOf"/>; the setters act when Set > 0 and the setters of
/// rings and Atlantis transporters also need CAP_CanModify for the gate's owner. The Energy / Distance / Address list gates
/// keep their last result on the entity (Ent.LastGet*). SetName passes the undefined global Group, so it clears the name.
/// TransferResource's Out is typed STRING upstream, so the transferred amount is its tostring.
/// </summary>
static class StargateGates
{
	const int Gate = 0, Rings = 1, Atl = 2;

	static double B( bool b ) => b ? 1.0 : 0.0;

	static string Cell( string[] row, int i ) => i < row.Length ? row[i] : "";

	static ICapDevice? Dev( WireGate gate, object? v, int kind )
	{
		var e = E( gate, v );
		if ( !Valid( e ) ) return null;
		var d = Game( gate ).CapDeviceOf( e! );
		if ( d == null ) return null;
		return (kind switch { Gate => d.IsStargate, Rings => d.IsRings, _ => d.IsAtlTP }) ? d : null;
	}

	public static void Register( GateGroup g )
	{
		g.Category( "StarGate" );

		g.Add( new GateAction
		{
			Key = "GetAddress", Name = "Get stargate address",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "STRING" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? "" : d.GateAddress;
			},
			Label = ( o, a ) => Fmt( "Address = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetAddress", Name = "Set stargate address",
			Inputs = new[] { "Ent", "Address", "Set" }, InputTypes = new[] { "WIRELINK", "STRING", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return null;
				if ( (double)a[2] > 0 ) {
					d.GateAddress = (string)a[1];
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetGroup", Name = "Get stargate group",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "STRING" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? "" : d.GateGroup;
			},
			Label = ( o, a ) => Fmt( "Group = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetGroup", Name = "Set stargate group",
			Inputs = new[] { "Ent", "Group", "Set" }, InputTypes = new[] { "WIRELINK", "STRING", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return null;
				if ( (double)a[2] > 0 ) {
					d.GateGroup = (string)a[1];
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetName", Name = "Get stargate name",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "STRING" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? "" : d.GateName;
			},
			Label = ( o, a ) => Fmt( "Name = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetName", Name = "Set stargate name",
			Inputs = new[] { "Ent", "Name", "Set" }, InputTypes = new[] { "WIRELINK", "STRING", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return null;
				if ( (double)a[2] > 0 ) {
					d.GateName = null; // upstream passes the undefined global Group
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetPrivate", Name = "Get stargate private",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : B( d.Private );
			},
			Label = ( o, a ) => Fmt( "Private = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetPrivate", Name = "Set stargate private",
			Inputs = new[] { "Ent", "Private", "Set" }, InputTypes = new[] { "WIRELINK", "NORMAL", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return null;
				if ( (double)a[2] > 0 ) {
					d.Private = (double)a[1] != 0;
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetLocale", Name = "Get stargate local",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : B( d.Locale );
			},
			Label = ( o, a ) => Fmt( "Locale = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetLocale", Name = "Set stargate local",
			Inputs = new[] { "Ent", "Locale", "Set" }, InputTypes = new[] { "WIRELINK", "NORMAL", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return null;
				if ( (double)a[2] > 0 ) {
					d.Locale = (double)a[1] != 0;
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetBlocked", Name = "Get stargate blocked",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : B( d.Blocked );
			},
			Label = ( o, a ) => Fmt( "Blocked = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetBlocked", Name = "Set stargate blocked",
			Inputs = new[] { "Ent", "Blocked", "Set" }, InputTypes = new[] { "WIRELINK", "NORMAL", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return null;
				if ( (double)a[2] > 0 ) {
					d.Blocked = (double)a[1] != 0;
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetGalaxy", Name = "Get stargate galaxy",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : B( d.Galaxy );
			},
			Label = ( o, a ) => Fmt( "Galaxy = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetGalaxy", Name = "Set stargate galaxy",
			Inputs = new[] { "Ent", "Galaxy", "Set" }, InputTypes = new[] { "WIRELINK", "NORMAL", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return null;
				if ( (double)a[2] > 0 ) {
					d.Galaxy = (double)a[1] != 0;
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "IsOverload", Name = "Get stargate overload status",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : CapLogic.Overload( d );
			},
			Label = ( o, a ) => Fmt( "Overload = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "OverloadPerc", Name = "Get stargate overload percent status",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : CapLogic.OverloadPerc( d );
			},
			Label = ( o, a ) => Fmt( "Overload percent = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "OverloadTime", Name = "Get stargate time to overload",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : CapLogic.OverloadTime( d );
			},
			Label = ( o, a ) => Fmt( "Overload time = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "IsAsuranBeam", Name = "Get stargate asuran gate weapon status",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : B( d.AsuranBeamFiring );
			},
			Label = ( o, a ) => Fmt( "Asuran Beam = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "GetEnergyFromAddress", Name = "Get energy from address",
			Inputs = new[] { "Ent", "Address", "Refresh" }, InputTypes = new[] { "WIRELINK", "STRING", "NORMAL" }, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return 0.0;
				var cache = CapLogic.Scratch( d );
				if ( (double)a[2] > 0 ) return cache["LastGetEnergy"] = d.WireGetEnergy( Lua.Sub( Lua.Upper( (string)a[1] ), 1, 9 ) );
				return cache.TryGetValue( "LastGetEnergy", out var last ) && last != null ? last : 0.0;
			},
			Label = ( o, a ) => Fmt( "Energy = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "GetDistanceFromAddress", Name = "Get distance from address",
			Inputs = new[] { "Ent", "Address", "Refresh" }, InputTypes = new[] { "WIRELINK", "STRING", "NORMAL" }, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return 0.0;
				var cache = CapLogic.Scratch( d );
				if ( (double)a[2] > 0 ) return cache["LastGetDistance"] = d.WireGetEnergy( Lua.Sub( Lua.Upper( (string)a[1] ), 1, 9 ), true );
				return cache.TryGetValue( "LastGetDistance", out var last ) && last != null ? last : 0.0;
			},
			Label = ( o, a ) => Fmt( "Distance = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "AddressList", Name = "Get address list",
			Inputs = new[] { "Ent", "Refresh" }, InputTypes = new[] { "WIRELINK", "NORMAL" }, OutputTypes = new[] { "ARRAY" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return new List<object>();
				var cache = CapLogic.Scratch( d );
				if ( (double)a[1] > 0 )
				{
					var list = new List<object>();
					foreach ( var v in d.WireGetAddresses() ) list.Add( Cell( v, 2 ) + " " + Cell( v, 0 ) + " " + Cell( v, 1 ) );
					cache["LastGetAddresses"] = list;
					return list;
				}
				return cache.TryGetValue( "LastGetAddresses", out var last ) && last != null ? last : new List<object>();
			},
			Label = ( o, a ) => Fmt( "Addresses: %d", (double)((List<object>)o).Count ),
		} );

		g.Add( new GateAction
		{
			Key = "GetIrisActive", Name = "Get stargate iris active",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : B( d.IrisActive );
			},
			Label = ( o, a ) => Fmt( "Iris Activated = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "GetRingAddress", Name = "Get ring address",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "STRING" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Rings );
				return d == null ? "" : d.RingAddress;
			},
			Label = ( o, a ) => Fmt( "Address = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetRingAddress", Name = "Set ring address",
			Inputs = new[] { "Ent", "Address", "Set" }, InputTypes = new[] { "WIRELINK", "STRING", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Rings );
				if ( d == null || !d.CanModify( gate.Owner as IGamePlayer ) ) return null;
				if ( (double)a[2] > 0 ) {
					d.RingAddress = (string)a[1];
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "TransferEnergy", Name = "Transfer energy between stargates",
			Inputs = new[] { "Ent", "Value", "Transfer" }, InputTypes = new[] { "WIRELINK", "NORMAL", "NORMAL" }, OutputTypes = new[] { "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return 0.0;
				return (double)a[2] > 0 ? d.TransferResource( "energy", (double)a[1] ) : null;
			},
			Label = ( o, a ) => Fmt( "Transferred = %s", o ),
		} );

		g.Add( new GateAction
		{
			Key = "TransferResource", Name = "Transfer resource between stargates",
			Inputs = new[] { "Ent", "Resource", "Value", "Transfer" }, InputTypes = new[] { "WIRELINK", "STRING", "NORMAL", "NORMAL" }, OutputTypes = new[] { "STRING", "NORMAL" },
			Output = ( gate, a ) =>
			{
				// the upstream output is typed STRING (the first of its two outputtypes)
				var d = Dev( gate, a[0], Gate );
				if ( d == null ) return Lua.Num( 0 );
				return (double)a[3] > 0 ? Lua.Num( d.TransferResource( (string)a[1], (double)a[2] ) ) : null;
			},
			Label = ( o, a ) => Fmt( "Transferred = %s", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SystemType", Name = "Get stargate system type",
			Inputs = System.Array.Empty<string>(), Timed = true,
			Output = ( gate, a ) =>
			{
				return Game( gate ).CapGroupSystem() ? 1.0 : 0.0;
			},
			Label = ( o, a ) => (double)o == 1 ? "Group System" : "Galaxy System",
		} );

		g.Add( new GateAction
		{
			Key = "GetAtlantisTPName", Name = "Get atlantis transporter name",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "STRING" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Atl );
				return d == null ? "" : d.AtlName;
			},
			Label = ( o, a ) => Fmt( "Name = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetAtlantisTPName", Name = "Set atlantis transporter name",
			Inputs = new[] { "Ent", "Name", "Set" }, InputTypes = new[] { "WIRELINK", "STRING", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Atl );
				if ( d == null || !d.CanModify( gate.Owner as IGamePlayer ) ) return null;
				if ( (double)a[2] > 0 ) {
					d.AtlName = (string)a[1];
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetAtlantisTPGroup", Name = "Get atlantis transporter group",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "STRING" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Atl );
				return d == null ? "" : d.AtlGroup;
			},
			Label = ( o, a ) => Fmt( "Group = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetAtlantisTPGroup", Name = "Set atlantis transporter group",
			Inputs = new[] { "Ent", "Group", "Set" }, InputTypes = new[] { "WIRELINK", "STRING", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Atl );
				if ( d == null || !d.CanModify( gate.Owner as IGamePlayer ) ) return null;
				if ( (double)a[2] > 0 ) {
					d.AtlGroup = (string)a[1];
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetAtlantisTPPrivate", Name = "Get atlantis transporter private",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Atl );
				return d == null ? 0.0 : B( d.AtlPrivate );
			},
			Label = ( o, a ) => Fmt( "Private = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetAtlantisTPPrivate", Name = "Set atlantis transporter private",
			Inputs = new[] { "Ent", "Private", "Set" }, InputTypes = new[] { "WIRELINK", "NORMAL", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Atl );
				if ( d == null || !d.CanModify( gate.Owner as IGamePlayer ) ) return null;
				if ( (double)a[2] > 0 ) {
					d.AtlPrivate = (double)a[1] != 0;
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetAtlantisTPLocal", Name = "Get atlantis transporter local status",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Atl );
				return d == null ? 0.0 : B( d.AtlLocal );
			},
			Label = ( o, a ) => Fmt( "Local = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "SetAtlantisTPLocal", Name = "Set atlantis transporter local status",
			Inputs = new[] { "Ent", "Local", "Set" }, InputTypes = new[] { "WIRELINK", "NORMAL", "NORMAL" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Atl );
				if ( d == null || !d.CanModify( gate.Owner as IGamePlayer ) ) return null;
				if ( (double)a[2] > 0 ) {
					d.AtlLocal = (double)a[1] != 0;
				}
				return null;
			},
		} );

		g.Add( new GateAction
		{
			Key = "GetAtlantisTPList", Name = "Get atlantis transporter address list",
			Inputs = new[] { "Ent", "Refresh" }, InputTypes = new[] { "WIRELINK", "NORMAL" }, OutputTypes = new[] { "ARRAY" },
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Atl );
				if ( d == null ) return new List<object>();
				var cache = CapLogic.Scratch( d );
				if ( (double)a[1] > 0 )
				{
					var list = new List<object>();
					foreach ( var v in d.WireGetAddresses() ) list.Add( Cell( v, 0 ) + " ||| " + Cell( v, 1 ) );
					cache["LastGetAddresses"] = list;
					return list;
				}
				return cache.TryGetValue( "LastGetAddresses", out var last ) && last != null ? last : new List<object>();
			},
			Label = ( o, a ) => Fmt( "Addresses: %d", (double)((List<object>)o).Count ),
		} );

		g.Add( new GateAction
		{
			Key = "GetUnstable", Name = "Get stargate unstable status",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? 0.0 : B( d.Unstable );
			},
			Label = ( o, a ) => Fmt( "Unstable = %q", o ),
		} );

		g.Add( new GateAction
		{
			Key = "GetRingAngle", Name = "Get stargate ring angle",
			Inputs = new[] { "Ent" }, InputTypes = new[] { "WIRELINK" }, OutputTypes = new[] { "NORMAL" }, Timed = true,
			Output = ( gate, a ) =>
			{
				var d = Dev( gate, a[0], Gate );
				return d == null ? -1.0 : CapLogic.RingAngle( d );
			},
			Label = ( o, a ) => Fmt( "Ring Angle = %q", o ),
		} );

		g.Category();
	}
}
