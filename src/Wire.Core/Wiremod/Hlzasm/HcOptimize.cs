// Translated from wire/client/hlzasm/hc_optimize.lua by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).
// Regenerate with the script instead of editing this file.
#nullable enable
namespace Wire;

public static class HcOptimize
{
	public static void Load()
	{
		//------------------------------------------------------------------------------
		// HCOMP / HL-ZASM compiler
		//
		// Optimizer
		//------------------------------------------------------------------------------
		object? OptimizationPattern = Lx.Tbl((1.0, Lx.Tbl((1.0, Lx.Tbl((1.0, Lx.Tbl((1.0, "sstack"), (2.0, "A"), (3.0, "B"))), (2.0, Lx.Tbl((1.0, "rstack"), (2.0, "C"), (3.0, "A"))))), (2.0, Lx.Tbl((1.0, Lx.Tbl((1.0, "sstack"), (2.0, "A"), (3.0, "B"))), (2.0, Lx.Tbl((1.0, "mov"), (2.0, "C"), (3.0, "B"))))))), (2.0, Lx.Tbl((1.0, Lx.Tbl((1.0, Lx.Tbl((1.0, "?1"), (2.0, "A"), (3.0, "B"))), (2.0, Lx.Tbl((1.0, "sstack"), (2.0, "C"), (3.0, "D"))), (3.0, Lx.Tbl((1.0, "?2"), (2.0, "E"), (3.0, "F"))), (4.0, Lx.Tbl((1.0, "sstack"), (2.0, "C"), (3.0, "D"))))), (2.0, Lx.Tbl((1.0, Lx.Tbl((1.0, "?1"), (2.0, "A"), (3.0, "B"))), (2.0, Lx.Tbl((1.0, "?2"), (2.0, "E"), (3.0, "F"))), (3.0, Lx.Tbl((1.0, "sstack"), (2.0, "C"), (3.0, "D"))))))), (3.0, Lx.Tbl((1.0, Lx.Tbl((1.0, Lx.Tbl((1.0, "mov"), (2.0, "A"), (3.0, "A"))))), (2.0, new LuaT()))));
		//------------------------------------------------------------------------------
		//------------------------------------------------------------------------------
		//------------------------------------------------------------------------------
		//------------------------------------------------------------------------------
		// Compare if two operands match
		object? CompareOperands = null;
		CompareOperands = new LuaFn( __a =>
		{
			object? op1 = Lx.Arg(__a, 0);
			object? op2 = Lx.Arg(__a, 1);
			return new object?[] { Lx.And(Lx.And(Lx.And(Lx.And(Lx.And(Lx.And(op1, () => op2), () => Lx.Eq(Lx.Index(op1, "Constant"), Lx.Index(op2, "Constant"))), () => Lx.Eq(Lx.Index(op1, "Register"), Lx.Index(op2, "Register"))), () => Lx.Eq(Lx.Index(op1, "Segment"), Lx.Index(op2, "Segment"))), () => Lx.Eq(Lx.Index(op1, "Memory"), Lx.Index(op2, "Memory"))), () => Lx.Eq(Lx.Index(op1, "MemoryPointer"), Lx.Index(op2, "MemoryPointer"))) };
			return Lx.None;
		} );
		//------------------------------------------------------------------------------
		// Optimizes the generated code. Returns true if something was optimized
		Lx.SetIndex(Lx.G["HCOMP"], "OptimizeCode", new LuaFn( __a =>
				{
					object? self = Lx.Arg(__a, 0);
					// For all opcodes
					foreach ( var _t1 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], Lx.Index(self, "GeneratedCode")), 2) )
					{
						object? index = _t1[0];
						object? opcode = _t1[1];
						// Check all optimization patterns
						foreach ( var _t2 in Lx.ForIn(Lx.Call(Lx.G["pairs"], OptimizationPattern), 2) )
						{
							object? _ = _t2[0];
							object? pattern = _t2[1];
							// Check that pattern is long enough
							if ( Lx.Truthy(Lx.Index(Lx.Index(self, "GeneratedCode"), Lx.Sub(Lx.Add(index, Lx.Len(Lx.Index(pattern, 1.0))), 1.0))) )
							{
								// Check if pattern matches
								object? patternMatches = true;
								object? temporaryOperands = new LuaT();
								object? temporaryOpcodes = new LuaT();
								// Check all opcodes in pattern, continously
								foreach ( var _t3 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], Lx.Index(pattern, 1.0)), 2) )
								{
									object? i = _t3[0];
									object? matchPattern = _t3[1];
									object? matchOpcode = Lx.Index(matchPattern, 1.0);
									if ( !(Lx.Truthy(Lx.Index(Lx.Index(self, "OpcodeNumber"), Lx.Index(matchPattern, 1.0)))) )
									{
										if ( !(Lx.Truthy(Lx.Index(temporaryOpcodes, Lx.Index(matchPattern, 1.0)))) )
										{
											Lx.SetIndex(temporaryOpcodes, Lx.Index(matchPattern, 1.0), Lx.Index(Lx.Index(Lx.Index(self, "GeneratedCode"), Lx.Sub(Lx.Add(index, i), 1.0)), "Opcode"));
										}
										matchOpcode = Lx.Index(temporaryOpcodes, Lx.Index(matchPattern, 1.0));
									}
									if ( (Lx.Truthy(matchOpcode) && Lx.Eq(Lx.Index(Lx.Index(Lx.Index(self, "GeneratedCode"), Lx.Sub(Lx.Add(index, i), 1.0)), "Opcode"), matchOpcode)) )
									{
										object? operand1 = Lx.Index(Lx.Index(Lx.Index(Lx.Index(self, "GeneratedCode"), Lx.Sub(Lx.Add(index, i), 1.0)), "Operands"), 1.0);
										object? operand2 = Lx.Index(Lx.Index(Lx.Index(Lx.Index(self, "GeneratedCode"), Lx.Sub(Lx.Add(index, i), 1.0)), "Operands"), 2.0);
										if ( (Lx.Truthy(Lx.Index(matchPattern, 2.0)) && !(Lx.Truthy(Lx.Index(temporaryOperands, Lx.Index(matchPattern, 2.0))))) )
										{
											Lx.SetIndex(temporaryOperands, Lx.Index(matchPattern, 2.0), operand1);
										}
										if ( (Lx.Truthy(Lx.Index(matchPattern, 3.0)) && !(Lx.Truthy(Lx.Index(temporaryOperands, Lx.Index(matchPattern, 3.0))))) )
										{
											Lx.SetIndex(temporaryOperands, Lx.Index(matchPattern, 3.0), operand2);
										}
										// Compare so operand "A" equals operand "A", etc
										if ( (Lx.Truthy(Lx.Index(matchPattern, 2.0)) && !(Lx.Truthy(Lx.First(Lx.Call(CompareOperands, operand1, Lx.Index(temporaryOperands, Lx.Index(matchPattern, 2.0))))))) )
										{
											patternMatches = false;
										}
										if ( (Lx.Truthy(Lx.Index(matchPattern, 3.0)) && !(Lx.Truthy(Lx.First(Lx.Call(CompareOperands, operand2, Lx.Index(temporaryOperands, Lx.Index(matchPattern, 3.0))))))) )
										{
											patternMatches = false;
										}
									}
									else
									{
										patternMatches = false;
									}
								}
								if ( Lx.Truthy(patternMatches) )
								{
									// If match found, delete all old entries
									{
										double _t4 = Lx.N(1.0), _t5 = Lx.N(Lx.Len(Lx.Index(pattern, 1.0))), _t6 = Lx.N(1.0);
										for ( ; _t6 > 0 ? _t4 <= _t5 : _t4 >= _t5; _t4 += _t6 )
										{
											object? i_2 = _t4;
											Lx.Call(Lx.Index(Lx.G["table"], "remove"), Lx.Index(self, "GeneratedCode"), index);
										}
									}
									// Re-add the new ones
									{
										double _t7 = Lx.N(1.0), _t8 = Lx.N(Lx.Len(Lx.Index(pattern, 2.0))), _t9 = Lx.N(1.0);
										for ( ; _t9 > 0 ? _t7 <= _t8 : _t7 >= _t8; _t7 += _t9 )
										{
											object? i_3 = _t7;
											object? tempOperands = new LuaT();
											// This will properly match letters with operands parsed when matching
											if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(pattern, 2.0), i_3), 2.0)) )
											{
												Lx.SetIndex(tempOperands, 1.0, Lx.Index(temporaryOperands, Lx.Index(Lx.Index(Lx.Index(pattern, 2.0), i_3), 2.0)));
											}
											if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(pattern, 2.0), i_3), 3.0)) )
											{
												Lx.SetIndex(tempOperands, 2.0, Lx.Index(temporaryOperands, Lx.Index(Lx.Index(Lx.Index(pattern, 2.0), i_3), 3.0)));
											}
											if ( Lx.Truthy(Lx.Index(Lx.Index(self, "OpcodeNumber"), Lx.Index(Lx.Index(Lx.Index(pattern, 2.0), i_3), 1.0))) )
											{
												Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self, "GeneratedCode"), Lx.Sub(Lx.Add(index, i_3), 1.0), Lx.Tbl(("Opcode", Lx.Index(Lx.Index(Lx.Index(pattern, 2.0), i_3), 1.0)), ("Operands", tempOperands)));
											}
											else
											{
												Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self, "GeneratedCode"), Lx.Sub(Lx.Add(index, i_3), 1.0), Lx.Tbl(("Opcode", Lx.Index(temporaryOpcodes, Lx.Index(Lx.Index(Lx.Index(pattern, 2.0), i_3), 1.0))), ("Operands", tempOperands)));
											}
										}
									}
									return new object?[] { true };
								}
							}
						}
					}
					return new object?[] { false };
					return Lx.None;
				} ));
	}
}
