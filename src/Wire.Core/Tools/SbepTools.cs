using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using static Wire.Gmod.GmodConst;
using Wire.Space;
using Wire.Space.Sbep;

namespace Wire.Tools;

/// <summary>What undo.AddFunction( MoveUndo, B, oldPos, oldAng ) restores.</summary>
public sealed record PartMoveUndo( IGameEntity Entity, Vec3 Pos, Ang Angle );
