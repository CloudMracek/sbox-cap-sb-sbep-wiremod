using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Horizon;

/// <summary>ENT.KawooshTypes[..].KawooshData: the vortex of the stargate_kawoosh effect.</summary>
public sealed class KawooshDataTable
{
	public double Time, Size, GrowCoefficient, Length, Density, Radius, Roll, RollS;
}

/// <summary>One entry of ENT.KawooshTypes.</summary>
public sealed class KawooshType
{
	public int ID;
	/// <summary>BackKawooshTime (movie only)</summary>
	public double? BackKawooshTime;
	/// <summary>KawooshDmg = {radius_mul,kawoosh_hurt_times,kawoosh_hurt_destroy_time}</summary>
	public double[] KawooshDmg = new double[3];
	public KawooshDataTable KawooshData = new();
}

/// <summary>
/// lua/entities/event_horizon/shared.lua. ENT.Type = "anim", ENT.Base = "base_anim". Both realms include it (init.lua: include("shared.lua"),
/// cl_init.lua: include("shared.lua")), so it is the base class of the server entity <see cref="EventHorizonEntity"/> and of the client entity
/// <see cref="EventHorizonCl"/>. The init.lua part is in EventHorizonInit.cs, the modules in EventHorizonTeleport.cs / EventHorizonBullets.cs /
/// EventHorizonCollision.cs, the cl_init.lua part in EventHorizonCl.cs. The server class is called EventHorizonEntity because
/// Wire.Cap.Stargate.EventHorizon is the native simulation the cutover replaces.
/// </summary>
public abstract class EventHorizonShared : Entity
{
	public string Author = "aVoN";
	public string WireDebugName = "Eventhorizon";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	//################# EH Types @ AlexALX ###############

	public readonly Dictionary<string, KawooshType> KawooshTypes = new()
	{
		["sg1"] = new KawooshType
		{
			ID = 1,
			KawooshDmg = new[] { 1.0 / 3, 12, 1.5 }, // {radius_mul,kawoosh_hurt_times,kawoosh_hurt_destroy_time}
			KawooshData = new KawooshDataTable
			{
				Time = 1.6, // Time to draw the vortex
				Size = 4, // Base or startsize
				GrowCoefficient = 3.5, // Size multiplier, how much bigger particles at the end of the kawoosh are compaired to the base
				Length = 500, //Units long? 385.826 inches/second is gravity
				Density = 500, // Amount of particles
				Radius = 55, //Radius of the kawooshes cyclinder... how "fat" the kawoosh is overall.. if that makes any sense
				Roll = 0, //Roll, how much roll each particle has at start
				RollS = 1.0, //Roll Speed
			},
		},
		["movie"] = new KawooshType
		{
			ID = 2,
			BackKawooshTime = 2.0,
			KawooshDmg = new[] { 1.0 / 3, 16, 2.0 },
			KawooshData = new KawooshDataTable
			{
				Time = 2.1, // Time to draw the vortex
				Size = 4, // Base or startsize
				GrowCoefficient = 3.5, // Size multiplier, how much bigger particles at the end of the kawoosh are compaired to the base
				Length = 350, //Units long? 385.826 inches/second is gravity
				Density = 500, // Amount of particles
				Radius = 55, //Radius of the kawooshes cyclinder... how "fat" the kawoosh is overall.. if that makes any sense
				Roll = 0, //Roll, how much roll each particle has at start
				RollS = 1.0, //Roll Speed
			},
		},
		["supergate"] = new KawooshType
		{
			ID = 3,
			KawooshDmg = new[] { 0.6, 36, 4.4 },
			KawooshData = new KawooshDataTable
			{
				Time = 4.6, // Time to draw the vortex
				Size = 35, // Base or startsize
				GrowCoefficient = 4, // Size multiplier, how much bigger particles at the end of the kawoosh are compaired to the base
				Length = 3600, //Units long? 385.826 inches/second is gravity
				Density = 1800, // Amount of particles
				Radius = 1600, //Radius of the kawooshes cyclinder... how "fat" the kawoosh is overall.. if that makes any sense
				Roll = 0, //Roll, how much roll each particle has at start
				RollS = 1.0, //Roll Speed
			},
		},
		["orlin"] = new KawooshType
		{
			ID = 4,
			KawooshDmg = new[] { 1.0 / 6, 12, 1.5 },
			KawooshData = new KawooshDataTable
			{
				Time = 1.6, // Time to draw the vortex
				Size = 2, // Base or startsize
				GrowCoefficient = 3.5, // Size multiplier, how much bigger particles at the end of the kawoosh are compaired to the base
				Length = 200, //Units long? 385.826 inches/second is gravity
				Density = 500, // Amount of particles
				Radius = 18, //Radius of the kawooshes cyclinder... how "fat" the kawoosh is overall.. if that makes any sense
				Roll = 0, //Roll, how much roll each particle has at start
				RollS = 1.0, //Roll Speed
			},
		},
	};

	public readonly string[] KawooshTypesFX = { "sg1", "movie", "supergate", "orlin" };
}

/// <summary>The server realm of event_horizon (init.lua and its modules, the partial files EventHorizon*.cs) on top of shared.lua.</summary>
public partial class EventHorizonEntity : EventHorizonShared, IGateEventHorizon, IEventHorizon
{
}
