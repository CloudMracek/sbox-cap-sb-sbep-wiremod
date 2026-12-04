using System;
using System.Collections.Generic;
using Wire.Gmod;
using DamageInfo = Wire.Gmod.DamageInfo;

namespace Wire.Source;

// baseentity.cpp / baseentity_shared.cpp / physics_main.cpp (Source SDK 2013 server): the parts of CBaseEntity the map's I/O and the
// brush entities run on. The datadesc (BEGIN_DATADESC ... END_DATADESC) is a table of typedescription_t per class, walked most derived
// first as GetDataDescMap() / baseMap: KeyValue puts keys in (ParseKeyvalue, saverestore_gamedll.cpp), AcceptInput finds inputs.
// Naming: CBaseEntity::Think, KeyValue, Spawn and Activate collide with the GMod ENT: methods of the shim Entity this derives from
// (bool Think(), void KeyValue, the non virtual Spawn / Activate), so their C++ bodies are ThinkSrc, KeyValueSrc, SpawnSrc, ActivateSrc.
// GAP: MOVETYPE_PUSH runs as PhysicsPusher without a vphysics shadow: nothing blocks a pusher (Blocked / StartBlocked never run) and it
// pushes nothing; the engine layer moves the brush and its collider to the pose. GAP: save/restore, the script VM (RunScriptCode ...),
// response contexts and the debug overlays are not translated. Players and props that are not map entities stay shim Entities: they can
// be activator or caller and touch triggers, but cannot take an input (FindEntityByName only returns CBaseEntity).

/// <summary>typedescription_t: one DEFINE_FIELD / DEFINE_KEYFIELD / DEFINE_INPUTFUNC / DEFINE_INPUT / DEFINE_OUTPUT.</summary>
public sealed class typedescription_t
{
	public const int FTYPEDESC_KEY = 0x0004, FTYPEDESC_INPUT = 0x0008, FTYPEDESC_OUTPUT = 0x0010;
	public fieldtype_t fieldType;
	public string externalName = "";
	public int flags;
	/// <summary>The member a key or a DEFINE_INPUT sets (the field at fieldOffset), from the variant of the given type.</summary>
	public Action<CBaseEntity, variant_t>? set;
	public Action<CBaseEntity, inputdata_t>? inputFunc;
	public Func<CBaseEntity, CBaseEntityOutput>? output;
}

/// <summary>datamap_t: the datadesc of one class and its base class's.</summary>
public sealed class datamap_t
{
	public readonly typedescription_t[] dataDesc;
	public readonly datamap_t? baseMap;
	public readonly string dataClassName;
	public datamap_t( string name, datamap_t? baseMap, params typedescription_t[] desc ) { dataClassName = name; this.baseMap = baseMap; dataDesc = desc; }
}

/// <summary>The DEFINE_* macros of datamap.h.</summary>
public static class DataDesc
{
	/// <summary>DEFINE_KEYFIELD( member, type, "name" ): set reads the variant as the type (variant_t::Float / Int / Bool / String ...).</summary>
	public static typedescription_t DEFINE_KEYFIELD<T>( fieldtype_t type, string name, Action<T, variant_t> set ) where T : CBaseEntity
		=> new() { fieldType = type, externalName = name, flags = typedescription_t.FTYPEDESC_KEY, set = ( e, v ) => set( (T)e, v ) };
	public static typedescription_t DEFINE_INPUTFUNC<T>( fieldtype_t type, string name, Action<T, inputdata_t> fn ) where T : CBaseEntity
		=> new() { fieldType = type, externalName = name, flags = typedescription_t.FTYPEDESC_INPUT, inputFunc = ( e, d ) => fn( (T)e, d ) };
	/// <summary>DEFINE_INPUT( member, type, "name" ): a key that is also an input which sets the member.</summary>
	public static typedescription_t DEFINE_INPUT<T>( fieldtype_t type, string name, Action<T, variant_t> set ) where T : CBaseEntity
		=> new() { fieldType = type, externalName = name, flags = typedescription_t.FTYPEDESC_KEY | typedescription_t.FTYPEDESC_INPUT, set = ( e, v ) => set( (T)e, v ) };
	public static typedescription_t DEFINE_OUTPUT<T>( Func<T, CBaseEntityOutput> member, string name ) where T : CBaseEntity
		=> new() { fieldType = fieldtype_t.FIELD_CUSTOM, externalName = name, flags = typedescription_t.FTYPEDESC_OUTPUT | typedescription_t.FTYPEDESC_KEY, output = e => member( (T)e ) };
}

/// <summary>CBaseEntity on the shim: a map entity of the engine (logic_relay, func_door, trigger_multiple ...).</summary>
public partial class CBaseEntity : Entity
{
	// const.h
	public const int EF_NOSHADOW = 0x010, EF_NODRAW = 0x020, EF_NORECEIVESHADOW = 0x040;
	public const int FSOLID_CUSTOMRAYTEST = 0x0001, FSOLID_CUSTOMBOXTEST = 0x0002, FSOLID_NOT_SOLID = 0x0004, FSOLID_TRIGGER = 0x0008, FSOLID_NOT_STANDABLE = 0x0010,
		FSOLID_VOLUME_CONTENTS = 0x0020, FSOLID_FORCE_WORLD_ALIGNED = 0x0040, FSOLID_USE_TRIGGER_BOUNDS = 0x0080, FSOLID_ROOT_PARENT_ALIGNED = 0x0100, FSOLID_TRIGGER_TOUCH_DEBRIS = 0x0200;
	public const int SOLID_NONE = 0, SOLID_BSP = 1, SOLID_BBOX = 2, SOLID_OBB = 3, SOLID_VPHYSICS = 6;
	public const int MOVETYPE_NONE = 0, MOVETYPE_PUSH = 7;
	public const float TICK_NEVER_THINK = -1;
	// USE_TYPE
	public const int USE_OFF = 0, USE_ON = 1, USE_SET = 2, USE_TOGGLE = 3;
	// ObjectCaps
	public const int FCAP_MUST_SPAWN = 0x00000001, FCAP_ACROSS_TRANSITION = 0x00000002, FCAP_FORCE_TRANSITION = 0x00000004, FCAP_NOTIFY_ON_TRANSITION = 0x00000008,
		FCAP_IMPULSE_USE = 0x00000010, FCAP_CONTINUOUS_USE = 0x00000020, FCAP_ONOFF_USE = 0x00000040, FCAP_DIRECTIONAL_USE = 0x00000080,
		FCAP_USE_ONGROUND = 0x00000100, FCAP_USE_IN_RADIUS = 0x00000200, FCAP_SAVE_NON_NETWORKABLE = 0x00000400,
		FCAP_MASTER = 0x10000000, FCAP_WCEDIT_POSITION = 0x40000000;
	public const uint FCAP_DONT_SAVE = 0x80000000;

	public string m_iClassname = "";
	public string? m_iGlobalname, m_iParent, m_target, m_iszDamageFilterName, m_ModelName;
	public int m_spawnflags, m_iHammerID, m_fEffects, m_iHealth, m_iMaxHealth;
	public float m_flSpeed, m_flLocalTime, m_flMoveDoneTime = -1;
	public int m_nRenderFX, m_nRenderMode;
	public color32 m_clrRender = new( 255, 255, 255, 255 );
	public int m_nSolidType = SOLID_NONE, m_usSolidFlags, m_MoveType = MOVETYPE_NONE;
	public int m_nSkin;
	Vec3 m_vecVelocity;
	Ang m_vecAngVelocity;
	public COutputEvent m_OnUser1 = new(), m_OnUser2 = new(), m_OnUser3 = new(), m_OnUser4 = new();

	/// <summary>SetThink / SetTouch / SetUse / SetMoveDone function pointers.</summary>
	public Action? m_pfnThink;
	public Action? m_pfnMoveDone;
	public Action<Entity>? m_pfnTouch;
	public Action<Entity?, Entity?, int, float>? m_pfnUse;
	public Action<Entity>? m_pfnBlocked;

	public CBaseEntity() { WantsThink = false; }

	// BEGIN_DATADESC_NO_BASE( CBaseEntity ): the keyfields, inputs and outputs (DEFINE_FIELDs without a key are plain members)
	static readonly datamap_t s_DataDesc = new( "CBaseEntity", null,
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_STRING, "classname", ( e, v ) => e.m_iClassname = v.String() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_STRING, "globalname", ( e, v ) => e.m_iGlobalname = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_STRING, "parentname", ( e, v ) => e.m_iParent = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_INTEGER, "hammerid", ( e, v ) => e.m_iHammerID = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_FLOAT, "speed", ( e, v ) => e.m_flSpeed = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_CHARACTER, "renderfx", ( e, v ) => e.m_nRenderFX = (sbyte)v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_CHARACTER, "rendermode", ( e, v ) => e.m_nRenderMode = (sbyte)v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_TICK, "nextthink", ( e, v ) => { } ), // GAP: m_nNextThinkTick from a key is not used by any map entity
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_INTEGER, "effects", ( e, v ) => e.m_fEffects = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_COLOR32, "rendercolor", ( e, v ) => e.m_clrRender = v.Color32() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_INTEGER, "max_health", ( e, v ) => e.m_iMaxHealth = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_INTEGER, "health", ( e, v ) => e.m_iHealth = v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_STRING, "target", ( e, v ) => e.m_target = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_STRING, "damagefilter", ( e, v ) => e.m_iszDamageFilterName = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_CHARACTER, "MoveType", ( e, v ) => e.m_MoveType = (sbyte)v.Int() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_MODELNAME, "model", ( e, v ) => e.m_ModelName = v.StringT() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_VECTOR, "avelocity", ( e, v ) => { var a = v.Vector3D(); e.m_vecAngVelocity = new Ang( a.X, a.Y, a.Z ); } ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_FLOAT, "ltime", ( e, v ) => e.m_flLocalTime = v.Float() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_VECTOR, "velocity", ( e, v ) => e.m_vecVelocity = v.Vector3D() ),
		DataDesc.DEFINE_KEYFIELD<CBaseEntity>( fieldtype_t.FIELD_INTEGER, "spawnflags", ( e, v ) => e.m_spawnflags = v.Int() ),

		// Inputs
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_VOID, "Kill", ( e, d ) => e.InputKill( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_VOID, "KillHierarchy", ( e, d ) => e.InputKillHierarchy( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_VOID, "Use", ( e, d ) => e.InputUse( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_INTEGER, "Alpha", ( e, d ) => e.InputAlpha( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_COLOR32, "Color", ( e, d ) => e.InputColor( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_STRING, "SetParent", ( e, d ) => e.InputSetParent( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_VOID, "ClearParent", ( e, d ) => e.InputClearParent( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_VOID, "DisableShadow", ( e, d ) => e.AddEffects( EF_NOSHADOW ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_VOID, "EnableShadow", ( e, d ) => e.RemoveEffects( EF_NOSHADOW ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_STRING, "AddOutput", ( e, d ) => e.InputAddOutput( d ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_STRING, "FireUser1", ( e, d ) => e.m_OnUser1.FireOutput( d.pActivator, e ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_STRING, "FireUser2", ( e, d ) => e.m_OnUser2.FireOutput( d.pActivator, e ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_STRING, "FireUser3", ( e, d ) => e.m_OnUser3.FireOutput( d.pActivator, e ) ),
		DataDesc.DEFINE_INPUTFUNC<CBaseEntity>( fieldtype_t.FIELD_STRING, "FireUser4", ( e, d ) => e.m_OnUser4.FireOutput( d.pActivator, e ) ),

		DataDesc.DEFINE_OUTPUT<CBaseEntity>( e => e.m_OnUser1, "OnUser1" ),
		DataDesc.DEFINE_OUTPUT<CBaseEntity>( e => e.m_OnUser2, "OnUser2" ),
		DataDesc.DEFINE_OUTPUT<CBaseEntity>( e => e.m_OnUser3, "OnUser3" ),
		DataDesc.DEFINE_OUTPUT<CBaseEntity>( e => e.m_OnUser4, "OnUser4" )
	);

	public virtual datamap_t GetDataDescMap() => s_DataDesc;
	public static datamap_t BaseDataDesc => s_DataDesc;

	public CEventQueue g_EventQueue => CEventQueue.For( World );
	public CGlobalEntityList gEntList => g_EventQueue.gEntList;
	/// <summary>gpGlobals->curtime.</summary>
	public float curtime => (float)World.CurTime;
	/// <summary>gpGlobals->frametime.</summary>
	public float frametime => (float)World.Wire.TickInterval;

	/// <summary>m_iName (NULL_STRING is "").</summary>
	public string GetEntityName() => GetName();
	public string GetClassname() => m_iClassname;
	public bool HasSpawnFlags( int flags ) => (m_spawnflags & flags) != 0;
	public void AddSpawnFlags( int flags ) => m_spawnflags |= flags;
	public void RemoveSpawnFlags( int flags ) => m_spawnflags &= ~flags;

	// ---- keyvalues ----

	/// <summary>The shim's ENT:KeyValue (map keys, Entity:SetKeyValue) runs CBaseEntity::KeyValue.</summary>
	public override void KeyValue( string key, string value ) => KeyValueSrc( key, value );

	/// <summary>CBaseEntity::KeyValue (baseentity_shared.cpp).</summary>
	public virtual bool KeyValueSrc( string szKeyName, string szValue )
	{
		//!! temp hack, until worldcraft is fixed
		// strip the # tokens from (duplicate) key names
		var s = szKeyName.IndexOf( '#' );
		if ( s >= 0 ) szKeyName = szKeyName[..s];

		if ( FStrEq( szKeyName, "rendercolor" ) || FStrEq( szKeyName, "rendercolor32" ) )
		{
			var tmp = MapEntities.StringToColor32( szValue );
			SetRenderColor( tmp[0], tmp[1], tmp[2] );
			// don't copy alpha, legacy support uses renderamt
			return true;
		}
		if ( FStrEq( szKeyName, "renderamt" ) ) { SetRenderColorA( MapEntities.Atoi( szValue ) ); return true; }
		if ( FStrEq( szKeyName, "disableshadows" ) ) { if ( MapEntities.Atoi( szValue ) != 0 ) AddEffects( EF_NOSHADOW ); return true; }
		if ( FStrEq( szKeyName, "disablereceiveshadows" ) ) { if ( MapEntities.Atoi( szValue ) != 0 ) AddEffects( EF_NORECEIVESHADOW ); return true; }
		if ( szKeyName is "mins" or "maxs" or "nodamageforces" ) return true; // GAP: collision bounds and EFL_NO_DAMAGE_FORCES of the shim

		// Fix up single angles
		if ( FStrEq( szKeyName, "angle" ) )
		{
			var y = MapEntities.Atof( szValue );
			string szBuf;
			var a = GetLocalAngles();
			if ( y >= 0 ) szBuf = FormattableString.Invariant( $"{a.P:F6} {y:F6} {a.R:F6}" );
			else if ( (int)y == -1 ) szBuf = "-90 0 0";
			else szBuf = "90 0 0";
			// Do this so inherited classes looking for 'angles' don't have to bother with 'angle'
			return KeyValueSrc( szKeyName + "s", szBuf );
		}

		// NOTE: Have to do these separate because they set two values instead of one
		if ( FStrEq( szKeyName, "angles" ) )
		{
			var v = MapEntities.StringToVector( szValue );
			SetAbsAngles( new Ang( v[0], v[1], v[2] ) );
			return true;
		}
		if ( FStrEq( szKeyName, "origin" ) )
		{
			var v = MapEntities.StringToVector( szValue );
			SetAbsOrigin( new Vec3( v[0], v[1], v[2] ) );
			return true;
		}
		if ( FStrEq( szKeyName, "targetname" ) ) { SetName( szValue ); return true; }

		// loop through the data description, and try and place the keys in
		for ( var dmap = GetDataDescMap(); dmap != null; dmap = dmap.baseMap )
			if ( ParseKeyvalue( dmap.dataDesc, szKeyName, szValue ) ) return true;

		// key hasn't been handled
		return false;
	}

	/// <summary>ParseKeyvalue (saverestore_gamedll.cpp): a FTYPEDESC_KEY field of this name (case-insensitive) gets the value.</summary>
	bool ParseKeyvalue( typedescription_t[] pFields, string szKeyName, string szValue )
	{
		foreach ( var pField in pFields )
		{
			if ( (pField.flags & typedescription_t.FTYPEDESC_KEY) == 0 || !string.Equals( pField.externalName, szKeyName, StringComparison.OrdinalIgnoreCase ) ) continue;
			var v = new variant_t();
			switch ( pField.fieldType )
			{
				case fieldtype_t.FIELD_MODELNAME:
				case fieldtype_t.FIELD_SOUNDNAME:
				case fieldtype_t.FIELD_STRING: v.SetString( szValue ); break; // AllocPooledString( szValue )
				case fieldtype_t.FIELD_TIME:
				case fieldtype_t.FIELD_FLOAT: v.SetFloat( (float)MapEntities.Atof( szValue ) ); break;
				case fieldtype_t.FIELD_BOOLEAN: v.SetBool( MapEntities.Atoi( szValue ) != 0 ); break;
				case fieldtype_t.FIELD_CHARACTER: v.SetInt( (sbyte)MapEntities.Atoi( szValue ) ); break;
				case fieldtype_t.FIELD_SHORT: v.SetInt( (short)MapEntities.Atoi( szValue ) ); break;
				case fieldtype_t.FIELD_INTEGER:
				case fieldtype_t.FIELD_TICK: v.SetInt( MapEntities.Atoi( szValue ) ); break;
				case fieldtype_t.FIELD_POSITION_VECTOR:
				case fieldtype_t.FIELD_VECTOR: { var f = MapEntities.StringToVector( szValue ); v.SetVector3D( new Vec3( f[0], f[1], f[2] ) ); break; }
				case fieldtype_t.FIELD_COLOR32: { var c = MapEntities.StringToColor32( szValue ); v.SetColor32( c[0], c[1], c[2], c[3] ); break; }
				case fieldtype_t.FIELD_CUSTOM:
					// DEFINE_OUTPUT: CEventsSaveDataOps::Parse -> CBaseEntityOutput::ParseEventAction
					if ( pField.output != null ) { pField.output( this ).ParseEventAction( szValue ); return true; }
					break;
			}
			pField.set?.Invoke( this, v );
			return true;
		}
		return false;
	}

	// ---- inputs ----

	/// <summary>The shim's Entity:Fire(input, param) (Lua, and the engine layer) is an input with a string parameter and no activator.</summary>
	protected override void AcceptInput( string input, string param )
	{
		var v = new variant_t();
		v.SetString( param );
		AcceptInput( input, null, null, v, 0 );
	}

	/// <summary>
	/// CBaseEntity::AcceptInput: the input of that name (case-insensitive) in the datadesc chain, the value converted to its field type;
	/// -> false when no class of the chain has it or the conversion fails.
	/// </summary>
	public virtual bool AcceptInput( string szInputName, Entity? pActivator, Entity? pCaller, variant_t Value, int outputID )
	{
		// loop through the data description list, restoring each data desc block
		for ( var dmap = GetDataDescMap(); dmap != null; dmap = dmap.baseMap )
		{
			// search through all the actions in the data description, looking for a match
			foreach ( var desc in dmap.dataDesc )
			{
				if ( (desc.flags & typedescription_t.FTYPEDESC_INPUT) == 0 ) continue;
				if ( !string.Equals( desc.externalName, szInputName, StringComparison.OrdinalIgnoreCase ) ) continue;

				// found a match
				g_EventQueue.DevMsg( $"({Cbase.F2( curtime )}) input {(pCaller != null ? pCaller.GetName() : "<NULL>")}: {GetDebugName()}.{szInputName}({Value})" );

				// convert the value if necessary
				if ( Value.FieldType() != desc.fieldType )
				{
					if ( !(Value.FieldType() == fieldtype_t.FIELD_VOID && desc.fieldType == fieldtype_t.FIELD_STRING) ) // allow empty strings
					{
						if ( !Value.Convert( desc.fieldType, gEntList ) )
						{
							// bad conversion
							g_EventQueue.DevMsg( $"!! ERROR: bad input/output link:\n!! {m_iClassname}({GetDebugName()},{szInputName}) doesn't match type from {(pCaller != null ? pCaller.GetClass() : "<null>")}({(pCaller != null ? pCaller.GetName() : "<null>")})" );
							return false;
						}
					}
				}

				// call the input handler, or if there is none just set the value
				if ( desc.inputFunc != null )
				{
					// Package the data into a struct for passing to the input handler.
					var data = new inputdata_t { pActivator = pActivator, pCaller = pCaller, value = Value, nOutputID = outputID };
					desc.inputFunc( this, data );
				}
				else if ( (desc.flags & typedescription_t.FTYPEDESC_KEY) != 0 )
				{
					// set the value directly
					desc.set?.Invoke( this, Value );
				}
				return true;
			}
		}

		g_EventQueue.DevMsg( $"unhandled input: ({szInputName}) -> ({m_iClassname},{GetDebugName()})" );
		return false;
	}

	public string GetDebugName() => GetEntityName().Length > 0 ? GetEntityName() : m_iClassname;

	public void InputKill( inputdata_t inputdata ) => UTIL_Remove( this );
	public void InputKillHierarchy( inputdata_t inputdata )
	{
		foreach ( var child in gEntList.Children( this ) ) child.InputKillHierarchy( inputdata );
		UTIL_Remove( this );
	}
	/// <summary>Called whenever the entity is 'Used'. This can be when a player hits use, or when an entity targets it without an output name (legacy entities)</summary>
	public void InputUse( inputdata_t inputdata ) => Use( inputdata.pActivator, inputdata.pCaller, inputdata.nOutputID, 0 );
	public void InputAlpha( inputdata_t inputdata ) => SetRenderColorA( Math.Clamp( inputdata.value.Int(), 0, 255 ) );
	/// <summary>Input handler for the entity color. Ignores alpha since that is handled by a separate input handler.</summary>
	public void InputColor( inputdata_t inputdata ) { var clr = inputdata.value.Color32(); SetRenderColor( clr.r, clr.g, clr.b ); }
	public void InputSetParent( inputdata_t inputdata ) => SetParent( inputdata.value.String(), inputdata.pActivator );
	public void InputClearParent( inputdata_t inputdata ) => base.SetParent( null );

	public void InputAddOutput( inputdata_t inputdata )
	{
		var sOutputName = inputdata.value.String();
		var sChar = sOutputName.IndexOf( ' ' );
		if ( sChar >= 0 )
		{
			// Now replace all the :'s in the string with ,'s. Has to be done this way because Hammer doesn't allow ,'s inside parameters.
			KeyValueSrc( sOutputName[..sChar], sOutputName[(sChar + 1)..].Replace( ':', ',' ) );
		}
		else
		{
			g_EventQueue.DevMsg( "AddOutput input fired with bad string. Format: <output name> <targetname>,<inputname>,<parameter>,<delay>,<max times to fire (-1 == infinite)>" );
		}
	}

	/// <summary>CBaseEntity::SetParent( string_t newParent, CBaseEntity *pActivator ): the first entity of that name.</summary>
	public void SetParent( string? newParent, Entity? pActivator )
	{
		var pParent = gEntList.FindEntityByName( null, newParent, null, pActivator );
		base.SetParent( pParent );
	}

	// ---- spawn ----

	/// <summary>
	/// DispatchSpawn (util.cpp): Spawn, as the map loader calls it after the keyvalues. -> -1 when Spawn removed the entity.
	/// GAP: the m_iGlobalname block (GlobalEntity_GetIndex / GLOBAL_DEAD / MakeDormant / GlobalEntity_Add) has no globalstate to read; no
	/// entity of sb_caexian sets "globalname".
	/// </summary>
	public int DispatchSpawn()
	{
		World.Enter();
		SpawnSrc();

		// Try to get the pointer again, in case the spawn function deleted the entity.
		if ( !IsValid() )
			return -1;

		return 0;
	}

	/// <summary>CBaseEntity::ParseMapData (baseentity_shared.cpp): handles keys and outputs from the BSP.</summary>
	public void ParseMapData( MapEntityData mapData )
	{
		// loop through all keys in the data block and pass the info back into the object
		foreach ( var kv in mapData.Pairs )
			KeyValueSrc( kv.Key, kv.Value );
	}

	/// <summary>CBaseEntity::PostConstructor: SetClassname( szClassname ).</summary>
	public void PostConstructor( string? szClassname )
	{
		if ( szClassname != null )
			m_iClassname = szClassname;
	}
	public virtual void Precache() { }
	public virtual void SpawnSrc() { }

	/// <summary>
	/// CBaseEntity::Activate, after every map entity has spawned: links the move parent named by "parentname" (SetParent( m_iParent, NULL )
	/// in CBaseEntity::Activate / InitHierarchy).
	/// </summary>
	public virtual void ActivateSrc()
	{
		if ( m_iParent != null ) SetParent( m_iParent, null );
	}

	public virtual int ObjectCaps() => 0;

	// ---- render and solidity: what the engine layer draws and collides (polled each frame) ----

	public void SetRenderColor( int r, int g, int b ) => m_clrRender = new color32( (byte)r, (byte)g, (byte)b, m_clrRender.a );
	public void SetRenderColorA( int a ) => m_clrRender = m_clrRender with { a = (byte)a };
	public void AddEffects( int nEffects ) => m_fEffects |= nEffects;
	// CBaseEntity::m_fFlags (const.h, the multiplayer layout GMod builds with: FL_CLIENT is 1<<8)
	public const int FL_CLIENT = 1 << 8, FL_NPC = 1 << 14, FL_DONTTOUCH = 1 << 23, FL_WORLDBRUSH = 1 << 25;
	public int m_fFlags;
	public int GetFlags() => m_fFlags;
	public void AddFlag( int flags ) => m_fFlags |= flags;
	public void RemoveFlag( int flagsToRemove ) => m_fFlags &= ~flagsToRemove;
	public void RemoveEffects( int nEffects ) => m_fEffects &= ~nEffects;
	public bool IsEffectActive( int nEffects ) => (m_fEffects & nEffects) != 0;
	public void SetSolidSrc( int val ) => m_nSolidType = val;
	public int GetSolid() => m_nSolidType;
	public void AddSolidFlags( int flags ) { m_usSolidFlags |= flags; SetTrigger( IsSolidFlagSet( FSOLID_TRIGGER ) ); }
	public void RemoveSolidFlags( int flags ) { m_usSolidFlags &= ~flags; SetTrigger( IsSolidFlagSet( FSOLID_TRIGGER ) ); }
	/// <summary>CBaseEntity::PhysicsTouchTriggers: relinks the touches. The shim's touch probe finds new ones on the next tick; a trigger that lost
	/// FSOLID_TRIGGER drops its touch links now, each with EndTouch, as the engine does.</summary>
	public void PhysicsTouchTriggers()
	{
		if ( !IsSolidFlagSet( FSOLID_TRIGGER ) ) EndAllTouches();
	}
	public bool IsSolidFlagSet( int flags ) => (m_usSolidFlags & flags) != 0;
	// Collision_Group_t (const.h)
	public const int COLLISION_GROUP_NONE = 0, COLLISION_GROUP_DEBRIS = 1, COLLISION_GROUP_DEBRIS_TRIGGER = 2, COLLISION_GROUP_INTERACTIVE_DEBRIS = 3,
		COLLISION_GROUP_INTERACTIVE = 4, COLLISION_GROUP_PLAYER = 5, COLLISION_GROUP_BREAKABLE_GLASS = 6, COLLISION_GROUP_VEHICLE = 7,
		COLLISION_GROUP_PLAYER_MOVEMENT = 8, COLLISION_GROUP_NPC = 9, COLLISION_GROUP_IN_VEHICLE = 10, COLLISION_GROUP_WEAPON = 11,
		COLLISION_GROUP_VEHICLE_CLIP = 12, COLLISION_GROUP_PROJECTILE = 13, COLLISION_GROUP_DOOR_BLOCKER = 14, COLLISION_GROUP_PASSABLE_DOOR = 15,
		COLLISION_GROUP_DISSOLVING = 16, COLLISION_GROUP_PUSHAWAY = 17, COLLISION_GROUP_NPC_ACTOR = 18, COLLISION_GROUP_NPC_SCRIPTED = 19;
	// shareddefs.h
	public const int DMG_GENERIC = 0, DMG_CRUSH = 1 << 0;
	/// <summary>CBaseEntity::GetRootMoveParent (baseentity_shared.cpp): the top of the move-parent chain; the chain stops at a parent that is no map entity.</summary>
	public CBaseEntity GetRootMoveParent()
	{
		CBaseEntity pEntity = this;
		var pParent = pEntity.GetParent() as CBaseEntity;
		while ( pParent != null )
		{
			pEntity = pParent;
			pParent = pEntity.GetParent() as CBaseEntity;
		}
		return pEntity;
	}
	// shareddefs.h
	public const int DAMAGE_NO = 0, DAMAGE_EVENTS_ONLY = 1, DAMAGE_YES = 2, DAMAGE_AIM = 3;
	public int m_takedamage;
	/// <summary>A hit from the shim (Entity:TakeDamage on an entity without Backing) enters CBaseEntity::TakeDamage.</summary>
	public override void OnTakeDamage( DamageInfo dmg ) => TakeDamageSrc( dmg );
	/// <summary>CBaseEntity::TakeDamage (baseentity.cpp). GAP: PassesDamageFilter (no damagefilter on this map's entities), g_pGameRules->AllowDamage,
	/// the physics-callback deferral, the attacker/receiver damage scales (1 outside the game rules) and the VScript OnTakeDamage hook are not translated.</summary>
	public int TakeDamageSrc( DamageInfo info ) => OnTakeDamageSrc( info );
	/// <summary>CBaseEntity::OnTakeDamage (baseentity.cpp). The attack direction and damage forces only move MOVETYPE_VPHYSICS/WALK/STEP entities, none of which is a map entity here.</summary>
	public virtual int OnTakeDamageSrc( DamageInfo info )
	{
		if ( m_takedamage == DAMAGE_NO ) return 0;

		if ( m_takedamage != DAMAGE_EVENTS_ONLY )
		{
			// do the damage
			m_iHealth = (int)(m_iHealth - info.GetDamage());
			if ( m_iHealth <= 0 )
			{
				Event_Killed( info );
				return 0;
			}
		}

		return 1;
	}
	public virtual void Event_Killed( DamageInfo info )
	{
		m_takedamage = DAMAGE_NO;
		UTIL_Remove( this );
	}
	/// <summary>pOther->TakeDamage( CTakeDamageInfo( this, this, flDamage, bitsDamageType ) ): a scripted entity gets the full info, an engine-backed one the amount.</summary>
	public void TakeDamageInfoFrom( Entity pOther, float flDamage, int bitsDamageType )
	{
		if ( pOther.Backing == null ) { pOther.OnTakeDamage( new DamageInfo { Damage = flDamage, Attacker = this, Inflictor = this, DamageType = bitsDamageType } ); return; }
		pOther.TakeDamage( flDamage, this, this ); // GAP: the S&box damage call carries no Source damage type
	}
	/// <summary>CCollisionProperty::IsSolid: a solid type and no FSOLID_NOT_SOLID.</summary>
	public bool IsSolid() => m_nSolidType != SOLID_NONE && (m_usSolidFlags & FSOLID_NOT_SOLID) == 0;
	public void SetMoveTypeSrc( int val ) => m_MoveType = val;
	public int GetMoveTypeSrc() => m_MoveType;
	/// <summary>GetModelName(): the brush model "*N" the engine layer stands under the entity.</summary>
	public string? GetModelName() => m_ModelName;

	// ---- collision bounds (CCollisionProperty): the brush model's dmodel_t bounds, in the entity's space ----

	public Vec3 m_vecMins, m_vecMaxs;

	/// <summary>CBaseEntity::SetModel( szModelName ): a brush model "*N" takes the bounds of dmodel_t N (modelinfo->GetModelBounds).</summary>
	public void SetModel( string? szModelName )
	{
		m_ModelName = szModelName;
		if ( szModelName != null && szModelName.StartsWith( '*' ) && int.TryParse( szModelName.AsSpan( 1 ), out var n ) && n >= 0 && n < gEntList.BrushModels.Count )
		{
			m_vecMins = gEntList.BrushModels[n].Mins;
			m_vecMaxs = gEntList.BrushModels[n].Maxs;
		}
	}
	public Vec3 OBBMins() => m_vecMins;
	public Vec3 OBBMaxs() => m_vecMaxs;
	public Vec3 OBBSize() => m_vecMaxs - m_vecMins;
	/// <summary>CCollisionProperty::WorldToCollisionSpace: collision space is the entity's abs origin and angles (SOLID_BSP / SOLID_VPHYSICS).</summary>
	public Vec3 WorldToCollisionSpace( Vec3 vecWorld ) => SourceMath.VectorRotate( vecWorld - GetAbsOrigin(), SourceMath.MatrixInvert( SourceMath.AngleMatrix( GetAbsAngles() ) ) );
	public Vec3 CollisionToWorldSpace( Vec3 vecLocal ) => SourceMath.Rotate( vecLocal, GetAbsAngles() ) + GetAbsOrigin();
	/// <summary>CCollisionProperty::CalcNearestPoint: the point of the bounds nearest to a world point.</summary>
	public void CalcNearestPoint( Vec3 vecWorldPt, out Vec3 pVecNearestWorldPt )
	{
		var localPt = WorldToCollisionSpace( vecWorldPt );
		var localClosestPt = new Vec3( Math.Clamp( localPt.X, m_vecMins.X, m_vecMaxs.X ), Math.Clamp( localPt.Y, m_vecMins.Y, m_vecMaxs.Y ), Math.Clamp( localPt.Z, m_vecMins.Z, m_vecMaxs.Z ) );
		pVecNearestWorldPt = CollisionToWorldSpace( localClosestPt );
	}
	public Vec3 WorldSpaceCenter() => CollisionToWorldSpace( (m_vecMins + m_vecMaxs) * 0.5 );

	/// <summary>CBaseEntity::Teleport( newPosition, newAngles, newVelocity ).</summary>
	public virtual void Teleport( Vec3? newPosition, Ang? newAngles, Vec3? newVelocity )
	{
		if ( newPosition is { } p ) SetAbsOrigin( p );
		if ( newAngles is { } a ) SetAbsAngles( a );
		if ( newVelocity is { } v ) SetAbsVelocity( v );
	}

	/// <summary>CBaseEntity::HasTarget.</summary>
	public bool HasTarget( string? targetname )
	{
		if ( !string.IsNullOrEmpty( targetname ) && !string.IsNullOrEmpty( m_target ) ) return string.Equals( targetname, m_target, StringComparison.Ordinal );
		else return false;
	}

	/// <summary>A master (FCAP_MASTER, multisource) says whether it lets the activator through.</summary>
	public virtual bool IsTriggered( Entity? pActivator ) => true;

	/// <summary>UTIL_IsMasterTriggered (util.cpp).</summary>
	public bool UTIL_IsMasterTriggered( string? sMaster, Entity? pActivator )
	{
		if ( !string.IsNullOrEmpty( sMaster ) )
		{
			var pMaster = gEntList.FindEntityByName( null, sMaster, null, pActivator );
			if ( pMaster != null && (pMaster.ObjectCaps() & FCAP_MASTER) != 0 ) return pMaster.IsTriggered( pActivator );
			g_EventQueue.DevMsg( "Master was null or not a master!" );
		}
		// if this isn't a master entity, just say yes.
		return true;
	}

	/// <summary>UTIL_ValidateSoundName (util.cpp).</summary>
	public static void UTIL_ValidateSoundName( ref string? name, string defaultStr )
	{
		if ( string.IsNullOrEmpty( name ) || string.Equals( name, "0", StringComparison.OrdinalIgnoreCase ) ) name = defaultStr;
	}
	/// <summary>PrecacheScriptSound: the engine layer resolves a game sound or wave when it plays it.</summary>
	public static void PrecacheScriptSound( string? name ) { }
	/// <summary>PrecacheMaterial: the client system loads the material (converted to gmod/materials/&lt;name&gt;.png) when it first draws it.</summary>
	public static void PrecacheMaterial( string? name ) { }

	/// <summary>Blocked by an entity while pushing (PerformPush). GAP: never called, see the file header.</summary>
	public virtual void StartBlocked( Entity pOther ) { }
	public virtual void Blocked( Entity pOther ) => m_pfnBlocked?.Invoke( pOther );
	public virtual void EndBlocked() { }

	// ---- pose: no move parent is a world pose; with one, the local origin and angles are relative to it ----

	public Vec3 GetLocalOrigin() => GetParent() is { } p && IsAttached ? LocalPose().Pos : GetPos();
	public Ang GetLocalAngles() => GetParent() is { } p && IsAttached ? LocalPose().Ang : GetAngles();
	public void SetLocalOrigin( Vec3 v ) { if ( GetParent() is { } p && IsAttached ) SetLocalPose( p, v, LocalPose().Ang ); else SetPos( v ); }
	public void SetLocalAngles( Ang a ) { if ( GetParent() is { } p && IsAttached ) SetLocalPose( p, LocalPose().Pos, a ); else SetAngles( a ); }
	public Vec3 GetAbsOrigin() => GetPos();
	public Ang GetAbsAngles() => GetAngles();
	public void SetAbsOrigin( Vec3 v ) => SetPos( v );
	public void SetAbsAngles( Ang a ) => SetAngles( a );
	/// <summary>UTIL_SetOrigin( this, vec ): the local origin.</summary>
	public void UTIL_SetOrigin( Vec3 vecOrigin ) => SetLocalOrigin( vecOrigin );
	public Vec3 GetLocalVelocity() => m_vecVelocity;
	public void SetLocalVelocity( Vec3 v ) => m_vecVelocity = v;
	public void SetAbsVelocity( Vec3 v ) => m_vecVelocity = v;
	public Ang GetLocalAngularVelocity() => m_vecAngVelocity;
	public void SetLocalAngularVelocity( Ang a ) => m_vecAngVelocity = a;

	// ---- think ----

	/// <summary>thinkfunc_t: a think context (SetContextThink).</summary>
	sealed class thinkfunc_t { public Action? m_pfnThink; public string m_iszContext = ""; public int m_nNextThinkTick; public float m_flLastThinkTime; }
	readonly List<thinkfunc_t> m_aThinkFunctions = new();
	public const int NO_THINK_CONTEXT = -1;
	int m_nNextThinkTick = (int)TICK_NEVER_THINK;
	float m_flLastThinkTime;

	/// <summary>TICK_INTERVAL: the server tick of the world.</summary>
	public float TICK_INTERVAL => (float)World.Wire.TickInterval;
	/// <summary>TIME_TO_TICKS( dt ): ( (int)( 0.5f + (float)(dt) / TICK_INTERVAL ) ).</summary>
	public int TIME_TO_TICKS( float dt ) => (int)(0.5f + dt / TICK_INTERVAL);
	/// <summary>gpGlobals->tickcount: the tick of curtime (the shim's clock is a time, its ticks are counted from it).</summary>
	public int tickcount => TIME_TO_TICKS( curtime );

	public void SetThink( Action? fn ) => m_pfnThink = fn;
	public void SetTouch( Action<Entity>? fn ) => m_pfnTouch = fn;
	public void SetUse( Action<Entity?, Entity?, int, float>? fn ) => m_pfnUse = fn;
	public void SetMoveDone( Action? fn ) => m_pfnMoveDone = fn;
	public void SetBlocked( Action<Entity>? fn ) => m_pfnBlocked = fn;

	int GetIndexForThinkContext( string szContext )
	{
		for ( int i = 0; i < m_aThinkFunctions.Count; i++ )
			if ( string.Equals( m_aThinkFunctions[i].m_iszContext, szContext, StringComparison.OrdinalIgnoreCase ) ) return i;
		return NO_THINK_CONTEXT;
	}

	int RegisterThinkContext( string szContext )
	{
		int iIndex = GetIndexForThinkContext( szContext );
		if ( iIndex != NO_THINK_CONTEXT ) return iIndex;
		// Make a new think func
		m_aThinkFunctions.Add( new thinkfunc_t { m_pfnThink = null, m_nNextThinkTick = 0, m_iszContext = szContext } );
		// Insert it into our list
		return m_aThinkFunctions.Count - 1;
	}

	/// <summary>SetContextThink( func, thinkTime, szContext ) -> ThinkSet + SetNextThink of the context.</summary>
	public void SetContextThink( Action? func, float thinkTime, string szContext )
	{
		// Find the think function in our list, and if we couldn't find it, register it
		int iIndex = GetIndexForThinkContext( szContext );
		if ( iIndex == NO_THINK_CONTEXT ) iIndex = RegisterThinkContext( szContext );
		m_aThinkFunctions[iIndex].m_pfnThink = func;
		if ( thinkTime != 0 )
		{
			int thinkTick = (thinkTime == TICK_NEVER_THINK) ? (int)TICK_NEVER_THINK : TIME_TO_TICKS( thinkTime );
			m_aThinkFunctions[iIndex].m_nNextThinkTick = thinkTick;
		}
	}

	/// <summary>SetNextThink( thinkTime, szContext ).</summary>
	public void SetNextThink( float thinkTime, string? szContext = null )
	{
		int thinkTick = (thinkTime == TICK_NEVER_THINK) ? (int)TICK_NEVER_THINK : TIME_TO_TICKS( thinkTime );
		if ( szContext == null )
		{
			// Old system
			m_nNextThinkTick = thinkTick;
			return;
		}
		// Find the think function in our list, and if we couldn't find it, register it
		int iIndex = GetIndexForThinkContext( szContext );
		if ( iIndex == NO_THINK_CONTEXT ) iIndex = RegisterThinkContext( szContext );
		m_aThinkFunctions[iIndex].m_nNextThinkTick = thinkTick;
	}

	/// <summary>GetNextThink( szContext ).</summary>
	public float GetNextThink( string? szContext = null )
	{
		if ( szContext == null )
		{
			if ( m_nNextThinkTick == (int)TICK_NEVER_THINK ) return TICK_NEVER_THINK;
			// Old system
			return TICK_INTERVAL * m_nNextThinkTick;
		}
		int iIndex = GetIndexForThinkContext( szContext );
		if ( iIndex == NO_THINK_CONTEXT ) return TICK_NEVER_THINK;
		if ( m_aThinkFunctions[iIndex].m_nNextThinkTick == (int)TICK_NEVER_THINK ) return TICK_NEVER_THINK;
		return TICK_INTERVAL * m_aThinkFunctions[iIndex].m_nNextThinkTick;
	}

	public float GetLastThink( string? szContext = null )
	{
		if ( szContext == null ) return m_flLastThinkTime;
		int iIndex = GetIndexForThinkContext( szContext );
		return iIndex == NO_THINK_CONTEXT ? 0 : m_aThinkFunctions[iIndex].m_flLastThinkTime;
	}

	public float GetLocalTime() => m_flLocalTime;

	/// <summary>CBaseEntity::Think: the function SetThink gave.</summary>
	public virtual void ThinkSrc() => m_pfnThink?.Invoke();
	/// <summary>The shim's ENT:Think is not used: the entity thinks from <see cref="EngineTick"/> (PhysicsRunThink).</summary>
	public override bool Think() => true;

	public virtual void MoveDone() => m_pfnMoveDone?.Invoke();

	/// <summary>CBaseEntity::SetMoveDoneTime( flDelay ): MoveDone runs flDelay seconds of local time from now; below 0 never.</summary>
	public void SetMoveDoneTime( float flDelay ) => m_flMoveDoneTime = flDelay >= 0 ? GetLocalTime() + flDelay : -1;
	/// <summary>GetMoveDoneTime: the local time left until MoveDone, -1 when none is set.</summary>
	public float GetMoveDoneTime() => m_flMoveDoneTime >= 0 ? m_flMoveDoneTime - GetLocalTime() : -1;

	/// <summary>One server frame of the entity: Physics_RunThinkFunctions -> PhysicsSimulate by movetype.</summary>
	public override void EngineTick( double dt )
	{
		World.Enter();
		if ( m_MoveType == MOVETYPE_PUSH ) PhysicsPusher();
		else PhysicsRunThink(); // PhysicsNone
	}

	/// <summary>CBaseEntity::PhysicsRunThink( THINK_FIRE_ALL_FUNCTIONS ): the base think, then each context. -> false when the entity was removed.</summary>
	bool PhysicsRunThink()
	{
		bool bAlive = PhysicsRunSpecificThink( -1, ThinkSrc );
		if ( !bAlive ) return false;

		// Fire the rest of 'em
		for ( int i = 0; i < m_aThinkFunctions.Count; i++ )
		{
			bAlive = PhysicsRunSpecificThink( i, m_aThinkFunctions[i].m_pfnThink );
			if ( !bAlive ) return false;
		}
		return bAlive;
	}

	/// <summary>CBaseEntity::PhysicsRunSpecificThink.</summary>
	bool PhysicsRunSpecificThink( int nContextIndex, Action? thinkFunc )
	{
		int thinktick = nContextIndex < 0 ? m_nNextThinkTick : m_aThinkFunctions[nContextIndex].m_nNextThinkTick;
		if ( thinktick <= 0 || thinktick > tickcount ) return true;

		if ( nContextIndex < 0 ) m_nNextThinkTick = (int)TICK_NEVER_THINK;
		else m_aThinkFunctions[nContextIndex].m_nNextThinkTick = (int)TICK_NEVER_THINK;
		thinkFunc?.Invoke(); // PhysicsDispatchThink
		if ( nContextIndex < 0 ) m_flLastThinkTime = curtime;
		else if ( nContextIndex < m_aThinkFunctions.Count ) m_aThinkFunctions[nContextIndex].m_flLastThinkTime = curtime;

		// Return whether entity is still valid
		return IsValid();
	}

	/// <summary>CBaseEntity::PhysicsPusher (physics_main.cpp).</summary>
	void PhysicsPusher()
	{
		// regular thinking
		if ( !PhysicsRunThink() ) return;

		float movetime = GetMoveDoneTime();
		if ( movetime > frametime ) movetime = frametime;

		PerformPush( movetime );
	}

	/// <summary>CBaseEntity::PerformPush without the blocker bookkeeping (GAP, see the file header).</summary>
	void PerformPush( float movetime )
	{
		if ( movetime > 0 )
		{
			if ( GetLocalAngularVelocity() != Ang.Zero )
			{
				if ( GetLocalVelocity() != Vec3.Zero )
				{
					// NOTE: Both PhysicsPushRotate + PhysicsPushMove will attempt to advance local time. Choose the one that's the greater of the two from push + move
					float flInitialLocalTime = m_flLocalTime;

					// moving and rotating, so rotate first, then move
					PhysicsPushRotate( movetime );
					float flRotateLocalTime = m_flLocalTime;

					// Reset the local time to what it was before we rotated
					m_flLocalTime = flInitialLocalTime;
					PhysicsPushMove( movetime );
					if ( m_flLocalTime < flRotateLocalTime ) m_flLocalTime = flRotateLocalTime;
				}
				else
				{
					// only rotating
					PhysicsPushRotate( movetime );
				}
			}
			else
			{
				// only moving
				PhysicsPushMove( movetime );
			}
		}

		// move done is handled by physics if it has any (VPhysicsUpdatePusher, the same test on the shadow's time); GAP: no shadow, the
		// non vphysics path below runs for every pusher
		if ( m_flMoveDoneTime <= m_flLocalTime && m_flMoveDoneTime > 0 )
		{
			SetMoveDoneTime( -1 );
			MoveDone();
		}
	}

	/// <summary>PhysicsPushMove: the local origin advances by the velocity, local time by movetime.</summary>
	void PhysicsPushMove( float movetime )
	{
		m_flLocalTime += movetime;
		SetLocalOrigin( GetLocalOrigin() + GetLocalVelocity() * movetime );
	}

	/// <summary>PhysicsPushRotate: the local angles advance by the angular velocity, local time by movetime.</summary>
	void PhysicsPushRotate( float movetime )
	{
		m_flLocalTime += movetime;
		SetLocalAngles( GetLocalAngles() + GetLocalAngularVelocity() * movetime );
	}

	// ---- touch and use ----

	public override void StartTouch( Entity pOther ) { }
	public override void Touch( Entity pOther ) => m_pfnTouch?.Invoke( pOther );
	public override void EndTouch( Entity pOther ) { }

	/// <summary>CBaseEntity::Use( pActivator, pCaller, useType, value ): the function SetUse gave.</summary>
	public virtual void Use( Entity? pActivator, Entity? pCaller, int useType, float value ) => m_pfnUse?.Invoke( pActivator, pCaller, useType, value );
	/// <summary>The shim's ENT:Use(ply) (a player pressing +use on the entity): CBasePlayer::PlayerUse -> Use( pPlayer, pPlayer, USE_ON / USE_TOGGLE ).</summary>
	public override void Use( Entity? ply ) => Use( ply, ply, (ObjectCaps() & FCAP_ONOFF_USE) != 0 ? USE_ON : USE_TOGGLE, 0 );

	// ---- sounds and removal ----

	/// <summary>CBaseEntity::EmitSound( filter, iEntIndex, ep ): the engine layer plays (or with SND_STOP stops) it at the entity, or at
	/// ep.m_pOrigin; a game sound script entry or a wave (CEventQueue.OnSound).</summary>
	public void EmitSound( EmitSound_t ep ) => g_EventQueue.RaiseSound( this, ep );
	/// <summary>CBaseEntity::EmitSound( soundname ).</summary>
	public void EmitSoundSrc( string? soundname ) { if ( !string.IsNullOrEmpty( soundname ) ) EmitSound( new EmitSound_t { m_pSoundName = soundname } ); }
	/// <summary>CBaseEntity::StopSound( iEntIndex, iChannel, pSample ).</summary>
	public void StopSound( int iChannel, string? pSample )
	{
		if ( !string.IsNullOrEmpty( pSample ) ) EmitSound( new EmitSound_t { m_nChannel = iChannel, m_pSoundName = pSample, m_nFlags = EmitSound_t.SND_STOP } );
	}
	public void StopSoundSrc( string? soundname ) => StopSound( EmitSound_t.CHAN_AUTO, soundname );

	/// <summary>UTIL_Remove.</summary>
	/// <summary>CBaseEntity::UpdateOnRemove: called by the shim's ENT:OnRemove when the entity goes away.</summary>
	public override void OnRemove() => UpdateOnRemove();
	public virtual void UpdateOnRemove() { }

	/// <summary>CBaseEntity::GetNextTarget (baseentity.cpp)</summary>
	public CBaseEntity? GetNextTarget()
	{
		if ( string.IsNullOrEmpty( m_target ) )
			return null;
		return gEntList.FindEntityByName( null, m_target );
	}
	public static void UTIL_Remove( CBaseEntity e ) { if ( e.IsValid() ) e.Remove(); }

	/// <summary>CBaseEntity::NameMatchesComplex.</summary>
	public bool NameMatches( string pszNameOrWildcard )
	{
		if ( string.Equals( "!player", pszNameOrWildcard, StringComparison.OrdinalIgnoreCase ) ) return IsPlayer();
		return NamesMatch( pszNameOrWildcard, GetEntityName().Length > 0 ? GetEntityName() : null );
	}
	public bool ClassMatches( string pszClassOrWildcard ) => NamesMatch( pszClassOrWildcard, m_iClassname );

	/// <summary>NamesMatch: case-insensitive (ascii), a trailing * matches the rest.</summary>
	/// <summary>FStrEq (util.h): sz1 == sz2 || V_stricmp( sz1, sz2 ) == 0.</summary>
	public static bool FStrEq( string? sz1, string? sz2 ) => ReferenceEquals( sz1, sz2 ) || string.Equals( sz1, sz2, StringComparison.OrdinalIgnoreCase );
	/// <summary>FClassnameIs( pEntity, szClassname ) (util.h).</summary>
	public static bool FClassnameIs( CBaseEntity pEntity, string szClassname ) => FStrEq( pEntity.GetClassname(), szClassname );
	public static bool NamesMatch( string? pszQuery, string? nameToMatch )
	{
		if ( nameToMatch == null ) return pszQuery == null || pszQuery.Length == 0 || pszQuery[0] == '*';
		pszQuery ??= "";
		int n = 0, q = 0;
		while ( n < nameToMatch.Length && q < pszQuery.Length )
		{
			char cName = nameToMatch[n], cQuery = pszQuery[q];
			// simple ascii case conversion
			if ( cName == cQuery ) { }
			else if ( cName >= 'A' && cName <= 'Z' && cName - 'A' + 'a' == cQuery ) { }
			else if ( cName >= 'a' && cName <= 'z' && cName - 'a' + 'A' == cQuery ) { }
			else break;
			++n; ++q;
		}
		if ( q == pszQuery.Length && n == nameToMatch.Length ) return true;
		// @TODO (toml 03-18-03): Perhaps support real wildcards. Right now, only thing supported is trailing *
		if ( q < pszQuery.Length && pszQuery[q] == '*' ) return true;
		return false;
	}
}

/// <summary>EmitSound_t (soundinfo / IEngineSound::EmitSound arguments) with the soundflags.h constants it uses.</summary>
public sealed class EmitSound_t
{
	public const int CHAN_REPLACE = -1, CHAN_AUTO = 0, CHAN_WEAPON = 1, CHAN_VOICE = 2, CHAN_ITEM = 3, CHAN_BODY = 4, CHAN_STREAM = 5, CHAN_STATIC = 6;
	public const int SND_NOFLAGS = 0, SND_CHANGE_VOL = 1 << 0, SND_CHANGE_PITCH = 1 << 1, SND_STOP = 1 << 2, SND_SPAWNING = 1 << 3, SND_DELAY = 1 << 4,
		SND_STOP_LOOPING = 1 << 5, SND_SPEAKER = 1 << 6, SND_SHOULDPAUSE = 1 << 7;
	public const int SNDLVL_NONE = 0, SNDLVL_NORM = 75, PITCH_NORM = 100;
	public const float VOL_NORM = 1.0f;

	public int m_nChannel = CHAN_AUTO;
	public string m_pSoundName = "";
	public float m_flVolume = VOL_NORM;
	public int m_SoundLevel = SNDLVL_NORM;
	public int m_nFlags = SND_NOFLAGS;
	public int m_nPitch = PITCH_NORM;
	/// <summary>Where it sounds; null is at the entity.</summary>
	public Vec3? m_pOrigin;
	public float m_flSoundTime;
}

/// <summary>CGlobalEntityList (entitylist.cpp): the lookups the I/O system does over the map entities of a world.</summary>
public sealed class CGlobalEntityList
{
	readonly GmodWorld world;
	public CGlobalEntityList( GmodWorld w ) { world = w; }

	/// <summary>The model lump of the loaded map (MapEntities.ParseBrushModels): what SetModel( "*N" ) reads the bounds from.</summary>
	public List<MapEntities.BrushModel> BrushModels = new();

	IEnumerable<CBaseEntity> All()
	{
		foreach ( var e in world.All ) if ( e is CBaseEntity c && c.IsValid() ) yield return c;
	}

	List<CBaseEntity> Snapshot() => new( All() );

	/// <summary>FindEntityByName: the next map entity after pStartEntity whose name matches (a "!" name is procedural, one match).</summary>
	public CBaseEntity? FindEntityByName( CBaseEntity? pStartEntity, string? szName, Entity? pSearchingEntity = null, Entity? pActivator = null, Entity? pCaller = null )
	{
		if ( string.IsNullOrEmpty( szName ) ) return null;

		if ( szName[0] == '!' )
		{
			// Avoid an infinite loop, only find one match per procedural search!
			if ( pStartEntity == null ) return FindEntityProcedural( szName, pSearchingEntity, pActivator, pCaller ) as CBaseEntity;
			return null;
		}

		var list = Snapshot();
		int i = pStartEntity != null ? list.IndexOf( pStartEntity ) + 1 : 0;
		if ( pStartEntity != null && i == 0 ) return null;
		for ( ; i < list.Count; i++ )
		{
			var ent = list[i];
			if ( ent.GetEntityName().Length == 0 ) continue;
			if ( ent.NameMatches( szName ) ) return ent;
		}
		return null;
	}

	/// <summary>FindEntityProcedural: !player, !pvsplayer, !activator, !caller, !picker, !self.</summary>
	public Entity? FindEntityProcedural( string szName, Entity? pSearchingEntity, Entity? pActivator, Entity? pCaller )
	{
		// Check for the name escape character.
		if ( szName[0] == '!' )
		{
			var pName = szName[1..];
			// It is a procedural name, look for the ones we understand.
			if ( CBaseEntity.FStrEq( pName, "player" ) || CBaseEntity.FStrEq( pName, "pvsplayer" ) || CBaseEntity.FStrEq( pName, "picker" ) ) return UTIL_PlayerByIndex( 1 ); // GAP: !pvsplayer / !picker as player 1
			if ( CBaseEntity.FStrEq( pName, "activator" ) ) return pActivator;
			if ( CBaseEntity.FStrEq( pName, "caller" ) ) return pCaller;
			if ( CBaseEntity.FStrEq( pName, "self" ) ) return pSearchingEntity;
			world.Wire.Log?.Invoke( $"Invalid entity search name {szName}" );
		}
		return null;
	}

	Entity? UTIL_PlayerByIndex( int i )
	{
		var p = System.Linq.Enumerable.ToList( world.Game.GetAllPlayers() );
		return p.Count >= i ? world.Wrap( p[i - 1] ) : null;
	}

	/// <summary>FindEntityByClassnameWithin( pStartEntity, szName, vecSrc, flRadius ) (entitylist.cpp): the next entity of the class within the radius.</summary>
	public CBaseEntity? FindEntityByClassnameWithin( CBaseEntity? pStartEntity, string szName, Vec3 vecSrc, float flRadius )
	{
		//
		// Check for matching class names within the search radius.
		//
		CBaseEntity? pEntity = pStartEntity;
		float flMaxDist2 = flRadius * flRadius;
		if ( flMaxDist2 == 0 )
		{
			return FindEntityByClassname( pEntity, szName );
		}

		while ( (pEntity = FindEntityByClassname( pEntity, szName )) != null )
		{
			float flDist2 = (float)SourceMath.DistToSqr( pEntity.GetAbsOrigin(), vecSrc );

			if ( flMaxDist2 > flDist2 )
			{
				return pEntity;
			}
		}

		return null;
	}

	/// <summary>FindEntityGeneric (entitylist.cpp): by name, then by classname.</summary>
	public CBaseEntity? FindEntityGeneric( CBaseEntity? pStartEntity, string szName, CBaseEntity? pSearchingEntity = null, CBaseEntity? pActivator = null, CBaseEntity? pCaller = null )
	{
		CBaseEntity? pEntity = FindEntityByName( pStartEntity, szName, pSearchingEntity, pActivator, pCaller );
		if ( pEntity == null )
			pEntity = FindEntityByClassname( pStartEntity, szName );
		return pEntity;
	}

	/// <summary>FindEntityByClassname: the next map entity after pStartEntity whose class matches.</summary>
	public CBaseEntity? FindEntityByClassname( CBaseEntity? pStartEntity, string szName )
	{
		var list = Snapshot();
		int i = pStartEntity != null ? list.IndexOf( pStartEntity ) + 1 : 0;
		if ( pStartEntity != null && i == 0 ) return null;
		for ( ; i < list.Count; i++ ) if ( list[i].ClassMatches( szName ) ) return list[i];
		return null;
	}

	/// <summary>The move children of an entity (FirstMoveChild / NextMovePeer).</summary>
	public List<CBaseEntity> Children( CBaseEntity parent )
	{
		var l = new List<CBaseEntity>();
		foreach ( var e in All() ) if ( e.GetParent() == parent ) l.Add( e );
		return l;
	}
}

// baseentity.h: entities that exist only on the server
public class CServerOnlyEntity : CBaseEntity
{
	// CServerOnlyEntity() : CBaseEntity( true ) {} (no edict; the shim has no networking split)

	public override int ObjectCaps() => (base.ObjectCaps() & ~FCAP_ACROSS_TRANSITION);
}

// Has only a position, no size
public class CServerOnlyPointEntity : CServerOnlyEntity
{
	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		if ( FStrEq( szKeyName, "mins" ) || FStrEq( szKeyName, "maxs" ) )
		{
			g_EventQueue.DevMsg( $"Warning! Can't specify mins/maxs for point entities! ({GetClassname()})" );
			return true;
		}

		return base.KeyValueSrc( szKeyName, szValue );
	}
}

// This is the base class for logical entities
public class CLogicalEntity : CServerOnlyEntity
{
	public override bool KeyValueSrc( string szKeyName, string szValue )
	{
		if ( FStrEq( szKeyName, "mins" ) || FStrEq( szKeyName, "maxs" ) )
		{
			g_EventQueue.DevMsg( $"Warning! Can't specify mins/maxs for point entities! ({GetClassname()})" );
			return true;
		}

		return base.KeyValueSrc( szKeyName, szValue );
	}
}
