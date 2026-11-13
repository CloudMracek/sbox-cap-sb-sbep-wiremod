using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_ranger: traces a line from itself and reports what it hit.</summary>
public class WireRanger : WireDevice
{
	public override string ClassName => "gmod_wire_ranger";
	public override string PrintName => "Wire Ranger";
	public override string WireDebugName => "Ranger";

	public double BeamLength;
	public bool ShowBeam, TraceWater;
	public double SkewX, SkewY;
	Vec3 target;
	List<IGameEntity>? ignore;

	public bool DefaultZero, IgnoreWorld, Hires;
	public bool OutDist, OutPos, OutVel, OutAng, OutCol, OutVal, OutSid, OutUid, OutEid, OutHnrm;

	public WireRanger( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[]
		{
			"X", "Y", "SelectValue", "Length", "Target [VECTOR]",
			"Ignore (Adds all specified entities to the ranger's filter.\nKeep in mind that this filtering is not synced to the client and is therefore not visible in the ranger's beam.) [ARRAY]",
		} );
		WireLib.CreateOutputs( this, new[] { "Dist" } );
	}

	public void Setup( double? range, bool defaultZero, bool? showBeam, bool ignoreWorld, bool? traceWater, bool outDist, bool outPos, bool outVel,
		bool outAng, bool outCol, bool outVal, bool outSid, bool outUid, bool outEid, bool outHnrm, bool hires )
	{
		DefaultZero = defaultZero; IgnoreWorld = ignoreWorld;
		OutDist = outDist; OutPos = outPos; OutVel = outVel; OutAng = outAng; OutCol = outCol; OutVal = outVal;
		OutSid = outSid; OutUid = outUid; OutEid = outEid; OutHnrm = outHnrm; Hires = hires;
		if ( range != null ) BeamLength = (float)Math.Min( range.Value, 65536 );
		if ( showBeam != null ) ShowBeam = showBeam.Value;
		if ( traceWater != null ) TraceWater = traceWater.Value;

		var names = new List<string>();
		void Add( params string[] a ) { for ( int i = 0; i < a.Length; i += 2 ) names.Add( a[i] + (a[i + 1] == "NORMAL" ? "" : " [" + a[i + 1] + "]") ); }
		if ( outDist ) Add( "Dist", "NORMAL" );
		if ( outPos ) Add( "Pos", "VECTOR", "Pos X", "NORMAL", "Pos Y", "NORMAL", "Pos Z", "NORMAL" );
		if ( outVel ) Add( "Vel", "VECTOR", "Vel X", "NORMAL", "Vel Y", "NORMAL", "Vel Z", "NORMAL" );
		if ( outAng ) Add( "Ang", "ANGLE", "Ang Pitch", "NORMAL", "Ang Yaw", "NORMAL", "Ang Roll", "NORMAL" );
		if ( outCol ) Add( "Col RGB", "VECTOR", "Col R", "NORMAL", "Col G", "NORMAL", "Col B", "NORMAL", "Col A", "NORMAL" );
		if ( outVal ) Add( "Val", "NORMAL", "ValSize", "NORMAL" );
		if ( outSid ) Add( "SteamID", "STRING" );
		if ( outUid ) Add( "UniqueID", "NORMAL" );
		if ( outEid ) Add( "EntID", "NORMAL", "Entity", "ENTITY" );
		if ( outHnrm ) Add( "HitNormal", "VECTOR", "HitNormal X", "NORMAL", "HitNormal Y", "NORMAL", "HitNormal Z", "NORMAL" );
		Add( "RangerData", "RANGER" );
		WireLib.AdjustOutputs( this, names );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.ContainsKey( "range" ) ? Num( s, "range", 0 ) : null, Flag( s, "default_zero", false ), s.ContainsKey( "show_beam" ) ? Flag( s, "show_beam", false ) : null,
			Flag( s, "ignore_world", false ), s.ContainsKey( "trace_water" ) ? Flag( s, "trace_water", false ) : null,
			Flag( s, "out_dist", false ), Flag( s, "out_pos", false ), Flag( s, "out_vel", false ), Flag( s, "out_ang", false ), Flag( s, "out_col", false ),
			Flag( s, "out_val", false ), Flag( s, "out_sid", false ), Flag( s, "out_uid", false ), Flag( s, "out_eid", false ), Flag( s, "out_hnrm", false ),
			Flag( s, "hires", false ) );

	public override Dictionary<string, object> Settings => new()
	{
		["range"] = BeamLength, ["default_zero"] = DefaultZero, ["show_beam"] = ShowBeam, ["ignore_world"] = IgnoreWorld, ["trace_water"] = TraceWater,
		["out_dist"] = OutDist, ["out_pos"] = OutPos, ["out_vel"] = OutVel, ["out_ang"] = OutAng, ["out_col"] = OutCol, ["out_val"] = OutVal,
		["out_sid"] = OutSid, ["out_uid"] = OutUid, ["out_eid"] = OutEid, ["out_hnrm"] = OutHnrm, ["hires"] = Hires,
	};

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "X" ) SkewX = (float)(double)value;
		else if ( name == "Y" ) SkewY = (float)(double)value;
		else if ( name == "Length" ) BeamLength = (float)Math.Min( (double)value, 65536 );
		else if ( name == "Target" ) target = (Vec3)value;
		else if ( name == "Ignore" )
		{
			var list = new List<IGameEntity>();
			if ( GameEntity != null ) list.Add( GameEntity );
			foreach ( var o in (List<object>)value )
				if ( (o as WireEntityRef)?.Target as IGameEntity is { IsValid: true } e ) list.Add( e );
			ignore = list;
		}
	}

	/// <summary>ENT:PrepareOverlayData: the Lua only refreshes the text when asked; here every think does, as the host has no request hook.</summary>
	public void PrepareOverlayData() => overlayRequired = true;
	bool overlayRequired = true;

	static string Rnd( double x, double idp = 0 ) => Lua.Num( G.Round( x, idp ) );

	public override bool WantsThink => true;
	public override bool Think()
	{
		var self = GameEntity;
		if ( self == null ) return false;
		var selfpos = self.GetPos();
		Vec3 endpos;
		double beamlength = BeamLength;
		if ( In( "Target" ) is Vec3 tv && tv != default )
			endpos = SourceMath.Add( SourceMath.Mul( SourceMath.Normalized( SourceMath.Sub( target, selfpos ) ), beamlength ), selfpos );
		else if ( InN( "X" ) == 0 && InN( "Y" ) == 0 )
			endpos = SourceMath.Add( SourceMath.Mul( self.GetUp(), beamlength ), selfpos );
		else
		{
			var skew = new Vec3( InN( "X" ), InN( "Y" ), 1 );
			skew = SourceMath.Mul( skew, beamlength / SourceMath.Length( skew ) );
			var sum = SourceMath.Add( SourceMath.Add( SourceMath.Mul( self.GetRight(), skew.X ), SourceMath.Mul( self.GetForward(), skew.Y ) ), SourceMath.Mul( self.GetUp(), skew.Z ) );
			endpos = SourceMath.Add( sum, selfpos );
		}
		var trace = World.Game!.TraceLine( new TraceData
		{
			Start = selfpos,
			EndPos = endpos,
			Filter = ignore ?? new List<IGameEntity> { self },
			Mask = TraceWater ? -1 : null,
		} );

		double dist = 0;
		Vec3? pos = null, hnrm = null;
		IGameEntity? ent = null;
		if ( trace.Hit )
		{
			pos = trace.HitPos;
			hnrm = trace.HitNormal;
			dist = trace.Fraction * beamlength;
			if ( trace.Entity is { IsValid: true } hit ) ent = hit;
			else if ( IgnoreWorld && trace.HitWorld )
			{
				dist = DefaultZero ? 0 : beamlength;
				pos = null;
			}
		}
		else if ( !DefaultZero ) dist = beamlength;

		if ( OutDist ) Out( "Dist", dist );
		var p = pos ?? default;
		if ( OutPos ) { Out( "Pos", p ); Out( "Pos X", p.X ); Out( "Pos Y", p.Y ); Out( "Pos Z", p.Z ); }
		var vel = ent?.GetVelocity() ?? default;
		if ( OutVel ) { Out( "Vel", vel ); Out( "Vel X", vel.X ); Out( "Vel Y", vel.Y ); Out( "Vel Z", vel.Z ); }
		var ang = ent?.GetAngles() ?? default;
		if ( OutAng ) { Out( "Ang", ang ); Out( "Ang Pitch", ang.P ); Out( "Ang Yaw", ang.Y ); Out( "Ang Roll", ang.R ); }
		var col = ent?.GetColor() ?? new WireColor( 255, 255, 255 );
		if ( OutCol )
		{
			Out( "Col RGB", new Vec3( col.R, col.G, col.B ) );
			Out( "Col R", col.R ); Out( "Col G", col.G ); Out( "Col B", col.B ); Out( "Col A", col.A );
		}
		var player = ent as IGamePlayer;
		if ( OutSid ) Out( "SteamID", player?.SteamID() ?? "" );
		if ( OutUid ) Out( "UniqueID", player != null ? UniqueId( player.SteamID() ) : 0.0 );
		if ( OutEid )
		{
			Out( "EntID", ent == null ? 0.0 : (double)ent.EntIndex ); // NULL:EntIndex() is 0
			Out( "Entity", ent == null ? WireEntityRef.Null : WireEntityRef.Of( ent ) );
		}
		var hn = hnrm ?? default;
		if ( OutHnrm ) { Out( "HitNormal", hn ); Out( "HitNormal X", hn.X ); Out( "HitNormal Y", hn.Y ); Out( "HitNormal Z", hn.Z ); }
		int valCount = 0;
		if ( OutVal )
		{
			var vals = new List<double>();
			if ( ent != null && World.Game.NodeOf( ent )?.Outputs is { } outs )
				foreach ( var o in outs.Values ) if ( o.Value is double d ) vals.Add( d );
			valCount = vals.Count;
			double sel = InN( "SelectValue" );
			if ( valCount > 0 && sel <= valCount && sel >= 1 && sel == Math.Floor( sel ) )
			{
				Out( "Val", vals[(int)sel - 1] );
				Out( "ValSize", (double)valCount );
			}
			else
			{
				Out( "Val", 0.0 );
				Out( "ValSize", 0.0 );
			}
		}
		Out( "RangerData", trace );

		if ( overlayRequired )
		{
			var t = "Max Range: " + Lua.Num( beamlength );
			if ( OutDist ) t += "\nRange = " + Rnd( dist, 3 );
			if ( OutPos ) t += "\nPosition = " + Rnd( p.X, 3 ) + ", " + Rnd( p.Y, 3 ) + ", " + Rnd( p.Z, 3 );
			if ( OutVel ) t += "\nVelocity = " + Rnd( vel.X, 3 ) + ", " + Rnd( vel.Y, 3 ) + ", " + Rnd( vel.Z, 3 );
			if ( OutAng ) t += "\nAngles = " + Rnd( ang.P, 3 ) + ", " + Rnd( ang.Y, 3 ) + ", " + Rnd( ang.R, 3 );
			if ( OutCol ) t += "\nColor = " + Rnd( col.R ) + ", " + Rnd( col.G ) + ", " + Rnd( col.B ) + ", " + Rnd( col.A );
			if ( OutVal ) t += "\nValue = " + Rnd( (double)(Outputs!["Val"].Value ?? 0.0), 3 ) + " ValSize = " + valCount;
			if ( OutSid ) t += "\nSteamID = " + (player?.SteamID() ?? "");
			if ( OutUid ) t += "\nUniqueID = " + (player != null ? Lua.Num( UniqueId( player.SteamID() ) ) : "0");
			if ( OutEid ) t += "\nEntID = " + (ent?.EntIndex ?? 0);
			if ( OutHnrm ) t += "\nHitNormal = " + Rnd( hn.X, 3 ) + ", " + Rnd( hn.Y, 3 ) + ", " + Rnd( hn.Z, 3 );
			SetOverlayText( t );
		}
		NextThink( Hires ? World.CurTime : World.CurTime + 0.04 );
		return true;
	}

	/// <summary>Player:UniqueID(): util.CRC("gm_" .. SteamID .. "_gm").</summary>
	static double UniqueId( string steam )
	{
		uint crc = 0xFFFFFFFF;
		foreach ( var ch in "gm_" + steam + "_gm" )
		{
			crc ^= (byte)ch;
			for ( int k = 0; k < 8; k++ ) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
		}
		return ~crc;
	}
}
