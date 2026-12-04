namespace Wire.Source;

// effects.cpp (Source SDK 2013 server): CPrecipitation (func_precipitation) and its PrecipitationType_t (precipitation_shared.h).
// The client half, CClient_Precipitation, is CEffects.cs (c_effects.cpp). Not translated here (no instance on sb_caexian): env_wind,
// env_smoketrail, env_embers, env_sporeexplosion, the other effects of effects.cpp.
// GAP: DECLARE_SERVERCLASS / IMPLEMENT_SERVERCLASS_ST( DT_Precipitation ) sends m_nPrecipType over the network; in-process the client
// class reads the server entity's field directly (CClient_Precipitation::OnDataChanged is called by the client system when it sees it).

/// <summary>PrecipitationType_t (precipitation_shared.h)</summary>
public enum PrecipitationType_t
{
	PRECIPITATION_TYPE_RAIN = 0,
	PRECIPITATION_TYPE_SNOW,
	PRECIPITATION_TYPE_ASH,
	PRECIPITATION_TYPE_SNOWFALL,
	NUM_PRECIPITATION_TYPES
}

//=========================================================
// Precipitation
// technology demo
//=========================================================
public class CPrecipitation : CBaseEntity
{
	public const int kRenderEnvironmental = 6; // const.h: RenderMode_t

	public PrecipitationType_t m_nPrecipType;

	static readonly datamap_t s_DataDesc = new( "CPrecipitation", CBaseEntity.BaseDataDesc,
		DataDesc.DEFINE_KEYFIELD<CPrecipitation>( fieldtype_t.FIELD_INTEGER, "preciptype", ( e, v ) => e.m_nPrecipType = (PrecipitationType_t)v.Int() )
	);
	public override datamap_t GetDataDescMap() => s_DataDesc;

	public CPrecipitation()
	{
		m_nPrecipType = PrecipitationType_t.PRECIPITATION_TYPE_RAIN; // default to rain.
	}

	public override void SpawnSrc()
	{
		PrecacheMaterial( "effects/fleck_ash1" );
		PrecacheMaterial( "effects/fleck_ash2" );
		PrecacheMaterial( "effects/fleck_ash3" );
		PrecacheMaterial( "effects/ember_swirling001" );

		Precache();
		SetSolidSrc( SOLID_NONE );                          // Remove model & collisions
		SetMoveTypeSrc( MOVETYPE_NONE );
		SetModel( GetModelName() );                         // Set size

		// Default to rain.
		if ( m_nPrecipType < 0 || (int)m_nPrecipType > (int)PrecipitationType_t.NUM_PRECIPITATION_TYPES )
			m_nPrecipType = PrecipitationType_t.PRECIPITATION_TYPE_RAIN;

		m_nRenderMode = kRenderEnvironmental;

		OnNetworkCreated?.Invoke( this );
	}

	public override void UpdateOnRemove()
	{
		OnNetworkRemoved?.Invoke( this );
		base.UpdateOnRemove();
	}

	/// <summary>The entity appearing on / leaving the client (DATA_UPDATE_CREATED / the client entity's destructor): ClientEffects.Create / Remove.</summary>
	public static event System.Action<CPrecipitation>? OnNetworkCreated, OnNetworkRemoved;
}
