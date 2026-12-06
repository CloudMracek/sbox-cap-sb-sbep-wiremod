using System.Collections.Generic;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/7seg.lua, whole, in the order of the Lua file.

public static class WireStool7seg
{
	// angle offset and position offset (x, y) of the prototypes of MakeWire7Seg (lua/entities/gmod_wire_indicator.lua)
	static readonly (string Name, Ang Ang, double X, double Y)[] Prototypes =
	{
		("G", new Ang( 0, 0, 0 ), 0, 0), ("A", new Ang( 0, 0, 0 ), 0, 2), ("B", new Ang( 0, 0, 90 ), 1, 1), ("C", new Ang( 0, 0, 90 ), 1, -1),
		("D", new Ang( 0, 0, 0 ), 0, -2), ("E", new Ang( 0, 0, 90 ), -1, -1), ("F", new Ang( 0, 0, 90 ), -1, 1),
	};

	/// <summary>GAP (entity file not translated whole): function MakeWire7Seg( pl, Pos, Ang, Model, a, ar, ... ba ) of gmod_wire_indicator.lua; null stands for false.</summary>
	static List<IGameEntity>? MakeWire7Seg( WireToolObj self, Vec3 Pos, Ang Ang, string Model )
	{
		var env = self.Env;
		if ( !env.CheckLimit( "wire_indicators" ) ) return null;
		IGameEntity? MakeWireIndicator( int prototype, double scale )
		{
			var p = Prototypes[prototype];
			var (pos, _) = SourceMath.LocalToWorld( new Vec3( 0, p.X, -p.Y ) * scale, new Ang( 0, 0, 0 ), Pos, Ang );
			var ent = env.MakeWireEnt( self.WireClass!, pos, Ang + p.Ang, Model, self.GetConVars() );
			if ( ent is { IsValid: true } ) env.StoreEntityModifier( ent, "WireName", new Dictionary<string, object> { ["name"] = p.Name } );
			return ent;
		}
		var wire_indicators = new List<IGameEntity>();
		var first = MakeWireIndicator( 0, 0 );
		if ( first is not { IsValid: true } ) return null;
		wire_indicators.Add( first );
		// get the scale (half the long side of the indicator) from the first one
		double scale = env.ObbMaxs( first ).Y;
		for ( int i = 1; i < 7; i++ )
		{
			var e = MakeWireIndicator( i, scale );
			if ( e is not { IsValid: true } ) break;
			wire_indicators.Add( e );
			for ( int y = 0; y < i; y++ ) env.Weld( e, wire_indicators[y], 0, false );
		}
		return wire_indicators;
	}

	public static WireToolObj Load()
	{
		// GAP: the table MakeEnt returns (the Lua hands it to LeftClick_PostMake); the host's Made carries one entity
		List<IGameEntity>? wire_indicators = null;
		WireToolSetup.setCategory( "Visuals/Indicators" );
		var TOOL = WireToolSetup.open( "7seg", "7 Segment Display", "gmod_wire_indicator", null, "7 Segment Displays" );

		TOOL.GhostAngleField = new Ang( 90, 0, 0 );
		TOOL.GhostMinField = 'x';

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_7seg.name", "7-Segment Display Tool" );
			language.Add( "tool.wire_7seg.desc", "Spawns 7 indicators for numeric display with the wire system." );
			language.Add( "ToolWire7Seg_a_colour", "Off Colour:" );
			language.Add( "ToolWire7Seg_b_colour", "On Colour:" );
			language.Add( "ToolWire7SegTool_worldweld", "Allow weld to world" );
			language.Add( "undone_wire7seg", "Undone 7-Segment Display" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/lightbulb_add.png" );
		}

		WireToolSetup.BaseLang();

		// define MaxLimitName cause this tool just uses gmod_wire_indicators
		TOOL.MaxLimitNameField = "wire_indicators";

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_indicator"] = new[] { "a#n", "ar#n", "ag#n", "ab#n", "aa#n", "b#n", "br#n", "bg#n", "bb#n", "ba#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				0,
				math.Clamp( self.GetClientNumber( "ar" ), 0, 255 ),
				math.Clamp( self.GetClientNumber( "ag" ), 0, 255 ),
				math.Clamp( self.GetClientNumber( "ab" ), 0, 255 ),
				math.Clamp( self.GetClientNumber( "aa" ), 0, 255 ),
				1,
				math.Clamp( self.GetClientNumber( "br" ), 0, 255 ),
				math.Clamp( self.GetClientNumber( "bg" ), 0, 255 ),
				math.Clamp( self.GetClientNumber( "bb" ), 0, 255 ),
				math.Clamp( self.GetClientNumber( "ba" ), 0, 255 ),
			};

			// function TOOL:MakeEnt( ply, model, Ang, trace ): returns the table of the seven segments, which LeftClick_PostMake receives
			// (the typed host passes an entity; the table travels in this closure, the Lua passes it as the return value)
			TOOL.MakeEntFn = ( self, model, Ang, trace ) => { wire_indicators = MakeWire7Seg( self, trace.HitPos, Ang, model ); return null; };
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/segment.mdl",
			["ar"] = "70", // default: dark grey off, full red on
			["ag"] = "70",
			["ab"] = "70",
			["aa"] = "255",
			["br"] = "255",
			["bg"] = "0",
			["bb"] = "0",
			["ba"] = "255",
			["worldweld"] = "1",
		};

		TOOL.LeftClick_MakeFn2 = ( self, trace ) => { wire_indicators = null; return self.CallBaseLeftClick_Make( trace ); };

		TOOL.PostMake_SetPosFn = ( self, ent, trace ) => { }; // function TOOL:PostMake_SetPos() end

		TOOL.LeftClick_PostMakeFn = ( self, wire_indicators_made, trace ) =>
		{
			var ply = self.Env;
			var list = wire_indicators;
			wire_indicators = null;
			if ( list == null ) return false; // if not istable(wire_indicators) then return end
			bool worldweld = self.GetClientNumber( "worldweld" ) == 1;
			var undo = new List<object>(); // undo.Create("Wire7Seg")
			foreach ( var seg in list )
			{
				// make welds
				var @const = ply.Weld( seg, trace.Entity, (int)trace.PhysicsBone, worldweld ); // WireLib.Weld(wire_indicators[x], trace.Entity, trace.PhysicsBone, true, false, worldweld)
				undo.Add( seg );
				if ( @const != null ) undo.Add( @const );
				ply.AddCleanup( "wire_indicators", seg );
			}
			ply.Undo( "Wire7Seg", undo );
			return true;
		};
		return WireToolSetup.close();
	}
}
