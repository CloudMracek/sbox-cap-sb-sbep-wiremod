// Translated from wire/client/hlzasm/hc_syntax.lua by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).
// Regenerate with the script instead of editing this file.
#nullable enable
namespace Wire;

public static class HcSyntax
{
	public static void Load()
	{
		//------------------------------------------------------------------------------
		// ZASM2 compatible syntax
		//------------------------------------------------------------------------------
		// Syntax lookup for vector definitions
		object? VectorSyntax = Lx.Tbl(("FLOAT", Lx.Tbl((1.0, new LuaT()))), ("SCALAR", Lx.Tbl((1.0, new LuaT()))), ("VECTOR1F", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"))))), ("VECTOR2F", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"))), (2.0, Lx.Tbl((1.0, "y"))))), ("VECTOR3F", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"))), (2.0, Lx.Tbl((1.0, "y"))), (3.0, Lx.Tbl((1.0, "z"))))), ("VECTOR4F", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"))), (2.0, Lx.Tbl((1.0, "y"))), (3.0, Lx.Tbl((1.0, "z"))), (4.0, Lx.Tbl((1.0, "w"))))), ("VEC1F", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"))))), ("VEC2F", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"))), (2.0, Lx.Tbl((1.0, "y"))))), ("VEC3F", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"))), (2.0, Lx.Tbl((1.0, "y"))), (3.0, Lx.Tbl((1.0, "z"))))), ("VEC4F", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"))), (2.0, Lx.Tbl((1.0, "y"))), (3.0, Lx.Tbl((1.0, "z"))), (4.0, Lx.Tbl((1.0, "w"))))), ("UV", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"), (2.0, "u"))), (2.0, Lx.Tbl((1.0, "y"), (2.0, "v"))))), ("COLOR", Lx.Tbl((1.0, Lx.Tbl((1.0, "x"), (2.0, "r"))), (2.0, Lx.Tbl((1.0, "y"), (2.0, "g"))), (3.0, Lx.Tbl((1.0, "z"), (2.0, "b"))), (4.0, Lx.Tbl((1.0, "w"), (2.0, "a"))))), ("MATRIX", new LuaT()));
		{
			double _t1 = Lx.N(0.0), _t2 = Lx.N(15.0), _t3 = Lx.N(1.0);
			for ( ; _t3 > 0 ? _t1 <= _t2 : _t1 >= _t2; _t1 += _t3 )
			{
				object? i = _t1;
				Lx.SetIndex(Lx.Index(VectorSyntax, "MATRIX"), Lx.Add(i, 1.0), Lx.TblM(Lx.Call(Lx.G["tostring"], i), 1));
			}
		}
		//------------------------------------------------------------------------------
		// Compile an opcode (called after if self:MatchToken(TOKEN.OPCODE))
		Lx.SetIndex(Lx.G["HCOMP"], "Opcode", new LuaFn( __a =>
				{
					object? self = Lx.Arg(__a, 0);
					var _t4 = new object?[] { Lx.Index(self, "TOKEN"), Lx.Index(self, "TOKENSET") };
					object? TOKEN = Lx.At(_t4, 0);
					object? TOKENSET = Lx.At(_t4, 1);
					object? opcodeName = Lx.Index(self, "TokenData");
					object? opcodeNo = Lx.Index(Lx.Index(self, "OpcodeNumber"), Lx.Index(self, "TokenData"));
					object? operandCount = Lx.Index(Lx.Index(self, "OperandCount"), opcodeNo);
					// Check if opcode is obsolete or old
					if ( Lx.Truthy(Lx.Index(Lx.Index(self, "OpcodeObsolete"), opcodeName)) )
					{
						Lx.CallM(self, "Warning", Lx.Concat("Instruction \"", Lx.Concat(opcodeName, "\" is obsolete")));
					}
					if ( Lx.Truthy(Lx.Index(Lx.Index(self, "OpcodeOld"), opcodeName)) )
					{
						Lx.CallM(self, "Warning", Lx.Concat("Mnemonic \"", Lx.Concat(opcodeName, Lx.Concat("\" is an old mnemonic for this instruction. Please use the newer mnemonic \"", Lx.Concat(Lx.Index(Lx.Index(self, "OpcodeOld"), opcodeName), "\".")))));
					}
					// Create leaf
					object? opcodeLeaf = Lx.First(Lx.CallM(self, "NewLeaf"));
					Lx.SetIndex(opcodeLeaf, "Opcode", opcodeName);
					Lx.SetIndex(opcodeLeaf, "ExplictAssign", true);
					// Parse operands
					{
						double _t5 = Lx.N(1.0), _t6 = Lx.N(operandCount), _t7 = Lx.N(1.0);
						for ( ; _t7 > 0 ? _t5 <= _t6 : _t5 >= _t6; _t5 += _t7 )
						{
							object? i_2 = _t5;
							object? segmentOffset = null, constantValue = null, expressionLeaf = null;
							object? isMemoryReference = null, useSpecialMemorySyntax = null;
							// Check if it's a special memory reference ([<...>])
							if ( Lx.Truthy(Lx.First(Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "LSUBSCR")))) )
							{
								isMemoryReference = true;
								useSpecialMemorySyntax = true;
							}
							// Check for segment prefix (ES:<...> or ES+<...>)
							if ( ((Lx.Eq(Lx.First(Lx.CallM(self, "PeekToken")), Lx.Index(TOKEN, "SEGMENT")) || Lx.Eq(Lx.First(Lx.CallM(self, "PeekToken")), Lx.Index(TOKEN, "REGISTER"))) && (Lx.Eq(Lx.First(Lx.CallM(self, "PeekToken", 1.0)), Lx.Index(TOKEN, "DCOLON")) || (Lx.Truthy(useSpecialMemorySyntax) && Lx.Eq(Lx.First(Lx.CallM(self, "PeekToken", 1.0)), Lx.Index(TOKEN, "PLUS"))))) )
							{
								// next character is : or +
								if ( Lx.Truthy(Lx.First(Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "SEGMENT")))) )
								{
									// 1 to  8: CS .. LS
									segmentOffset = Lx.Index(self, "TokenData");
								}
								else if ( Lx.Truthy(Lx.First(Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "REGISTER")))) )
								{
									if ( Lx.Ge(Lx.Index(self, "TokenData"), 96.0) ) // 17+: extended registers
									{
										segmentOffset = Lx.Sub(Lx.Add(17.0, Lx.Index(self, "TokenData")), 96.0);
									}
									else
									{
										// 9 to 16: EAX .. EBP
										segmentOffset = Lx.Add(Lx.Index(self, "TokenData"), 8.0);
									}
								}
								if ( Lx.Truthy(useSpecialMemorySyntax) )
								{
									if ( !(Lx.Truthy(Lx.First(Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "DCOLON"))))) )
									{
										Lx.CallM(self, "ExpectToken", Lx.Index(TOKEN, "PLUS"));
									}
								}
								else
								{
									Lx.CallM(self, "ExpectToken", Lx.Index(TOKEN, "DCOLON"));
								}
							}
							// Check if it's a memory reference (#<...>)
							if ( !(Lx.Truthy(useSpecialMemorySyntax)) )
							{
								if ( Lx.Truthy(Lx.First(Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "HASH")))) )
								{
									isMemoryReference = true;
								}
							}
							// Parse operand expression (use previous result if previous const wasnt related to seg offset)
							var _t8 = Lx.CallM(self, "ConstantExpression");
							object? c = Lx.At(_t8, 0);
							object? v = Lx.At(_t8, 1);
							object? e = Lx.At(_t8, 2);
							if ( Lx.Truthy(c) ) // Constant value
							{
								if ( Lx.Truthy(v) )
								{
									constantValue = v; // Exact value
								}
								else
								{
									constantValue = e; // Expression to be recalculated later
								}
							}
							else
							{
								// Expression
								expressionLeaf = Lx.First(Lx.CallM(self, "Expression"));
								if ( Lx.Truthy(Lx.Index(expressionLeaf, "Opcode")) )
								{
									Lx.CallM(self, "Warning", "Using complex expression as operand: might corrupt user register");
								}
							}
							// FIXME: warning about using extra registers?
							// Check for segment prefix again (reversed syntax <...>:ES)
							if ( Lx.Truthy(Lx.First(Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "DCOLON")))) )
							{
								if ( (!(Lx.Truthy(segmentOffset)) && (Lx.Eq(Lx.First(Lx.CallM(self, "PeekToken")), Lx.Index(TOKEN, "SEGMENT")) || Lx.Eq(Lx.First(Lx.CallM(self, "PeekToken")), Lx.Index(TOKEN, "REGISTER")))) )
								{
									if ( Lx.Truthy(Lx.First(Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "SEGMENT")))) )
									{
										// 1 to  8: CS .. LS
										segmentOffset = Lx.Index(self, "TokenData");
									}
									else if ( Lx.Truthy(Lx.First(Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "REGISTER")))) )
									{
										if ( Lx.Ge(Lx.Index(self, "TokenData"), 96.0) ) // 17+: extended registers
										{
											segmentOffset = Lx.Sub(Lx.Add(17.0, Lx.Index(self, "TokenData")), 96.0);
										}
										else
										{
											// 9 to 16: EAX .. EBP
											segmentOffset = Lx.Add(Lx.Index(self, "TokenData"), 8.0);
										}
									}
								}
								else
								{
									Lx.CallM(self, "Error", "Invalid segment offset syntax");
								}
							}
							// Trailing bracket for [...] memory syntax
							if ( Lx.Truthy(useSpecialMemorySyntax) )
							{
								Lx.CallM(self, "ExpectToken", Lx.Index(TOKEN, "RSUBSCR"));
							}
							// Create operand
							if ( Lx.Truthy(isMemoryReference) )
							{
								if ( Lx.Truthy(expressionLeaf) )
								{
									if ( Lx.Truthy(Lx.Index(expressionLeaf, "Register")) )
									{
										Lx.SetIndex(Lx.Index(opcodeLeaf, "Operands"), i_2, Lx.Tbl(("MemoryRegister", Lx.Index(expressionLeaf, "Register")), ("Segment", segmentOffset)));
									}
									else
									{
										Lx.SetIndex(Lx.Index(opcodeLeaf, "Operands"), i_2, Lx.Tbl(("MemoryPointer", expressionLeaf), ("Segment", segmentOffset)));
									}
								}
								else
								{
									Lx.SetIndex(Lx.Index(opcodeLeaf, "Operands"), i_2, Lx.Tbl(("MemoryPointer", constantValue), ("Segment", segmentOffset)));
								}
							}
							else
							{
								if ( Lx.Truthy(expressionLeaf) )
								{
									if ( Lx.Truthy(Lx.Index(expressionLeaf, "Register")) )
									{
										if ( ((Lx.Ge(Lx.Index(expressionLeaf, "Register"), 16.0) && Lx.Le(Lx.Index(expressionLeaf, "Register"), 23.0)) && Lx.Truthy(segmentOffset)) )
										{
											// Swap EBX:ES with ES:EBX (because the former one is invalid in ZCPU)
											object? register = Lx.Index(expressionLeaf, "Register");
											object? segment = segmentOffset;
											// Convert segment register index to register index
											if ( (Lx.Ge(segment, 1.0) && Lx.Le(segment, 8.0)) )
											{
												Lx.SetIndex(expressionLeaf, "Register", Lx.Add(segment, 15.0));
											}
											if ( (Lx.Ge(segment, 9.0) && Lx.Le(segment, 16.0)) )
											{
												Lx.SetIndex(expressionLeaf, "Register", Lx.Sub(segment, 8.0));
											}
											// Convert register index to segment register index
											if ( (Lx.Ge(register, 1.0) && Lx.Le(register, 8.0)) )
											{
												segmentOffset = Lx.Add(register, 8.0);
											}
											if ( (Lx.Ge(register, 16.0) && Lx.Le(register, 23.0)) )
											{
												segmentOffset = Lx.Sub(register, 15.0);
											}
										}
										Lx.SetIndex(Lx.Index(opcodeLeaf, "Operands"), i_2, Lx.Tbl(("Register", Lx.Index(expressionLeaf, "Register")), ("Segment", segmentOffset)));
									}
									else
									{
										if ( Lx.Truthy(segmentOffset) )
										{
											Lx.SetIndex(Lx.Index(opcodeLeaf, "Operands"), i_2, Lx.First(Lx.CallM(self, "NewLeaf")));
											Lx.SetIndex(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), i_2), "Opcode", "add");
											Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), i_2), "Operands"), 1.0, Lx.Tbl(("Register", Lx.Add(segmentOffset, 15.0))));
											Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), i_2), "Operands"), 2.0, expressionLeaf);
										}
										else
										{
											Lx.SetIndex(Lx.Index(opcodeLeaf, "Operands"), i_2, expressionLeaf);
										}
									}
								}
								else
								{
									Lx.SetIndex(Lx.Index(opcodeLeaf, "Operands"), i_2, Lx.Tbl(("Constant", constantValue), ("Segment", segmentOffset)));
								}
							}
							// Attach information from expression
							if ( Lx.Truthy(expressionLeaf) )
							{
								Lx.SetIndex(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), i_2), "PreviousLeaf", Lx.Index(expressionLeaf, "PreviousLeaf"));
							}
							// Syntax
							if ( Lx.Lt(i_2, operandCount) )
							{
								Lx.CallM(self, "ExpectToken", Lx.Index(TOKEN, "COMMA"));
							}
							else
							{
								if ( Lx.Truthy(Lx.First(Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "COMMA")))) )
								{
									Lx.CallM(self, "Error", "Invalid operand count");
								}
							}
						}
					}
					// Check if first operand is a non-preserved register
					if ( Lx.Truthy(Lx.Index(self, "BusyRegisters")) )
					{
						if ( (((Lx.Truthy(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), 1.0)) && Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), 1.0), "Register"))) && Lx.Eq(Lx.Index(Lx.Index(self, "BusyRegisters"), Lx.Index(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), 1.0), "Register")), false)) && Lx.Gt(Lx.Index(self, "BlockDepth"), 0.0)) )
						{
							Lx.CallM(self, "Warning", "Warning: using an unpreserved register");
						}
						if ( (((Lx.Truthy(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), 1.0)) && Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), 1.0), "MemoryRegister"))) && Lx.Eq(Lx.Index(Lx.Index(self, "BusyRegisters"), Lx.Index(Lx.Index(Lx.Index(opcodeLeaf, "Operands"), 1.0), "MemoryRegister")), false)) && Lx.Gt(Lx.Index(self, "BlockDepth"), 0.0)) )
						{
							Lx.CallM(self, "Warning", "Warning: using an unpreserved register");
						}
					}
					// Add opcode to tail
					Lx.CallM(self, "AddLeafToTail", opcodeLeaf);
					Lx.CallM(self, "MatchToken", Lx.Index(TOKEN, "COLON"));
					return new object?[] { true };
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Start a new block
		Lx.SetIndex(Lx.G["HCOMP"], "BlockStart", new LuaFn( __a =>
				{
					object? self_2 = Lx.Arg(__a, 0);
					object? blockType = Lx.Arg(__a, 1);
					if ( Lx.Eq(Lx.Index(self_2, "BlockDepth"), 0.0) )
					{
						// Create leaf that corresponds to ENTER instruction
						Lx.SetIndex(self_2, "HeadLeaf", Lx.First(Lx.CallM(self_2, "NewLeaf")));
						Lx.SetIndex(Lx.Index(self_2, "HeadLeaf"), "Opcode", "enter");
						Lx.SetIndex(Lx.Index(Lx.Index(self_2, "HeadLeaf"), "Operands"), 1.0, Lx.Tbl(("Constant", Lx.Index(Lx.Index(self_2, "Settings"), "MagicValue"))));
						Lx.CallM(self_2, "AddLeafToTail", Lx.Index(self_2, "HeadLeaf"));
						Lx.SetIndex(self_2, "LocalLabels", new LuaT());
						Lx.SetIndex(self_2, "StackPointer", 0.0);
						if ( Lx.Truthy(Lx.Index(self_2, "GenerateInlineFunction")) )
						{
							Lx.SetIndex(self_2, "ParameterPointer", 0.0); // Skip EBP
						}
						else
						{
							Lx.SetIndex(self_2, "ParameterPointer", 1.0); // Skip EBP and return address
						}
						Lx.SetIndex(self_2, "StringsTable", new LuaT());
						Lx.SetIndex(self_2, "BlockType", new LuaT());
						Lx.SetIndex(self_2, "SpecialLeaf", new LuaT());
						// Create busy registers list
						Lx.SetIndex(self_2, "BusyRegisters", Lx.Tbl((1.0, false), (2.0, false), (3.0, false), (4.0, false), (5.0, false), (6.0, false), (7.0, true), (8.0, true)));
						Lx.SetIndex(self_2, "RegisterIdentities", new LuaT()); // holds register vars with the identity as key and value as index in busyregisters
						{ // Allows R0-R31 and segment registers to be used, but only if ZAPPED beforehand
							double _t9 = Lx.N(Lx.Len(Lx.Index(self_2, "BusyRegisters"))), _t10 = Lx.N(128.0), _t11 = Lx.N(1.0);
							for ( ; _t11 > 0 ? _t9 <= _t10 : _t9 >= _t10; _t9 += _t11 )
							{
								object? i_3 = _t9;
								Lx.SetIndex(Lx.Index(self_2, "BusyRegisters"), i_3, true);
							}
						}
						if ( Lx.Truthy(Lx.Index(Lx.Index(self_2, "Settings"), "AutoBusyRegisters")) )
						{
							foreach ( var _t12 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], Lx.Index(Lx.Index(self_2, "Settings"), "AutoBusyRegisterRanges")), 2) )
							{
								object? _ = _t12[0];
								object? range = _t12[1];
								{
									double _t13 = Lx.N(Lx.Index(range, 2.0)), _t14 = Lx.N(Lx.Index(range, 3.0)), _t15 = Lx.N(1.0);
									for ( ; _t15 > 0 ? _t13 <= _t14 : _t13 >= _t14; _t13 += _t15 )
									{
										object? i_4 = _t13;
										if ( !Lx.Eq(Lx.Index(Lx.Index(self_2, "RegisterName"), i_4), "N/A") )
										{
											Lx.SetIndex(Lx.Index(self_2, "BusyRegisters"), i_4, Lx.Index(range, 1.0));
										}
									}
								}
							}
						}
					}
					// Create a leaf that corresponds to label for BREAK
					object? breakLeaf = Lx.First(Lx.CallM(self_2, "NewLeaf"));
					Lx.SetIndex(breakLeaf, "Opcode", "LABEL");
					Lx.SetIndex(breakLeaf, "Label", Lx.First(Lx.CallM(self_2, "GetTempLabel")));
					Lx.SetIndex(Lx.Index(breakLeaf, "Label"), "Type", "Pointer");
					Lx.SetIndex(Lx.Index(breakLeaf, "Label"), "Leaf", breakLeaf);
					// Create a leaf that corresponds to label for CONTINUE
					object? continueLeaf = Lx.First(Lx.CallM(self_2, "NewLeaf"));
					Lx.SetIndex(continueLeaf, "Opcode", "LABEL");
					Lx.SetIndex(continueLeaf, "Label", Lx.First(Lx.CallM(self_2, "GetTempLabel")));
					Lx.SetIndex(Lx.Index(continueLeaf, "Label"), "Type", "Pointer");
					Lx.SetIndex(Lx.Index(continueLeaf, "Label"), "Leaf", continueLeaf);
					Lx.CallM(self_2, "AddLeafToTail", continueLeaf);
					// Only FOR loops have step code
					if ( (Lx.Eq(blockType, "WHILE") || Lx.Eq(blockType, "DO")) )
					{
						Lx.SetIndex(self_2, "CurrentStepLeaf", null);
					}
					Lx.SetIndex(Lx.Index(self_2, "SpecialLeaf"), Lx.Add(Lx.Len(Lx.Index(self_2, "SpecialLeaf")), 1.0), Lx.Tbl(("Break", breakLeaf), ("Continue", continueLeaf), ("JumpBack", Lx.First(Lx.CallM(self_2, "NewLeaf"))), ("Step", Lx.Index(self_2, "CurrentStepLeaf"))));
					if ( ((Lx.Eq(blockType, "FOR") || Lx.Eq(blockType, "WHILE")) || Lx.Eq(blockType, "DO")) )
					{
						Lx.SetIndex(self_2, "CurrentContinueLeaf", Lx.Index(Lx.Index(Lx.Index(self_2, "SpecialLeaf"), Lx.Len(Lx.Index(self_2, "SpecialLeaf"))), "Continue"));
						Lx.SetIndex(self_2, "CurrentBreakLeaf", Lx.Index(Lx.Index(Lx.Index(self_2, "SpecialLeaf"), Lx.Len(Lx.Index(self_2, "SpecialLeaf"))), "Break"));
					}
					// Push block type
					Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_2, "BlockType"), Lx.Or(blockType, () => "FUNCTION"));
					Lx.SetIndex(self_2, "BlockDepth", Lx.Add(Lx.Index(self_2, "BlockDepth"), 1.0));
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// End the block
		Lx.SetIndex(Lx.G["HCOMP"], "BlockEnd", new LuaFn( __a =>
				{
					object? self_3 = Lx.Arg(__a, 0);
					// If required, end the previous block
					object? endPreviousBlock = Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Len(Lx.Index(self_3, "SpecialLeaf"))), "EndPreviousBlock");
					// If required, add leaf that jumps back to block start
					if ( !Lx.Eq(Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Len(Lx.Index(self_3, "SpecialLeaf"))), "JumpBack"), "Opcode"), "INVALID") )
					{
						Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Len(Lx.Index(self_3, "SpecialLeaf"))), "JumpBack"), "CurrentPosition", Lx.First(Lx.CallM(self_3, "CurrentSourcePosition")));
						Lx.CallM(self_3, "AddLeafToTail", Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Len(Lx.Index(self_3, "SpecialLeaf"))), "JumpBack"));
					}
					// Add leaf that corresponds to break label
					Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Len(Lx.Index(self_3, "SpecialLeaf"))), "Break"), "CurrentPosition", Lx.First(Lx.CallM(self_3, "CurrentSourcePosition")));
					Lx.CallM(self_3, "AddLeafToTail", Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Len(Lx.Index(self_3, "SpecialLeaf"))), "Break"));
					// Pop current continue leaf if required
					if ( Lx.Eq(Lx.Index(self_3, "CurrentContinueLeaf"), Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Len(Lx.Index(self_3, "SpecialLeaf"))), "Continue")) )
					{
						if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Sub(Lx.Len(Lx.Index(self_3, "SpecialLeaf")), 1.0))) )
						{
							Lx.SetIndex(self_3, "CurrentContinueLeaf", Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Sub(Lx.Len(Lx.Index(self_3, "SpecialLeaf")), 1.0)), "Continue"));
							Lx.SetIndex(self_3, "CurrentBreakLeaf", Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Sub(Lx.Len(Lx.Index(self_3, "SpecialLeaf")), 1.0)), "Break"));
							Lx.SetIndex(self_3, "CurrentStepLeaf", Lx.Index(Lx.Index(Lx.Index(self_3, "SpecialLeaf"), Lx.Sub(Lx.Len(Lx.Index(self_3, "SpecialLeaf")), 1.0)), "Step"));
						}
						else
						{
							Lx.SetIndex(self_3, "CurrentContinueLeaf", null);
							Lx.SetIndex(self_3, "CurrentBreakLeaf", null);
							Lx.SetIndex(self_3, "CurrentStepLeaf", null);
						}
					}
					// Pop unused leaves
					Lx.SetIndex(Lx.Index(self_3, "SpecialLeaf"), Lx.Len(Lx.Index(self_3, "SpecialLeaf")), null);
					// Pop block type
					object? blockType_2 = Lx.Index(Lx.Index(self_3, "BlockType"), Lx.Len(Lx.Index(self_3, "BlockType")));
					Lx.SetIndex(Lx.Index(self_3, "BlockType"), Lx.Len(Lx.Index(self_3, "BlockType")), null);
					Lx.SetIndex(self_3, "BlockDepth", Lx.Sub(Lx.Index(self_3, "BlockDepth"), 1.0));
					if ( Lx.Eq(Lx.Index(self_3, "BlockDepth"), 0.0) )
					{
						// Update head leaf with new stack data
						Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(self_3, "HeadLeaf"), "Operands"), 1.0), "Constant", Lx.Unm(Lx.Index(self_3, "StackPointer")));
						if ( ((Lx.Eq(Lx.Index(self_3, "StackPointer"), 0.0) && Lx.Eq(Lx.Index(self_3, "ParameterPointer"), 0.0)) && !(Lx.Truthy(Lx.Index(Lx.Index(self_3, "Settings"), "AlwaysEnterLeave")))) )
						{
							Lx.SetIndex(Lx.Index(self_3, "HeadLeaf"), "Opcode", "DATA");
						}
						// Create leaf for exiting local scope
						object? leaveLeaf = Lx.First(Lx.CallM(self_3, "NewLeaf"));
						Lx.SetIndex(leaveLeaf, "Opcode", "leave");
						if ( ((!Lx.Eq(Lx.Index(self_3, "StackPointer"), 0.0) || !Lx.Eq(Lx.Index(self_3, "ParameterPointer"), 0.0)) || Lx.Truthy(Lx.Index(Lx.Index(self_3, "Settings"), "AlwaysEnterLeave"))) )
						{
							Lx.CallM(self_3, "AddLeafToTail", leaveLeaf);
						}
						// Create leaf for returning from call
						if ( Lx.Eq(blockType_2, "FUNCTION") )
						{
							if ( !(Lx.Truthy(Lx.Index(self_3, "GenerateInlineFunction"))) )
							{
								object? retLeaf = Lx.First(Lx.CallM(self_3, "NewLeaf"));
								Lx.SetIndex(retLeaf, "Opcode", "ret");
								Lx.CallM(self_3, "AddLeafToTail", retLeaf);
							}
						}
						// Write down strings table
						foreach ( var _t16 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(self_3, "StringsTable")), 2) )
						{
							object? string_ = _t16[0];
							object? leaf = _t16[1];
							Lx.CallM(self_3, "AddLeafToTail", leaf);
						}
						Lx.SetIndex(self_3, "StringsTable", null);
						// Add local labels to lookup list
						foreach ( var _t17 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(self_3, "LocalLabels")), 2) )
						{
							object? labelName = _t17[0];
							object? labelData = _t17[1];
							Lx.SetIndex(Lx.Index(Lx.Index(self_3, "DebugInfo"), "Labels"), Lx.Concat("local.", labelName), Lx.Tbl(("StackOffset", Lx.Index(labelData, "StackOffset"))));
						}
						Lx.SetIndex(self_3, "LocalLabels", null);
						Lx.SetIndex(self_3, "StackPointer", null);
						Lx.SetIndex(self_3, "ParameterPointer", null);
						Lx.SetIndex(self_3, "BlockType", null);
						Lx.SetIndex(self_3, "SpecialLeaf", null);
						// Zap all registers preserved inside the function
						Lx.SetIndex(self_3, "BusyRegisters", null);
						// Disable inlining
						if ( Lx.Truthy(Lx.Index(self_3, "GenerateInlineFunction")) )
						{
							Lx.SetIndex(Lx.Index(Lx.Index(self_3, "Functions"), Lx.Index(self_3, "GenerateInlineFunction")), "InlineCode", Lx.Index(self_3, "InlineFunctionCode"));
							Lx.SetIndex(self_3, "GenerateInlineFunction", null);
							Lx.SetIndex(self_3, "InlineFunctionCode", null);
						}
						// Disable parent label
						Lx.SetIndex(self_3, "CurrentParentLabel", null);
					}
					// End it, see first line of the function
					if ( Lx.Truthy(endPreviousBlock) )
					{
						Lx.CallM(self_3, "BlockEnd");
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Parse ELSE clause
		Lx.SetIndex(Lx.G["HCOMP"], "ParseElse", new LuaFn( __a =>
				{
					object? self_4 = Lx.Arg(__a, 0);
					object? parentBlockExists = Lx.Arg(__a, 1);
					// Add a jump over the else clause
					object? jumpLeaf = Lx.First(Lx.CallM(self_4, "NewLeaf"));
					Lx.SetIndex(jumpLeaf, "Opcode", "jmp");
					Lx.CallM(self_4, "AddLeafToTail", jumpLeaf);
					// Alter the conditional jump so it goes to else clause
					object? jumpOverLabelLeaf = Lx.First(Lx.CallM(self_4, "NewLeaf"));
					object? jumpOverLabel = Lx.First(Lx.CallM(self_4, "GetTempLabel"));
					Lx.SetIndex(jumpOverLabelLeaf, "Opcode", "LABEL");
					Lx.SetIndex(jumpOverLabel, "Type", "Pointer");
					Lx.SetIndex(jumpOverLabel, "Leaf", jumpOverLabelLeaf);
					Lx.SetIndex(jumpOverLabelLeaf, "Label", jumpOverLabel);
					Lx.CallM(self_4, "AddLeafToTail", jumpOverLabelLeaf);
					if ( (Lx.Truthy(parentBlockExists) && Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(self_4, "SpecialLeaf"), Lx.Len(Lx.Index(self_4, "SpecialLeaf"))), "ConditionalBreak"))) )
					{
						Lx.CallM(self_4, "AddLeafToTail", Lx.Index(Lx.Index(Lx.Index(self_4, "SpecialLeaf"), Lx.Len(Lx.Index(self_4, "SpecialLeaf"))), "ConditionalBreak"));
					}
					// Enter the ELSE block
					object? needBlock = Lx.First(Lx.CallM(self_4, "MatchToken", Lx.Index(Lx.Index(self_4, "TOKEN"), "LBRACKET")));
					Lx.CallM(self_4, "BlockStart", "ELSE");
					// Update properly the jump leaf
					Lx.SetIndex(Lx.Index(jumpLeaf, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_4, "SpecialLeaf"), Lx.Len(Lx.Index(self_4, "SpecialLeaf"))), "Break"), "Label"))));
					if ( Lx.Truthy(needBlock) )
					{
						// Special marker that means that ending this block ends previous one too
						Lx.SetIndex(Lx.Index(Lx.Index(self_4, "SpecialLeaf"), Lx.Len(Lx.Index(self_4, "SpecialLeaf"))), "EndPreviousBlock", parentBlockExists);
					}
					else
					{
						// Parse next statement if dont need a block
						object? previousBlockDepth = Lx.Len(Lx.Index(self_4, "BlockType"));
						Lx.CallM(self_4, "Statement");
						// If did not enter any new blocks, it was a plain statement. Pop ELSE block
						if ( Lx.Eq(Lx.Len(Lx.Index(self_4, "BlockType")), previousBlockDepth) )
						{
							// End the ELSE block
							Lx.CallM(self_4, "BlockEnd");
							// End the IF block, if required
							if ( Lx.Truthy(parentBlockExists) )
							{
								Lx.CallM(self_4, "BlockEnd");
							}
						}
						else
						{
							// Special marker that means that ending this block ends ELSE block early too
							Lx.SetIndex(Lx.Index(Lx.Index(self_4, "SpecialLeaf"), Lx.Len(Lx.Index(self_4, "SpecialLeaf"))), "EndPreviousBlock", true);
							// Special marker that means that ending ELSE block ends previous one too
							Lx.SetIndex(Lx.Index(Lx.Index(self_4, "SpecialLeaf"), Lx.Sub(Lx.Len(Lx.Index(self_4, "SpecialLeaf")), 1.0)), "EndPreviousBlock", parentBlockExists);
						}
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		Lx.SetIndex(Lx.G["HCOMP"], "DeclareRegisterVariable", new LuaFn( __a =>
				{
					object? self_5 = Lx.Arg(__a, 0);
					if ( Lx.Gt(Lx.Index(self_5, "BlockDepth"), 0.0) )
					{
						{
							double _t18 = Lx.N(1.0), _t19 = Lx.N(Lx.Len(Lx.Index(self_5, "BusyRegisters"))), _t20 = Lx.N(1.0);
							for ( ; _t20 > 0 ? _t18 <= _t19 : _t18 >= _t19; _t18 += _t20 )
							{
								object? reg = _t18;
								if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_5, "BusyRegisters"), reg))) )
								{
									Lx.SetIndex(Lx.Index(self_5, "BusyRegisters"), reg, true);
									return new object?[] { reg };
								}
							}
						}
						Lx.CallM(self_5, "Error", "Out of free registers for declaring local variables");
					}
					else
					{
						Lx.CallM(self_5, "Error", "Unable to declare a register variable");
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Compile a variable/function. Returns corresponding labels
		Lx.SetIndex(Lx.G["HCOMP"], "DefineVariable", new LuaFn( __a =>
				{
					object? self_6 = Lx.Arg(__a, 0);
					object? isFunctionParam = Lx.Arg(__a, 1);
					object? isForwardDecl = Lx.Arg(__a, 2);
					object? isRegisterDecl = Lx.Arg(__a, 3);
					object? isStructMember = Lx.Arg(__a, 4);
					var _t21 = new object?[] { Lx.Index(self_6, "TOKEN"), Lx.Index(self_6, "TOKENSET") };
					object? TOKEN_2 = Lx.At(_t21, 0);
					object? TOKENSET_2 = Lx.At(_t21, 1);
					object? varType = null, varSize = null, isStruct = null;
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "IDENT")))) ) // Define structure
					{
						varType = Lx.Index(self_6, "TokenData");
						varSize = 0.0; // Depends on pointer level
						isStruct = true;
						Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(Lx.G["WireTextEditor"], "Modes"), "ZCPU"), "keywordsTable"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), varType)), true); // Add the new struct to the keywords table.
					}
					else
					{
						// Define variable
						Lx.CallM(self_6, "ExpectToken", Lx.Index(TOKEN_2, "TYPE"));
						varType = Lx.Index(self_6, "TokenData");
						varSize = 1.0;
						if ( Lx.Eq(varType, 5.0) )
						{
							varSize = 4.0;
						}
					}
					// Variable labels list
					object? labelsList = new LuaT();
					// Parse all variables to define
					while ( true )
					{
						// Get pointer level (0, *, **, ***, etc)
						object? pointerLevel = 0.0;
						while ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "TIMES")))) )
						{
							pointerLevel = Lx.Add(pointerLevel, 1.0);
						}
						// Fix structure size
						if ( Lx.Truthy(isStruct) )
						{
							if ( Lx.Gt(pointerLevel, 0.0) )
							{
								varSize = 1.0;
							}
							else
							{
								varSize = Lx.Index(Lx.Index(self_6, "StructSize"), varType);
							}
						}
						// Get variable name
						Lx.CallM(self_6, "ExpectToken", Lx.Index(TOKEN_2, "IDENT"));
						object? varName = Lx.Index(self_6, "TokenData");
						// Try to read information about array size, stuff
						object? arraySize = null;
						while ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "LSUBSCR")))) ) // varname[<arr size>]
						{
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "RSUBSCR")))) ) // varname[]
							{
								if ( Lx.Truthy(isFunctionParam) ) // just a pointer to an array
								{
									pointerLevel = 1.0;
								}
							}
							else
							{
								var _t22 = Lx.CallM(self_6, "ConstantExpression", true); // need precise value here, no ptrs allowed
								object? c_2 = Lx.At(_t22, 0);
								object? v_2 = Lx.At(_t22, 1);
								if ( Lx.Truthy(c_2) )
								{
									if ( !(Lx.Truthy(arraySize)) )
									{
										arraySize = new LuaT();
									}
									Lx.SetIndex(arraySize, Lx.Add(Lx.Len(arraySize), 1.0), v_2);
								}
								else
								{
									Lx.CallM(self_6, "Error", "Array size must be constant");
								}
								Lx.CallM(self_6, "ExpectToken", Lx.Index(TOKEN_2, "RSUBSCR"));
							}
						}
						// Calculate size of array
						object? bytesArraySize = null;
						if ( Lx.Truthy(arraySize) )
						{
							foreach ( var _t23 in Lx.ForIn(Lx.Call(Lx.G["pairs"], arraySize), 2) )
							{
								object? k = _t23[0];
								object? v_3 = _t23[1];
								bytesArraySize = Lx.Add(Lx.Or(bytesArraySize, () => 0.0), Lx.Mul(v_3, varSize));
							}
						}
						// Add to global list
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), labelsList, Lx.Tbl(("Name", varName), ("Type", varType), ("PtrLevel", pointerLevel), ("Size", Lx.Or(bytesArraySize, () => varSize))));
						if ( !(Lx.Truthy(isStructMember)) ) // Do not define struct members
						{
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "LPAREN")))) ) // Define function
							{
								// Create function entrypoint
								object? label = null;
								label = Lx.First(Lx.CallM(self_6, "DefineLabel", varName));
								Lx.CallM(self_6, "PreviousToken"); // LPAREN
								Lx.CallM(self_6, "PreviousToken"); // Func Name
								Lx.CallM(self_6, "PreviousToken"); // Type Name
								object? ptrlevel = 0.0;
								if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "TIMES")))) )
								{
									// skip back until we're done with the ptr
									Lx.CallM(self_6, "PreviousToken");
									while ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "TIMES")))) )
									{
										ptrlevel = Lx.Add(ptrlevel, 1.0);
										Lx.CallM(self_6, "PreviousToken");
										Lx.CallM(self_6, "PreviousToken");
									}
								}
								if ( !(Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "IDENT"))))) )
								{
									Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "TYPE")); // If it's not an IDENT (struct/user defined) it should be a generic type
								}
								object? returnType = Lx.Index(self_6, "TokenData");
								Lx.SetIndex(self_6, "CurrentToken", Lx.Add(Lx.Index(self_6, "CurrentToken"), ptrlevel)); // return to present.
								Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "IDENT"));
								object? funcName = Lx.Index(self_6, "TokenData");
								Lx.SetIndex(self_6, "CurFunction", Lx.Tbl(("Name", funcName), ("ReturnType", returnType), ("ReturnPtrLevel", ptrlevel)));
								Lx.CallM(self_6, "NextToken");
								Lx.SetIndex(label, "Type", "Pointer");
								Lx.SetIndex(label, "Defined", true);
								// Make all further leaves parented to this label
								Lx.SetIndex(self_6, "CurrentParentLabel", label);
								// Create label leaf
								Lx.SetIndex(label, "Leaf", Lx.First(Lx.CallM(self_6, "NewLeaf")));
								Lx.SetIndex(Lx.Index(label, "Leaf"), "Opcode", "LABEL");
								Lx.SetIndex(Lx.Index(label, "Leaf"), "Label", label);
								Lx.CallM(self_6, "AddLeafToTail", Lx.Index(label, "Leaf")); //isInlined
								// Define a function
								var _t24 = new object?[] { null, new LuaT() };
								object? __2 = Lx.At(_t24, 0);
								object? functionVariables = Lx.At(_t24, 1);
								Lx.CallM(self_6, "BlockStart");
								if ( !(Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "RPAREN"))))) )
								{
									var _t25 = Lx.CallM(self_6, "DefineVariable", true);
									__2 = Lx.At(_t25, 0);
									functionVariables = Lx.At(_t25, 1);
									Lx.CallM(self_6, "ExpectToken", Lx.Index(TOKEN_2, "RPAREN"));
									// Add comments about function into assembly listing
									if ( Lx.Truthy(Lx.Index(Lx.Index(self_6, "Settings"), "GenerateComments")) )
									{
										{
											double _t26 = Lx.N(1.0), _t27 = Lx.N(Lx.Len(functionVariables)), _t28 = Lx.N(1.0);
											for ( ; _t28 > 0 ? _t26 <= _t27 : _t26 >= _t27; _t26 += _t28 )
											{
												object? i_5 = _t26;
												Lx.SetIndex(Lx.Index(label, "Leaf"), "Comment", Lx.Concat(Lx.Or(Lx.Index(Lx.Index(label, "Leaf"), "Comment"), () => ""), Lx.Index(Lx.Index(functionVariables, i_5), "Name")));
												if ( Lx.Lt(i_5, Lx.Len(functionVariables)) )
												{
													Lx.SetIndex(Lx.Index(label, "Leaf"), "Comment", Lx.Concat(Lx.Index(Lx.Index(label, "Leaf"), "Comment"), ","));
												}
											}
										}
									}
								}
								// Forward declaration, mess up label name
								if ( Lx.Truthy(isForwardDecl) )
								{
									object? newName = Lx.Concat(Lx.Index(label, "Name"), "@");
									{
										double _t29 = Lx.N(1.0), _t30 = Lx.N(Lx.Len(functionVariables)), _t31 = Lx.N(1.0);
										for ( ; _t31 > 0 ? _t29 <= _t30 : _t29 >= _t30; _t29 += _t31 )
										{
											object? i_6 = _t29;
											newName = Lx.Concat(newName, Lx.Concat(Lx.Index(Lx.Index(functionVariables, i_6), "Name"), Lx.Index(Lx.Index(functionVariables, i_6), "Type")));
											if ( Lx.Lt(i_6, Lx.Len(functionVariables)) )
											{
												newName = Lx.Concat(newName, "_");
											}
										}
									}
									Lx.CallM(self_6, "RedefineLabel", Lx.Index(label, "Name"), newName);
								}
								// Generate comment if required
								if ( Lx.Truthy(Lx.Index(Lx.Index(self_6, "Settings"), "GenerateComments")) )
								{
									Lx.SetIndex(Lx.Index(label, "Leaf"), "Comment", Lx.Concat(varName, Lx.Concat("(", Lx.Concat(Lx.Or(Lx.Index(Lx.Index(label, "Leaf"), "Comment"), () => ""), ")"))));
								}
								Lx.CallM(self_6, "ExpectToken", Lx.Index(TOKEN_2, "LBRACKET"));
								return new object?[] { true, functionVariables, varName, varType, pointerLevel };
							}
							else
							{
								// Define variable
								// Check if there's an initializer
								object? initializerLeaves = null, initializerValues = null;
								if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "EQUAL")))) )
								{
									if ( !(Lx.Truthy(Lx.Index(self_6, "LocalLabels"))) ) // Check rules for global init
									{
										if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "LBRACKET")))) ) // Array initializer
										{
											if ( !(Lx.Truthy(bytesArraySize)) )
											{
												Lx.CallM(self_6, "Error", "Cannot initialize value: not an array");
											}
											initializerValues = new LuaT();
											while ( !(Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "RBRACKET"))))) )
											{
												var _t32 = Lx.CallM(self_6, "ConstantExpression", true);
												object? c_3 = Lx.At(_t32, 0);
												object? v_4 = Lx.At(_t32, 1);
												if ( !(Lx.Truthy(c_3)) )
												{
													Lx.CallM(self_6, "Error", "Cannot have expressions in global initializers");
												}
												else
												{
													Lx.Call(Lx.Index(Lx.G["table"], "insert"), initializerValues, v_4);
												}
												Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "COMMA"));
											}
										}
										else
										{
											// Single initializer
											if ( Lx.Truthy(bytesArraySize) )
											{
												Lx.CallM(self_6, "Error", "Cannot initialize value: is an array");
											}
											var _t33 = Lx.CallM(self_6, "ConstantExpression", true);
											object? c_4 = Lx.At(_t33, 0);
											object? v_5 = Lx.At(_t33, 1);
											if ( !(Lx.Truthy(c_4)) )
											{
												//              initializerLeaves = { self:Expression() }
												Lx.CallM(self_6, "Error", "Cannot have expressions in global initializers");
											}
											else
											{
												initializerValues = Lx.Tbl((1.0, v_5));
											}
										}
									}
									else
									{
										// Local init always an expression
										if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "LBRACKET")))) ) // Array initializer
										{
											if ( !(Lx.Truthy(bytesArraySize)) )
											{
												Lx.CallM(self_6, "Error", "Cannot initialize value: not an array");
											}
											initializerLeaves = new LuaT();
											while ( !(Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "RBRACKET"))))) )
											{
												Lx.CallA(Lx.Index(Lx.G["table"], "insert"), Lx.Cat(new object?[] { initializerLeaves }, Lx.CallM(self_6, "Expression")));
												Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "COMMA"));
											}
											if ( Lx.Gt(Lx.Len(initializerLeaves), 256.0) )
											{
												Lx.CallM(self_6, "Error", "Too much local variable initializers");
											}
										}
										else
										{
											if ( Lx.Truthy(bytesArraySize) )
											{
												Lx.CallM(self_6, "Error", "Cannot initialize value: is an array");
											}
											initializerLeaves = Lx.TblM(Lx.CallM(self_6, "Expression"), 1);
										}
									}
								}
								// Define a variable
								if ( Lx.Truthy(Lx.Index(self_6, "LocalLabels")) ) // check if var is local
								{
									object? label_2 = Lx.First(Lx.CallM(self_6, "DefineLabel", varName, true));
									if ( Lx.Truthy(isRegisterDecl) )
									{
										Lx.SetIndex(label_2, "Type", "Register");
										Lx.SetIndex(label_2, "Value", Lx.First(Lx.CallM(self_6, "DeclareRegisterVariable")));
										Lx.SetIndex(Lx.Index(self_6, "RegisterIdentities"), varName, Lx.Index(label_2, "Value"));
										if ( Lx.Truthy(isStruct) )
										{
											Lx.CallM(self_6, "Error", "Cannot hold structure variables in registers - yet");
										}
									}
									else
									{
										Lx.SetIndex(label_2, "Type", "Stack");
										if ( (Lx.Truthy(isStruct) && Lx.Gt(pointerLevel, 0.0)) )
										{
											Lx.SetIndex(label_2, "PointerToStruct", true);
										}
									}
									Lx.SetIndex(label_2, "Defined", true);
									if ( Lx.Eq(varType, 5.0) )
									{
										Lx.SetIndex(label_2, "ForceType", "vector");
									}
									if ( Lx.Truthy(isStruct) )
									{
										Lx.SetIndex(label_2, "Struct", varType);
									}
									// If label has associated array size, mark it as an array
									if ( Lx.Truthy(bytesArraySize) )
									{
										Lx.SetIndex(label_2, "Array", bytesArraySize);
									}
									if ( !(Lx.Truthy(isRegisterDecl)) )
									{
										if ( !(Lx.Truthy(isFunctionParam)) )
										{
											// Add a new local variable (stack pointer increments)
											Lx.SetIndex(self_6, "StackPointer", Lx.Sub(Lx.Index(self_6, "StackPointer"), Lx.Or(bytesArraySize, () => varSize)));
											Lx.SetIndex(label_2, "StackOffset", Lx.Index(self_6, "StackPointer"));
										}
										else
										{
											// Add a new function variable
											Lx.SetIndex(self_6, "ParameterPointer", Lx.Add(Lx.Index(self_6, "ParameterPointer"), Lx.Or(bytesArraySize, () => varSize)));
											Lx.SetIndex(label_2, "StackOffset", Lx.Index(self_6, "ParameterPointer"));
										}
									}
									// Initialize local variable
									if ( Lx.Truthy(isRegisterDecl) )
									{
										if ( Lx.Truthy(initializerLeaves) )
										{
											object? movLeaf = Lx.First(Lx.CallM(self_6, "NewLeaf"));
											Lx.SetIndex(movLeaf, "Opcode", "mov");
											Lx.SetIndex(Lx.Index(movLeaf, "Operands"), 1.0, Lx.Tbl(("Register", Lx.Index(label_2, "Value"))));
											Lx.SetIndex(Lx.Index(movLeaf, "Operands"), 2.0, Lx.Index(initializerLeaves, 1.0));
											Lx.SetIndex(movLeaf, "ExplictAssign", true);
											Lx.CallM(self_6, "AddLeafToTail", movLeaf);
										}
									}
									else
									{
										if ( Lx.Truthy(initializerLeaves) )
										{
											{ // FIXME: find a nicer way to initialize
												double _t34 = Lx.N(1.0), _t35 = Lx.N(Lx.Len(initializerLeaves)), _t36 = Lx.N(1.0);
												for ( ; _t36 > 0 ? _t34 <= _t35 : _t34 >= _t35; _t34 += _t36 )
												{
													object? i_7 = _t34;
													object? movLeaf_2 = Lx.First(Lx.CallM(self_6, "NewLeaf"));
													Lx.SetIndex(movLeaf_2, "Opcode", "mov");
													Lx.SetIndex(Lx.Index(movLeaf_2, "Operands"), 1.0, Lx.Tbl(("Stack", Lx.Sub(Lx.Add(Lx.Index(label_2, "StackOffset"), i_7), 1.0))));
													Lx.SetIndex(Lx.Index(movLeaf_2, "Operands"), 2.0, Lx.Index(initializerLeaves, i_7));
													Lx.SetIndex(movLeaf_2, "ExplictAssign", true);
													Lx.CallM(self_6, "AddLeafToTail", movLeaf_2);
												}
											}
											{
												double _t37 = Lx.N(Lx.Add(Lx.Len(initializerLeaves), 1.0)), _t38 = Lx.N(Lx.Or(bytesArraySize, () => 1.0)), _t39 = Lx.N(1.0);
												for ( ; _t39 > 0 ? _t37 <= _t38 : _t37 >= _t38; _t37 += _t39 )
												{
													object? i_8 = _t37;
													object? movLeaf_3 = Lx.First(Lx.CallM(self_6, "NewLeaf"));
													Lx.SetIndex(movLeaf_3, "Opcode", "mov");
													Lx.SetIndex(Lx.Index(movLeaf_3, "Operands"), 1.0, Lx.Tbl(("Stack", Lx.Sub(Lx.Add(Lx.Index(label_2, "StackOffset"), i_8), 1.0))));
													Lx.SetIndex(Lx.Index(movLeaf_3, "Operands"), 2.0, Lx.Tbl(("Constant", 0.0)));
													Lx.SetIndex(movLeaf_3, "ExplictAssign", true);
													Lx.CallM(self_6, "AddLeafToTail", movLeaf_3);
												}
											}
										}
									}
								}
								else
								{
									// Define a new global variable
									object? label_3 = Lx.First(Lx.CallM(self_6, "DefineLabel", varName));
									if ( Lx.Truthy(isRegisterDecl) )
									{
										Lx.SetIndex(label_3, "Type", "Register");
										Lx.SetIndex(label_3, "Value", Lx.First(Lx.CallM(self_6, "DeclareRegisterVariable")));
										Lx.SetIndex(Lx.Index(self_6, "RegisterIdentities"), varName, Lx.Index(label_3, "Value"));
									}
									else
									{
										Lx.SetIndex(label_3, "Type", "Variable");
										if ( (Lx.Truthy(isStruct) && Lx.Gt(pointerLevel, 0.0)) )
										{
											Lx.SetIndex(label_3, "PointerToStruct", true);
										}
									}
									Lx.SetIndex(label_3, "Defined", true);
									if ( Lx.Eq(varType, 5.0) )
									{
										Lx.SetIndex(label_3, "ForceType", "vector");
									}
									if ( Lx.Truthy(isStruct) )
									{
										Lx.SetIndex(label_3, "Struct", varType);
									}
									// If label has associated array size, mark it as an array
									if ( Lx.Truthy(bytesArraySize) )
									{
										Lx.SetIndex(label_3, "Array", bytesArraySize);
									}
									// Create initialization leaf
									Lx.SetIndex(label_3, "Leaf", Lx.First(Lx.CallM(self_6, "NewLeaf")));
									Lx.SetIndex(Lx.Index(label_3, "Leaf"), "ParentLabel", Lx.Or(Lx.Index(self_6, "CurrentParentLabel"), () => label_3));
									Lx.SetIndex(Lx.Index(label_3, "Leaf"), "Opcode", "DATA");
									if ( Lx.Truthy(initializerValues) )
									{
										Lx.SetIndex(Lx.Index(label_3, "Leaf"), "Data", initializerValues);
										Lx.SetIndex(Lx.Index(label_3, "Leaf"), "ZeroPadding", Lx.Sub(Lx.Or(bytesArraySize, () => varSize), Lx.Len(initializerValues)));
									}
									else
									{
										Lx.SetIndex(Lx.Index(label_3, "Leaf"), "ZeroPadding", Lx.Or(bytesArraySize, () => varSize));
									}
									Lx.SetIndex(Lx.Index(label_3, "Leaf"), "Label", label_3);
									Lx.CallM(self_6, "AddLeafToTail", Lx.Index(label_3, "Leaf"));
								}
							}
						}
						else
						{
						}
						// Struct member
						// Do nothing right now
						if ( !(Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "COMMA"))))) )
						{
							return new object?[] { true, labelsList };
						}
						else
						{
							//int x, char y, float z
							var _t40 = Lx.CallM(self_6, "PeekToken", 0.0, true);
							object? nextToken = Lx.At(_t40, 0);
							object? structName = Lx.At(_t40, 1);
							if ( (Lx.Eq(nextToken, Lx.Index(TOKEN_2, "IDENT")) && Lx.Truthy(Lx.Index(Lx.Index(self_6, "Structs"), structName))) )
							{
								Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "IDENT"));
								object? structData = Lx.Index(Lx.Index(self_6, "Structs"), structName);
								varType = Lx.Index(self_6, "TokenData");
								varSize = 0.0;
								isStruct = true;
							}
							else if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "MatchToken", Lx.Index(TOKEN_2, "TYPE")))) )
							{
								varType = Lx.Index(self_6, "TokenData");
								varSize = 1.0;
								if ( Lx.Eq(varType, 5.0) )
								{
									varSize = 4.0;
								}
								isStruct = false;
							}
						}
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Compile a single statement
		Lx.SetIndex(Lx.G["HCOMP"], "Statement", new LuaFn( __a =>
				{
					object? self_7 = Lx.Arg(__a, 0);
					var _t41 = new object?[] { Lx.Index(self_7, "TOKEN"), Lx.Index(self_7, "TOKENSET") };
					object? TOKEN_3 = Lx.At(_t41, 0);
					object? TOKENSET_3 = Lx.At(_t41, 1);
					// Parse code for absolute labels and define (LABEL:) 
					if ( Lx.Eq(Lx.Index(self_7, "CurrentToken"), 1.0) )
					{
						while ( !(Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "EOF"))))) )
						{
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "IDENT")))) )
							{
								if ( Lx.Eq(Lx.First(Lx.CallM(self_7, "PeekToken")), Lx.Index(TOKEN_3, "DCOLON")) )
								{
									object? label_4 = Lx.First(Lx.CallM(self_7, "DefineLabel", Lx.Index(self_7, "TokenData")));
									Lx.SetIndex(label_4, "Type", "Pointer");
									Lx.SetIndex(label_4, "Defined", true);
								}
								else
								{
									Lx.CallM(self_7, "PreviousToken");
								}
							}
							Lx.CallM(self_7, "NextToken");
						}
						Lx.SetIndex(self_7, "CurrentToken", 1.0);
					}
					// Parse end of line colon
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COLON")))) )
					{
						return new object?[] { true };
					}
					// Check for EOF
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "EOF")))) )
					{
						return new object?[] { false };
					}
					// Parse variable/function definition
					object? exportSymbol = Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "EXPORT")));
					object? inlineFunction = Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "INLINE")));
					object? forwardFunction = Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "FORWARD")));
					object? registerValue = Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "LREGISTER")));
					if ( Lx.Eq(Lx.First(Lx.CallM(self_7, "PeekToken")), Lx.Index(TOKEN_3, "TYPE")) )
					{
						if ( Lx.Truthy(inlineFunction) )
						{
							Lx.SetIndex(self_7, "GenerateInlineFunction", true);
							Lx.SetIndex(self_7, "InlineFunctionCode", new LuaT());
						}
						var _t42 = Lx.CallM(self_7, "DefineVariable", false, forwardFunction, registerValue);
						object? isDefined = Lx.At(_t42, 0);
						object? variableList = Lx.At(_t42, 1);
						object? functionName = Lx.At(_t42, 2);
						object? returnType_2 = Lx.At(_t42, 3);
						object? returnPtrLevel = Lx.At(_t42, 4);
						if ( Lx.Truthy(isDefined) )
						{
							if ( Lx.Truthy(functionName) )
							{
								Lx.SetIndex(Lx.Index(self_7, "Functions"), functionName, Lx.Tbl(("FunctionName", functionName), ("Parameters", variableList), ("ReturnType", returnType_2), ("ReturnPtrLevel", returnPtrLevel)));
								if ( Lx.Truthy(exportSymbol) )
								{
									Lx.SetIndex(Lx.Index(self_7, "ExportedSymbols"), functionName, Lx.Index(Lx.Index(self_7, "Functions"), functionName));
								}
								if ( Lx.Truthy(inlineFunction) )
								{
									Lx.SetIndex(self_7, "GenerateInlineFunction", functionName);
								}
							}
							else
							{
								if ( Lx.Truthy(exportSymbol) )
								{
									Lx.CallM(self_7, "Error", "Exporting variables not supported right now by the compiler");
								}
							}
						}
						if ( (Lx.Truthy(inlineFunction) && !(Lx.Truthy(functionName))) )
						{
							Lx.CallM(self_7, "Error", "Can only inline functions");
						}
						if ( (Lx.Truthy(forwardFunction) && !(Lx.Truthy(functionName))) )
						{
							Lx.CallM(self_7, "Error", "Can only forward-declare functions");
						}
						return new object?[] { isDefined };
					}
					// Peek structure definition
					var _t43 = Lx.CallM(self_7, "PeekToken", 0.0, true);
					object? nextToken_2 = Lx.At(_t43, 0);
					object? structName_2 = Lx.At(_t43, 1);
					if ( (Lx.Eq(nextToken_2, Lx.Index(TOKEN_3, "IDENT")) && Lx.Truthy(Lx.Index(Lx.Index(self_7, "Structs"), structName_2))) )
					{
						Lx.CallM(self_7, "DefineVariable");
						return new object?[] { true };
					}
					if ( (((Lx.Truthy(inlineFunction) || Lx.Truthy(exportSymbol)) || Lx.Truthy(forwardFunction)) || Lx.Truthy(registerValue)) )
					{
						Lx.CallM(self_7, "Error", "Function definition or symbol definition expected");
					}
					// Parse preserve/zap
					if ( (Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "PRESERVE")))) || Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "ZAP"))))) )
					{
						object? tokenType = Lx.Index(self_7, "TokenType");
						if ( Lx.Gt(Lx.Index(self_7, "BlockDepth"), 0.0) )
						{
							while ( (Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "REGISTER")))) || Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "IDENT"))))) )
							{
								// Don't error on catching a variable being used near a zap/preserve
								if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKENSET_3, "OPERATORS")))) )
								{
									// move back 2 tokens and then re-parse this
									Lx.CallM(self_7, "PreviousToken");
									Lx.CallM(self_7, "PreviousToken");
									return Lx.CallM(self_7, "Statement");
								}
								if ( Lx.Eq(Lx.Index(self_7, "TokenType"), Lx.Index(TOKEN_3, "IDENT")) )
								{
									if ( Lx.Truthy(Lx.Index(Lx.Index(self_7, "RegisterIdentities"), Lx.Index(self_7, "TokenData"))) )
									{
										if ( Lx.Eq(tokenType, Lx.Index(TOKEN_3, "PRESERVE")) )
										{
											Lx.CallM(self_7, "Error", "Trying to preserve a register variable");
										}
										if ( Lx.Eq(Lx.Index(Lx.Index(self_7, "RegisterIdentities"), Lx.Index(self_7, "TokenData")), Lx.Unm(1.0)) )
										{
											Lx.CallM(self_7, "Error", "Trying to zap variable twice");
										}
										Lx.SetIndex(Lx.Index(self_7, "BusyRegisters"), Lx.Index(Lx.Index(self_7, "RegisterIdentities"), Lx.Index(self_7, "TokenData")), Lx.Eq(tokenType, Lx.Index(TOKEN_3, "PRESERVE")));
										Lx.SetIndex(Lx.Index(self_7, "RegisterIdentities"), Lx.Index(self_7, "TokenData"), Lx.Unm(1.0)); // so we can error on attempted use after zap
										if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "MINUS")))) )
										{
											Lx.CallM(self_7, "Error", "Cannot zap ranges using register variables");
										}
									}
									else
									{
										if ( Lx.Eq(tokenType, Lx.Index(TOKEN_3, "PRESERVE")) )
										{
											Lx.CallM(self_7, "Error", "Trying to preserve a variable");
										}
										Lx.CallM(self_7, "Error", "Trying to zap a non register variable");
									}
								}
								if ( Lx.Eq(Lx.Index(self_7, "TokenType"), Lx.Index(TOKEN_3, "REGISTER")) )
								{
									object? prevTokenData = Lx.Index(self_7, "TokenData");
									Lx.SetIndex(Lx.Index(self_7, "BusyRegisters"), Lx.Index(self_7, "TokenData"), Lx.Eq(tokenType, Lx.Index(TOKEN_3, "PRESERVE")));
									if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "MINUS")))) ) // match range of registers
									{
										if ( (Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "REGISTER")))) || Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "IDENT"))))) )
										{
											if ( Lx.Eq(Lx.Index(self_7, "TokenType"), Lx.Index(TOKEN_3, "IDENT")) )
											{
												Lx.CallM(self_7, "Error", "Cannot zap ranges using register variables");
											}
											if ( Lx.Gt(prevTokenData, Lx.Index(self_7, "TokenData")) )
											{
												Lx.CallM(self_7, "Error", "Start of register range is greater than end of register range");
											}
											{
												double _t44 = Lx.N(prevTokenData), _t45 = Lx.N(Lx.Index(self_7, "TokenData")), _t46 = Lx.N(1.0);
												for ( ; _t46 > 0 ? _t44 <= _t45 : _t44 >= _t45; _t44 += _t46 )
												{
													object? i_9 = _t44;
													if ( !Lx.Eq(Lx.Index(Lx.Index(self_7, "RegisterName"), i_9), "N/A") )
													{
														Lx.SetIndex(Lx.Index(self_7, "BusyRegisters"), i_9, Lx.Eq(tokenType, Lx.Index(TOKEN_3, "PRESERVE")));
													}
												}
											}
										}
										else
										{
											Lx.CallM(self_7, "Error", "Invalid register range");
										}
									}
								}
								Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COMMA"));
							}
							Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COLON"));
							return new object?[] { true };
						}
						else
						{
							Lx.CallM(self_7, "Error", "Can only zap/preserve registers inside functions/local blocks");
						}
					}
					// Parse assembly instruction
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "OPCODE")))) )
					{
						return Lx.CallM(self_7, "Opcode");
					}
					// Parse STRUCT macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "STRUCT")))) )
					{
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "IDENT"));
						object? structName_3 = Lx.Index(self_7, "TokenData");
						// Create structure
						Lx.SetIndex(Lx.Index(self_7, "Structs"), structName_3, new LuaT());
						Lx.SetIndex(Lx.Index(self_7, "StructSize"), structName_3, 0.0);
						// Populate structure
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "LBRACKET"));
						while ( (!(Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "RBRACKET"))))) && !(Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "EOF")))))) )
						{
							var _t47 = Lx.CallM(self_7, "DefineVariable", false, false, false, true);
							object? __3 = Lx.At(_t47, 0);
							object? variableList_2 = Lx.At(_t47, 1);
							foreach ( var _t48 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], variableList_2), 2) )
							{
								object? __4 = _t48[0];
								object? variableData = _t48[1];
								Lx.SetIndex(variableData, "Offset", Lx.Index(Lx.Index(self_7, "StructSize"), structName_3));
								Lx.SetIndex(Lx.Index(Lx.Index(self_7, "Structs"), structName_3), Lx.Index(variableData, "Name"), variableData);
								Lx.SetIndex(Lx.Index(self_7, "StructSize"), structName_3, Lx.Add(Lx.Index(Lx.Index(self_7, "StructSize"), structName_3), Lx.Index(variableData, "Size")));
							}
							Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "COLON"));
						}
						return new object?[] { true };
					}
					// Parse VECTOR macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "VECTOR")))) )
					{
						if ( Lx.Gt(Lx.Index(self_7, "BlockDepth"), 0.0) )
						{
							Lx.CallM(self_7, "Warning", "Defining a vector inside a function block might cause issues");
						}
						// Vector type (VEC2F, etc)
						object? vectorType = Lx.Index(self_7, "TokenData");
						// Vector name
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "IDENT"));
						object? vectorName = Lx.Index(self_7, "TokenData");
						// Create leaf and label for vector name
						object? vectorNameLabelLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(vectorNameLabelLeaf, "Opcode", "LABEL");
						object? vectorNameLabel = Lx.First(Lx.CallM(self_7, "DefineLabel", vectorName));
						Lx.SetIndex(vectorNameLabel, "Type", "Pointer");
						Lx.SetIndex(vectorNameLabel, "Defined", true);
						Lx.SetIndex(vectorNameLabel, "Leaf", vectorNameLabelLeaf);
						Lx.SetIndex(vectorNameLabel, "DebugAsVector", Lx.Len(Lx.Index(VectorSyntax, vectorType)));
						Lx.SetIndex(vectorNameLabelLeaf, "Label", vectorNameLabel);
						Lx.CallM(self_7, "AddLeafToTail", vectorNameLabelLeaf);
						// Create leaves for all vector labels and their data
						object? vectorLeaves = new LuaT();
						foreach ( var _t49 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(VectorSyntax, vectorType)), 2) )
						{
							object? index = _t49[0];
							object? labelNames = _t49[1];
							// Create leaves for labels
							foreach ( var _t50 in Lx.ForIn(Lx.Call(Lx.G["pairs"], labelNames), 2) )
							{
								object? labelIndex = _t50[0];
								object? labelName_2 = _t50[1];
								object? vectorLabelLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
								Lx.SetIndex(vectorLabelLeaf, "Opcode", "LABEL");
								object? vectorLabel = Lx.First(Lx.CallM(self_7, "GetLabel", Lx.Concat(vectorName, Lx.Concat(".", labelName_2))));
								Lx.SetIndex(vectorLabel, "Type", "Pointer");
								Lx.SetIndex(vectorLabel, "Defined", true);
								Lx.SetIndex(vectorLabel, "Leaf", vectorLabelLeaf);
								Lx.SetIndex(vectorLabelLeaf, "Label", vectorLabel);
								Lx.CallM(self_7, "AddLeafToTail", vectorLabelLeaf);
							}
							// Create leaf for data
							Lx.SetIndex(vectorLeaves, index, Lx.First(Lx.CallM(self_7, "NewLeaf")));
							Lx.SetIndex(Lx.Index(vectorLeaves, index), "Opcode", "DATA");
							Lx.SetIndex(Lx.Index(vectorLeaves, index), "Data", Lx.Tbl((1.0, 0.0)));
							Lx.CallM(self_7, "AddLeafToTail", Lx.Index(vectorLeaves, index));
							if ( Lx.Eq(vectorType, "COLOR") )
							{
								Lx.SetIndex(Lx.Index(vectorLeaves, index), "Data", Lx.Tbl((1.0, 255.0)));
							}
						}
						// Parse initialization
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", true);
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COMMA")))) )
						{
							foreach ( var _t51 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(VectorSyntax, vectorType)), 2) )
							{
								object? index_2 = _t51[0];
								object? labelNames_2 = _t51[1];
								var _t52 = Lx.CallM(self_7, "ConstantExpression", false);
								object? c_5 = Lx.At(_t52, 0);
								object? v_6 = Lx.At(_t52, 1);
								object? e_2 = Lx.At(_t52, 2);
								if ( Lx.Truthy(c_5) )
								{
									Lx.SetIndex(Lx.Index(Lx.Index(vectorLeaves, index_2), "Data"), 1.0, Lx.Or(v_6, () => e_2));
								}
								else
								{
									Lx.CallM(self_7, "Error", "Vector initialization must be constant");
								}
								if ( (Lx.Eq(index_2, Lx.Len(Lx.Index(VectorSyntax, vectorType))) && Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COMMA"))))) )
								{
									Lx.CallM(self_7, "Error", "Too much values for intialization");
								}
								if ( (Lx.Lt(index_2, Lx.Len(Lx.Index(VectorSyntax, vectorType))) && !(Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COMMA")))))) )
								{
									return new object?[] { true };
								}
							}
						}
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", false);
						return new object?[] { true };
					}
					// Parse DATA macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "DATA")))) )
					{
						object? jmpLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(jmpLeaf, "Opcode", "jmp");
						Lx.SetIndex(Lx.Index(jmpLeaf, "Operands"), 1.0, Lx.Tbl(("Constant", Lx.Tbl((1.0, Lx.Tbl(("Type", Lx.Index(TOKEN_3, "IDENT")), ("Data", "_code"), ("Position", Lx.First(Lx.CallM(self_7, "CurrentSourcePosition")))))))));
						Lx.CallM(self_7, "AddLeafToTail", jmpLeaf);
						return new object?[] { true };
					}
					// Parse CODE macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "CODE")))) )
					{
						object? label_5 = Lx.First(Lx.CallM(self_7, "DefineLabel", "_code"));
						Lx.SetIndex(label_5, "Type", "Pointer");
						Lx.SetIndex(label_5, "Leaf", Lx.First(Lx.CallM(self_7, "NewLeaf")));
						Lx.SetIndex(Lx.Index(label_5, "Leaf"), "Opcode", "LABEL");
						Lx.SetIndex(Lx.Index(label_5, "Leaf"), "Label", label_5);
						Lx.CallM(self_7, "AddLeafToTail", Lx.Index(label_5, "Leaf"));
						return new object?[] { true };
					}
					// Parse ORG macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "ORG")))) )
					{
						// org x
						object? markerLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(markerLeaf, "Opcode", "MARKER");
						var _t53 = Lx.CallM(self_7, "ConstantExpression", true);
						object? c_6 = Lx.At(_t53, 0);
						object? v_7 = Lx.At(_t53, 1);
						if ( Lx.Truthy(c_6) )
						{
							Lx.SetIndex(markerLeaf, "SetWritePointer", v_7);
						}
						else
						{
							Lx.CallM(self_7, "Error", "ORG offset must be constant");
						}
						Lx.CallM(self_7, "AddLeafToTail", markerLeaf);
						return new object?[] { true };
					}
					// Parse OFFSET macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "OFFSET")))) )
					{
						// offset x
						object? markerLeaf_2 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(markerLeaf_2, "Opcode", "MARKER");
						var _t54 = Lx.CallM(self_7, "ConstantExpression", true);
						object? c_7 = Lx.At(_t54, 0);
						object? v_8 = Lx.At(_t54, 1);
						if ( Lx.Truthy(c_7) )
						{
							Lx.SetIndex(markerLeaf_2, "SetPointerOffset", v_8);
						}
						else
						{
							Lx.CallM(self_7, "Error", "OFFSET offset must be constant");
						}
						Lx.CallM(self_7, "AddLeafToTail", markerLeaf_2);
						return new object?[] { true };
					}
					// Parse DB macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "DB")))) )
					{
						// db 1,...
						Lx.SetIndex(self_7, "IgnoreStringInExpression", true);
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", true);
						object? dbLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(dbLeaf, "Opcode", "DATA");
						Lx.SetIndex(dbLeaf, "Data", new LuaT());
						var _t55 = Lx.CallM(self_7, "ConstantExpression", false);
						object? c_8 = Lx.At(_t55, 0);
						object? v_9 = Lx.At(_t55, 1);
						object? e_3 = Lx.At(_t55, 2);
						while ( (Lx.Truthy(c_8) || Lx.Eq(Lx.First(Lx.CallM(self_7, "PeekToken")), Lx.Index(TOKEN_3, "STRING"))) )
						{
							// Insert data into leaf
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "STRING")))) )
							{
								Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(dbLeaf, "Data"), Lx.Index(self_7, "TokenData"));
							}
							else
							{
								Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(dbLeaf, "Data"), Lx.Or(v_9, () => e_3));
							}
							// Only keep parsing if next token is comma
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COMMA")))) )
							{
								var _t56 = Lx.CallM(self_7, "ConstantExpression", false);
								c_8 = Lx.At(_t56, 0);
								v_9 = Lx.At(_t56, 1);
								e_3 = Lx.At(_t56, 2);
							}
							else
							{
								c_8 = false;
							}
						}
						Lx.SetIndex(self_7, "IgnoreStringInExpression", false);
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", false);
						Lx.CallM(self_7, "AddLeafToTail", dbLeaf);
						return new object?[] { true };
					}
					// Parse STRING macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "STRALLOC")))) )
					{
						// string name,1,...
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "IDENT"));
						// Create leaf and label for vector name
						object? stringNameLabelLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(stringNameLabelLeaf, "Opcode", "LABEL");
						object? stringNameLabel = Lx.First(Lx.CallM(self_7, "DefineLabel", Lx.Index(self_7, "TokenData")));
						Lx.SetIndex(stringNameLabel, "Type", "Pointer");
						Lx.SetIndex(stringNameLabel, "Defined", true);
						Lx.SetIndex(stringNameLabel, "Leaf", stringNameLabelLeaf);
						Lx.SetIndex(stringNameLabelLeaf, "Label", stringNameLabel);
						Lx.CallM(self_7, "AddLeafToTail", stringNameLabelLeaf);
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "COMMA"));
						Lx.SetIndex(self_7, "IgnoreStringInExpression", true);
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", true);
						object? stringLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(stringLeaf, "Opcode", "DATA");
						Lx.SetIndex(stringLeaf, "Data", new LuaT());
						var _t57 = Lx.CallM(self_7, "ConstantExpression", false);
						object? c_9 = Lx.At(_t57, 0);
						object? v_10 = Lx.At(_t57, 1);
						object? e_4 = Lx.At(_t57, 2);
						while ( (Lx.Truthy(c_9) || Lx.Eq(Lx.First(Lx.CallM(self_7, "PeekToken")), Lx.Index(TOKEN_3, "STRING"))) )
						{
							// Insert data into leaf
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "STRING")))) )
							{
								Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(stringLeaf, "Data"), Lx.Index(self_7, "TokenData"));
							}
							else
							{
								Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(stringLeaf, "Data"), Lx.Or(v_10, () => e_4));
							}
							// Only keep parsing if next token is comma
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COMMA")))) )
							{
								var _t58 = Lx.CallM(self_7, "ConstantExpression", false);
								c_9 = Lx.At(_t58, 0);
								v_10 = Lx.At(_t58, 1);
								e_4 = Lx.At(_t58, 2);
							}
							else
							{
								c_9 = false;
							}
						}
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(stringLeaf, "Data"), 0.0);
						Lx.SetIndex(self_7, "IgnoreStringInExpression", false);
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", false);
						Lx.CallM(self_7, "AddLeafToTail", stringLeaf);
						return new object?[] { true };
					}
					// Parse DEFINE macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "DEFINE")))) )
					{
						// define label,value
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "IDENT"));
						object? defineLabel = Lx.First(Lx.CallM(self_7, "DefineLabel", Lx.Index(self_7, "TokenData")));
						Lx.SetIndex(defineLabel, "Type", "Pointer");
						Lx.SetIndex(defineLabel, "Defined", true);
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "COMMA"));
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", true);
						var _t59 = Lx.CallM(self_7, "ConstantExpression", false);
						object? c_10 = Lx.At(_t59, 0);
						object? v_11 = Lx.At(_t59, 1);
						object? e_5 = Lx.At(_t59, 2);
						if ( Lx.Truthy(c_10) )
						{
							if ( Lx.Truthy(v_11) )
							{
								Lx.SetIndex(defineLabel, "Value", v_11);
							}
							else
							{
								Lx.SetIndex(defineLabel, "Expression", e_5);
							}
						}
						else
						{
							Lx.CallM(self_7, "Error", "Define value must be constant");
						}
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", false);
						return new object?[] { true };
					}
					// Parse ALLOC macro
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "ALLOC")))) )
					{
						// alloc label,size,value
						// alloc label,value
						// alloc label
						// alloc size
						object? allocLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						var _t60 = new object?[] { null, 1.0, 0.0 };
						object? allocLabel = Lx.At(_t60, 0);
						object? allocSize = Lx.At(_t60, 1);
						object? allocValue = Lx.At(_t60, 2);
						object? expectSize = false;
						Lx.SetIndex(allocLeaf, "Opcode", "DATA");
						// Add a label to this alloc
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "IDENT")))) )
						{
							allocLabel = Lx.First(Lx.CallM(self_7, "DefineLabel", Lx.Index(self_7, "TokenData")));
							Lx.SetIndex(allocLabel, "Type", "Pointer");
							Lx.SetIndex(allocLabel, "Defined", true);
							Lx.SetIndex(allocLabel, "DebugAsVariable", true);
							Lx.SetIndex(allocLabel, "Leaf", allocLeaf);
							Lx.SetIndex(allocLeaf, "Label", allocLabel);
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COMMA")))) )
							{
								expectSize = true;
							}
						}
						// Read size
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", true);
						if ( (!(Lx.Truthy(allocLabel)) || Lx.Truthy(expectSize)) )
						{
							var _t61 = Lx.CallM(self_7, "ConstantExpression", true); // need precise value here, no ptrs allowed
							object? c_11 = Lx.At(_t61, 0);
							object? v_12 = Lx.At(_t61, 1);
							if ( Lx.Truthy(c_11) )
							{
								allocSize = v_12;
							}
							else
							{
								Lx.CallM(self_7, "Error", "Alloc size must be constant");
							}
						}
						if ( (Lx.Truthy(allocLabel) && Lx.Truthy(expectSize)) )
						{
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COMMA")))) )
							{
								var _t62 = Lx.CallM(self_7, "ConstantExpression", true); // need precise value here, no ptrs allowed
								object? c_12 = Lx.At(_t62, 0);
								object? v_13 = Lx.At(_t62, 1);
								if ( Lx.Truthy(c_12) )
								{
									allocValue = v_13;
								}
								else
								{
									Lx.CallM(self_7, "Error", "Alloc value must be constant");
								}
							}
							else
							{
								allocValue = allocSize;
								allocSize = 1.0;
							}
						}
						Lx.SetIndex(self_7, "MostLikelyConstantExpression", false);
						// Initialize alloc
						Lx.SetIndex(allocLeaf, "ZeroPadding", allocSize);
						Lx.CallM(self_7, "AddLeafToTail", allocLeaf);
						return new object?[] { true };
					}
					// Parse RETURN
					if ( (Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "RETURN")))) && Lx.Truthy(Lx.Index(self_7, "HeadLeaf"))) )
					{
						if ( !(Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COLON"))))) )
						{
							object? returnExpression = Lx.First(Lx.CallM(self_7, "Expression"));
							object? copyLargeVariable = false;
							if ( Lx.Truthy(Lx.Index(Lx.Index(self_7, "StructSize"), Lx.Index(Lx.Index(self_7, "CurFunction"), "ReturnType"))) )
							{
								copyLargeVariable = true; // Converts this to automatically return ptr to large variable
							}
							object? returnLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							object? preReturnLeaf = null, postReturnLeaf = null;
							if ( Lx.Truthy(copyLargeVariable) )
							{
								object? finalReturnExpression = returnExpression;
								Lx.SetIndex(returnLeaf, "Opcode", "mov");
								Lx.SetIndex(Lx.Index(returnLeaf, "Operands"), 1.0, Lx.Tbl(("Register", 1.0)));
								if ( Lx.Truthy(Lx.Index(returnExpression, "Stack")) )
								{
									finalReturnExpression = Lx.Tbl(("Register", 8.0)); // EBP, the stack frame register, where the stack ptr is local to
									postReturnLeaf = Lx.First(Lx.CallM(self_7, "NewOpcode", "add", Lx.Index(Lx.Index(returnLeaf, "Operands"), 1.0), Lx.Tbl(("Constant", Lx.Index(returnExpression, "Stack")))));
								}
								// MOV EAX,EBP
								// ADD EAX,(stack-pos)
								Lx.SetIndex(Lx.Index(returnLeaf, "Operands"), 2.0, finalReturnExpression);
								Lx.SetIndex(returnLeaf, "ExplictAssign", true);
							}
							else
							{
								Lx.SetIndex(returnLeaf, "Opcode", "mov");
								Lx.SetIndex(Lx.Index(returnLeaf, "Operands"), 1.0, Lx.Tbl(("Register", 1.0)));
								Lx.SetIndex(Lx.Index(returnLeaf, "Operands"), 2.0, returnExpression);
								Lx.SetIndex(returnLeaf, "ExplictAssign", true);
							}
							if ( Lx.Truthy(preReturnLeaf) )
							{
								Lx.CallM(self_7, "AddLeafToTail", preReturnLeaf);
							}
							Lx.CallM(self_7, "AddLeafToTail", returnLeaf);
							if ( Lx.Truthy(postReturnLeaf) )
							{
								Lx.CallM(self_7, "AddLeafToTail", postReturnLeaf);
							}
						}
						Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COLON"));
						// Check if this is the last return in the function
						//    if self:MatchToken(TOKEN.RBRACKET) then
						//      if self.BlockDepth > 0 then
						//        self:BlockEnd()
						//        return true
						//      else
						//        self:Error("Unexpected bracket")
						//      end
						//    end
						if ( !(Lx.Truthy(Lx.Index(self_7, "GenerateInlineFunction"))) )
						{
							// Create leaf for exiting local scope
							object? leaveLeaf_2 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(leaveLeaf_2, "Opcode", "leave");
							if ( ((!Lx.Eq(Lx.Index(self_7, "StackPointer"), 0.0) || !Lx.Eq(Lx.Index(self_7, "ParameterPointer"), 0.0)) || Lx.Truthy(Lx.Index(Lx.Index(self_7, "Settings"), "AlwaysEnterLeave"))) )
							{
								Lx.CallM(self_7, "AddLeafToTail", leaveLeaf_2);
							}
							// Create leaf for returning from call
							object? retLeaf_2 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(retLeaf_2, "Opcode", "ret");
							Lx.CallM(self_7, "AddLeafToTail", retLeaf_2);
						}
						return new object?[] { true };
					}
					// Parse IF syntax
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "IF")))) )
					{
						// Parse condition
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "LPAREN"));
						object? firstToken = Lx.Index(self_7, "CurrentToken");
						Lx.CallM(self_7, "SaveParserState");
						object? conditionLeaf = Lx.First(Lx.CallM(self_7, "Expression"));
						object? conditionText = Lx.Concat("if (", Lx.Concat(Lx.First(Lx.CallMA(self_7, "PrintTokens", Lx.CallM(self_7, "GetSavedTokens", firstToken))), ")"));
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "RPAREN"));
						// Enter the IF block
						object? needBlock_2 = Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "LBRACKET")));
						Lx.CallM(self_7, "BlockStart", "IF");
						// Calculate condition
						object? cmpLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(cmpLeaf, "Opcode", "cmp");
						Lx.SetIndex(Lx.Index(cmpLeaf, "Operands"), 1.0, Lx.Tbl(("Constant", 0.0)));
						Lx.SetIndex(Lx.Index(cmpLeaf, "Operands"), 2.0, conditionLeaf);
						Lx.SetIndex(cmpLeaf, "Comment", conditionText);
						Lx.CallM(self_7, "AddLeafToTail", cmpLeaf);
						// Create label for conditional break (if condition is false)
						object? conditionalBreakLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						object? conditionalBreak = Lx.First(Lx.CallM(self_7, "GetTempLabel"));
						Lx.SetIndex(conditionalBreakLeaf, "Opcode", "LABEL");
						Lx.SetIndex(conditionalBreak, "Type", "Pointer");
						Lx.SetIndex(conditionalBreak, "Leaf", conditionalBreakLeaf);
						Lx.SetIndex(conditionalBreakLeaf, "Label", conditionalBreak);
						Lx.SetIndex(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "ConditionalBreak", conditionalBreakLeaf);
						//    self:AddLeafToTail(conditionalBreakLeaf)
						// Generate conditional jump over the block
						object? jumpLeaf_2 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(jumpLeaf_2, "Opcode", "jge");
						Lx.SetIndex(Lx.Index(jumpLeaf_2, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", Lx.Index(conditionalBreakLeaf, "Label"))));
						Lx.CallM(self_7, "AddLeafToTail", jumpLeaf_2);
						if ( !(Lx.Truthy(needBlock_2)) )
						{
							// Parse next statement if dont need a block
							Lx.CallM(self_7, "Statement");
							// End the IF block early
							Lx.CallM(self_7, "BlockEnd");
							// Add exit label
							Lx.CallM(self_7, "AddLeafToTail", conditionalBreakLeaf);
							// Check for out-of-block ELSE
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "ELSE")))) )
							{
								Lx.CallM(self_7, "ParseElse", false);
							}
						}
						//    else
						//      self:AddLeafToTail(conditionalBreak)
						//      self.SpecialLeaf[#self.SpecialLeaf].ConditionalBreak = jumpLeaf
						return new object?[] { true };
					}
					// Parse WHILE syntax
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "WHILE")))) )
					{
						object? returnLabel = null;
						// Parse condition
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "LPAREN"));
						object? firstToken_2 = Lx.Index(self_7, "CurrentToken");
						Lx.CallM(self_7, "SaveParserState");
						object? conditionLeaf_2 = Lx.First(Lx.CallM(self_7, "Expression"));
						object? conditionText_2 = Lx.Concat("if (", Lx.First(Lx.CallMA(self_7, "PrintTokens", Lx.CallM(self_7, "GetSavedTokens", firstToken_2))));
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "RPAREN"));
						// Enter the WHILE block
						object? needBlock_3 = Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "LBRACKET")));
						if ( Lx.Truthy(needBlock_3) )
						{
							Lx.CallM(self_7, "BlockStart", "WHILE");
						}
						if ( !(Lx.Truthy(needBlock_3)) )
						{
							// Generate return label
							object? returnLabelLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							returnLabel = Lx.First(Lx.CallM(self_7, "GetTempLabel"));
							Lx.SetIndex(returnLabelLeaf, "Opcode", "LABEL");
							Lx.SetIndex(returnLabel, "Type", "Pointer");
							Lx.SetIndex(returnLabel, "Leaf", returnLabelLeaf);
							Lx.SetIndex(returnLabelLeaf, "Label", returnLabel);
							Lx.CallM(self_7, "AddLeafToTail", returnLabelLeaf);
						}
						// Calculate condition
						object? cmpLeaf_2 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(cmpLeaf_2, "Opcode", "cmp");
						Lx.SetIndex(Lx.Index(cmpLeaf_2, "Operands"), 1.0, Lx.Tbl(("Constant", 0.0)));
						Lx.SetIndex(Lx.Index(cmpLeaf_2, "Operands"), 2.0, conditionLeaf_2);
						Lx.SetIndex(cmpLeaf_2, "Comment", conditionText_2);
						Lx.CallM(self_7, "AddLeafToTail", cmpLeaf_2);
						if ( !(Lx.Truthy(needBlock_3)) )
						{
							// Generate conditional jump over the block
							object? jumpOverLabelLeaf_2 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							object? jumpOverLabel_2 = Lx.First(Lx.CallM(self_7, "GetTempLabel"));
							Lx.SetIndex(jumpOverLabelLeaf_2, "Opcode", "LABEL");
							Lx.SetIndex(jumpOverLabel_2, "Type", "Pointer");
							Lx.SetIndex(jumpOverLabel_2, "Leaf", jumpOverLabelLeaf_2);
							Lx.SetIndex(jumpOverLabelLeaf_2, "Label", jumpOverLabel_2);
							object? jumpOverLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(jumpOverLeaf, "Opcode", "jz");
							Lx.SetIndex(Lx.Index(jumpOverLeaf, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", jumpOverLabel_2)));
							Lx.CallM(self_7, "AddLeafToTail", jumpOverLeaf);
							// Parse next statement if dont need a block
							Lx.CallM(self_7, "Statement");
							// Generate the jump back leaf
							object? jumpBackLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(jumpBackLeaf, "Opcode", "jmp");
							Lx.SetIndex(Lx.Index(jumpBackLeaf, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", returnLabel)));
							Lx.CallM(self_7, "AddLeafToTail", jumpBackLeaf);
							// Add exit label
							Lx.CallM(self_7, "AddLeafToTail", jumpOverLabelLeaf_2);
						}
						else
						{
							// Generate conditional jump over the block
							object? jumpOverLeaf_2 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(jumpOverLeaf_2, "Opcode", "jz");
							Lx.SetIndex(Lx.Index(jumpOverLeaf_2, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "Break"), "Label"))));
							Lx.CallM(self_7, "AddLeafToTail", jumpOverLeaf_2);
							// Set the jump back leaf
							Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "JumpBack"), "Opcode", "jmp");
							Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "JumpBack"), "Operands"), 1.0, Lx.Tbl(("PointerToLabel", Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "Continue"), "Label"))));
						}
						return new object?[] { true };
					}
					// Parse FOR syntax
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "FOR")))) )
					{
						object? returnLabel_2 = null;
						// Parse syntax
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "LPAREN"));
						object? initLeaf = Lx.First(Lx.CallM(self_7, "Expression"));
						Lx.SetIndex(initLeaf, "Comment", "init loop");
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "COLON"));
						object? conditionLeaf_3 = Lx.First(Lx.CallM(self_7, "Expression"));
						Lx.SetIndex(conditionLeaf_3, "Comment", "condition");
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "COLON"));
						object? stepLeaf = Lx.First(Lx.CallM(self_7, "Expression"));
						Lx.SetIndex(stepLeaf, "Comment", "loop step");
						Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "RPAREN"));
						Lx.CallM(self_7, "AddLeafToTail", initLeaf);
						// Save stepLeaf for inlining continue
						Lx.SetIndex(self_7, "CurrentStepLeaf", stepLeaf);
						// Enter the FOR block
						object? needBlock_4 = Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "LBRACKET")));
						if ( Lx.Truthy(needBlock_4) )
						{
							Lx.CallM(self_7, "BlockStart", "FOR");
						}
						if ( !(Lx.Truthy(needBlock_4)) )
						{
							// Generate return label
							object? returnLabelLeaf_2 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							returnLabel_2 = Lx.First(Lx.CallM(self_7, "GetTempLabel"));
							Lx.SetIndex(returnLabelLeaf_2, "Opcode", "LABEL");
							Lx.SetIndex(returnLabel_2, "Type", "Pointer");
							Lx.SetIndex(returnLabel_2, "Leaf", returnLabelLeaf_2);
							Lx.SetIndex(returnLabelLeaf_2, "Label", returnLabel_2);
							Lx.CallM(self_7, "AddLeafToTail", returnLabelLeaf_2);
						}
						// Calculate condition
						object? cmpLeaf_3 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(cmpLeaf_3, "Opcode", "cmp");
						Lx.SetIndex(Lx.Index(cmpLeaf_3, "Operands"), 1.0, Lx.Tbl(("Constant", 0.0)));
						Lx.SetIndex(Lx.Index(cmpLeaf_3, "Operands"), 2.0, conditionLeaf_3);
						Lx.CallM(self_7, "AddLeafToTail", cmpLeaf_3);
						if ( !(Lx.Truthy(needBlock_4)) )
						{
							// Generate conditional jump over the block
							object? jumpOverLabelLeaf_3 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							object? jumpOverLabel_3 = Lx.First(Lx.CallM(self_7, "GetTempLabel"));
							Lx.SetIndex(jumpOverLabelLeaf_3, "Opcode", "LABEL");
							Lx.SetIndex(jumpOverLabel_3, "Type", "Pointer");
							Lx.SetIndex(jumpOverLabel_3, "Leaf", jumpOverLabelLeaf_3);
							Lx.SetIndex(jumpOverLabelLeaf_3, "Label", jumpOverLabel_3);
							object? jumpOverLeaf_3 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(jumpOverLeaf_3, "Opcode", "jz");
							Lx.SetIndex(Lx.Index(jumpOverLeaf_3, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", jumpOverLabel_3)));
							Lx.CallM(self_7, "AddLeafToTail", jumpOverLeaf_3);
							// Parse next statement if dont need a block
							Lx.CallM(self_7, "Statement");
							// Generate the jump back leaf
							object? jumpBackLeaf_2 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(jumpBackLeaf_2, "Opcode", "jmp");
							Lx.SetIndex(Lx.Index(jumpBackLeaf_2, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", returnLabel_2)));
							Lx.CallM(self_7, "AddLeafToTail", stepLeaf);
							Lx.CallM(self_7, "AddLeafToTail", jumpBackLeaf_2);
							// Add exit label
							Lx.CallM(self_7, "AddLeafToTail", jumpOverLabelLeaf_3);
						}
						else
						{
							// Generate conditional jump over the block
							object? jumpOverLeaf_4 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(jumpOverLeaf_4, "Opcode", "jz");
							Lx.SetIndex(Lx.Index(jumpOverLeaf_4, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "Break"), "Label"))));
							Lx.CallM(self_7, "AddLeafToTail", jumpOverLeaf_4);
							// Set the jump back leaf
							Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "JumpBack"), "Opcode", "jmp");
							Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "JumpBack"), "Operands"), 1.0, Lx.Tbl(("PointerToLabel", Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "Continue"), "Label"))));
							Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "JumpBack"), "PreviousLeaf", stepLeaf);
						}
						return new object?[] { true };
					}
					// Parse CONTINUE
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "CONTINUE")))) )
					{
						if ( (Lx.Gt(Lx.Index(self_7, "BlockDepth"), 0.0) && Lx.Truthy(Lx.Index(self_7, "CurrentContinueLeaf"))) )
						{
							object? jumpBackLeaf_3 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(jumpBackLeaf_3, "Opcode", "jmp");
							Lx.SetIndex(Lx.Index(jumpBackLeaf_3, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", Lx.Index(Lx.Index(self_7, "CurrentContinueLeaf"), "Label"))));
							if ( Lx.Truthy(Lx.Index(self_7, "CurrentStepLeaf")) )
							{
								Lx.CallM(self_7, "AddLeafToTail", Lx.Index(self_7, "CurrentStepLeaf"));
							}
							Lx.CallM(self_7, "AddLeafToTail", jumpBackLeaf_3);
							return new object?[] { true };
						}
						else
						{
							Lx.CallM(self_7, "Error", "Nowhere to continue here");
						}
					}
					// Parse BREAK
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "BREAK")))) )
					{
						if ( (Lx.Gt(Lx.Index(self_7, "BlockDepth"), 0.0) && Lx.Truthy(Lx.Index(self_7, "CurrentBreakLeaf"))) )
						{
							object? jumpLeaf_3 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
							Lx.SetIndex(jumpLeaf_3, "Opcode", "jmp");
							Lx.SetIndex(Lx.Index(jumpLeaf_3, "Operands"), 1.0, Lx.Tbl(("PointerToLabel", Lx.Index(Lx.Index(self_7, "CurrentBreakLeaf"), "Label"))));
							Lx.CallM(self_7, "AddLeafToTail", jumpLeaf_3);
							return new object?[] { true };
						}
						else
						{
							Lx.CallM(self_7, "Error", "Nowhere to break from here");
						}
					}
					// Parse GOTO
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "GOTO")))) )
					{
						object? gotoExpression = Lx.First(Lx.CallM(self_7, "Expression"));
						object? jumpLeaf_4 = Lx.First(Lx.CallM(self_7, "NewLeaf"));
						Lx.SetIndex(jumpLeaf_4, "Opcode", "jmp");
						Lx.SetIndex(Lx.Index(jumpLeaf_4, "Operands"), 1.0, gotoExpression);
						Lx.CallM(self_7, "AddLeafToTail", jumpLeaf_4);
						return new object?[] { true };
					}
					// Parse block open bracket
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "LBRACKET")))) )
					{
						Lx.CallM(self_7, "BlockStart", "LBLOCK");
						return new object?[] { true };
					}
					// Parse block close bracket
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "RBRACKET")))) )
					{
						if ( Lx.Gt(Lx.Index(self_7, "BlockDepth"), 0.0) )
						{
							object? blockType_3 = Lx.Index(Lx.Index(self_7, "BlockType"), Lx.Len(Lx.Index(self_7, "BlockType")));
							if ( (Lx.Eq(blockType_3, "IF") && Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "ELSE"))))) ) // Add ELSE block, IF remains in stack
							{
								Lx.CallM(self_7, "ParseElse", true);
							}
							else
							{
								if ( Lx.Eq(blockType_3, "IF") ) // FIXME: It kind of is redundant
								{
									Lx.CallM(self_7, "AddLeafToTail", Lx.Index(Lx.Index(Lx.Index(self_7, "SpecialLeaf"), Lx.Len(Lx.Index(self_7, "SpecialLeaf"))), "ConditionalBreak"));
								}
								Lx.CallM(self_7, "BlockEnd");
							}
							return new object?[] { true };
						}
						else
						{
							Lx.CallM(self_7, "Error", "Unexpected bracket");
						}
					}
					// Parse possible label definition
					object? firstToken_3 = Lx.Index(self_7, "CurrentToken");
					Lx.CallM(self_7, "SaveParserState");
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "IDENT")))) )
					{
						if ( Lx.Eq(Lx.First(Lx.CallM(self_7, "PeekToken")), Lx.Index(TOKEN_3, "COMMA")) )
						{
							// Label definition for sure
							while ( true )
							{
								object? label_6 = Lx.First(Lx.CallM(self_7, "DefineLabel", Lx.Index(self_7, "TokenData")));
								Lx.SetIndex(label_6, "Type", "Pointer");
								Lx.SetIndex(label_6, "Defined", true);
								Lx.SetIndex(label_6, "Leaf", Lx.First(Lx.CallM(self_7, "NewLeaf")));
								Lx.SetIndex(Lx.Index(label_6, "Leaf"), "Opcode", "LABEL");
								Lx.SetIndex(Lx.Index(label_6, "Leaf"), "Label", label_6);
								Lx.CallM(self_7, "AddLeafToTail", Lx.Index(label_6, "Leaf"));
								Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COMMA"));
								if ( !(Lx.Truthy(Lx.First(Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "IDENT"))))) )
								{
									break;
								}
							}
							Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COLON"));
							return new object?[] { true };
						}
						else if ( Lx.Eq(Lx.First(Lx.CallM(self_7, "PeekToken")), Lx.Index(TOKEN_3, "DCOLON")) )
						{
							object? label_7 = Lx.First(Lx.CallM(self_7, "GetLabel", Lx.Index(self_7, "TokenData")));
							Lx.SetIndex(label_7, "Leaf", Lx.First(Lx.CallM(self_7, "NewLeaf")));
							Lx.SetIndex(Lx.Index(label_7, "Leaf"), "Opcode", "LABEL");
							Lx.SetIndex(Lx.Index(label_7, "Leaf"), "Label", label_7);
							Lx.CallM(self_7, "AddLeafToTail", Lx.Index(label_7, "Leaf"));
							Lx.CallM(self_7, "ExpectToken", Lx.Index(TOKEN_3, "DCOLON"));
							return new object?[] { true };
						}
						else
						{
							Lx.CallM(self_7, "RestoreParserState");
						}
					}
					// If nothing else, must be some kind of an expression
					object? expressionLeaf_2 = Lx.First(Lx.CallM(self_7, "Expression"));
					Lx.CallM(self_7, "AddLeafToTail", expressionLeaf_2);
					// Add expression to leaf comment
					if ( Lx.Truthy(Lx.Index(Lx.Index(self_7, "Settings"), "GenerateComments")) )
					{
						Lx.SetIndex(expressionLeaf_2, "Comment", Lx.First(Lx.CallMA(self_7, "PrintTokens", Lx.CallM(self_7, "GetSavedTokens", firstToken_3))));
					}
					// Skip a colon
					Lx.CallM(self_7, "MatchToken", Lx.Index(TOKEN_3, "COLON"));
					return new object?[] { true };
					return Lx.None;
				} ));
	}
}
