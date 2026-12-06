// Translated from wire/client/hlzasm/hc_expression.lua by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).
// Regenerate with the script instead of editing this file.
#nullable enable
namespace Wire;

public static class HcExpression
{
	public static void Load()
	{
		//------------------------------------------------------------------------------
		// HCOMP / HL-ZASM compiler
		//
		// Dynamic and constant expression generator
		//------------------------------------------------------------------------------
		//------------------------------------------------------------------------------
		// Returns leaf for an expression on specific level
		// This will also test whether the expression is constant or not
		Lx.SetIndex(Lx.G["HCOMP"], "Expression_LevelLeaf", new LuaFn( __a =>
				{
					object? self = Lx.Arg(__a, 0);
					object? level = Lx.Arg(__a, 1);
					object? levelLeaf = null;
					var _t1 = Lx.CallM(self, "ConstantExpression", false, level);
					object? levelConst = Lx.At(_t1, 0);
					object? levelValue = Lx.At(_t1, 1);
					object? levelExpr = Lx.At(_t1, 2);
					if ( Lx.Truthy(levelConst) )
					{
						if ( Lx.Truthy(levelExpr) )
						{
							levelLeaf = levelExpr; // Expression that has to be recalculated later
						}
						else
						{
							levelLeaf = levelValue; // Numeric value
						}
						return new object?[] { Lx.Tbl(("Constant", levelLeaf), ("CurrentPosition", Lx.First(Lx.CallM(self, "CurrentSourcePosition")))) };
					}
					else
					{
						return Lx.Call(Lx.Index(self, Lx.Concat("Expression_Level", level)), self);
					}
					return Lx.None;
				} ));
		// generate explict increment/decrement opcode
		Lx.SetIndex(Lx.G["HCOMP"], "Expression_ExplictIncDec", new LuaFn( __a =>
				{
					object? self_2 = Lx.Arg(__a, 0);
					object? opcode = Lx.Arg(__a, 1);
					object? label = Lx.Arg(__a, 2);
					object? returnAfter = Lx.Arg(__a, 3);
					object? operationLeaf = Lx.First(Lx.CallM(self_2, "NewLeaf"));
					Lx.SetIndex(operationLeaf, "Opcode", opcode);
					if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["tonumber"], label))) ) //returnBefore
					{
						Lx.SetIndex(Lx.Index(operationLeaf, "Operands"), 1.0, Lx.Tbl(("Register", label)));
					}
					else if ( !(Lx.Truthy(Lx.Index(label, "Type"))) )
					{
						Lx.SetIndex(Lx.Index(operationLeaf, "Operands"), 1.0, label);
					}
					else
					{
						if ( Lx.Eq(Lx.Index(label, "Type"), "Variable") )
						{
							Lx.SetIndex(Lx.Index(operationLeaf, "Operands"), 1.0, Lx.Tbl(("Memory", label)));
						}
						else if ( Lx.Eq(Lx.Index(label, "Type"), "Unknown") )
						{
							Lx.SetIndex(Lx.Index(operationLeaf, "Operands"), 1.0, Lx.Tbl(("UnknownOperationByLabel", label)));
						}
						else if ( Lx.Eq(Lx.Index(label, "Type"), "Stack") )
						{
							Lx.SetIndex(Lx.Index(operationLeaf, "Operands"), 1.0, Lx.Tbl(("Stack", Lx.Index(label, "StackOffset"))));
						}
						else if ( Lx.Eq(Lx.Index(label, "Type"), "Register") )
						{
							if ( Lx.Eq(Lx.Index(Lx.Index(self_2, "RegisterIdentities"), Lx.Index(label, "Name")), Lx.Unm(1.0)) )
							{
								Lx.CallM(self_2, "Error", "Attempting to use register variable after zapping it");
							}
							Lx.SetIndex(Lx.Index(operationLeaf, "Operands"), 1.0, Lx.Tbl(("Register", Lx.Index(label, "Value"))));
						}
					}
					// Mark this leaf as an explict assign operation
					Lx.SetIndex(operationLeaf, "ExplictAssign", true);
					Lx.SetIndex(operationLeaf, "ReturnAfterAssign", returnAfter);
					return new object?[] { operationLeaf };
					return Lx.None;
				} ));
		// generate code for function call
		Lx.SetIndex(Lx.G["HCOMP"], "Expression_FunctionCall", new LuaFn( __a =>
				{
					object? self_3 = Lx.Arg(__a, 0);
					object? label_2 = Lx.Arg(__a, 1);
					object? TOKEN = Lx.Index(self_3, "TOKEN");
					// Parse arguments and push them to stack
					object? argumentCount = 0.0;
					object? argumentExpression = new LuaT();
					while ( !(Lx.Eq(Lx.First(Lx.CallM(self_3, "PeekToken")), Lx.Index(TOKEN, "RPAREN"))) )
					{
						// Parse argument
						Lx.SetIndex(argumentExpression, Lx.Add(Lx.Len(argumentExpression), 1.0), Lx.First(Lx.CallM(self_3, "Expression")));
						// Go to next one
						argumentCount = Lx.Add(argumentCount, 1.0);
						Lx.CallM(self_3, "MatchToken", Lx.Index(TOKEN, "COMMA"));
					}
					Lx.CallM(self_3, "ExpectToken", Lx.Index(TOKEN, "RPAREN"));
					// Find the function definition
					object? functionEntry = Lx.Index(Lx.Index(self_3, "Functions"), Lx.Index(label_2, "Name"));
					// All leaves that must be generated previously to knowing correct result
					object? genLeaves = new LuaT();
					// Push arguments to stack in reverse order
					{
						double _t2 = Lx.N(Lx.Len(argumentExpression)), _t3 = Lx.N(1.0), _t4 = Lx.N(Lx.Unm(1.0));
						for ( ; _t4 > 0 ? _t2 <= _t3 : _t2 >= _t3; _t2 += _t4 )
						{
							object? argNo = _t2;
							object? pushLeaf = null;
							if ( Lx.Truthy(Lx.Index(Lx.Index(argumentExpression, argNo), "Memory")) )
							{
								if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(argumentExpression, argNo), "Memory"), "CopySize")) )
								{
									{
										double _t5 = Lx.N(Lx.Sub(Lx.Index(Lx.Index(Lx.Index(argumentExpression, argNo), "Memory"), "CopySize"), 1.0)), _t6 = Lx.N(0.0), _t7 = Lx.N(Lx.Unm(1.0));
										for ( ; _t7 > 0 ? _t5 <= _t6 : _t5 >= _t6; _t5 += _t7 )
										{
											object? i = _t5;
											pushLeaf = Lx.First(Lx.CallM(self_3, "NewLeaf"));
											Lx.SetIndex(pushLeaf, "Comment", Lx.Concat(" passing large variable, byte ", i));
											Lx.SetIndex(pushLeaf, "Opcode", "push");
											object? a_ = Lx.Index(argumentExpression, argNo);
											object? copiedArg = Lx.Tbl(("CurrentPosition", Lx.Index(Lx.Index(argumentExpression, argNo), "CurrentPosition")), ("Memory", Lx.Index(a_, "Memory")), ("MemAddrOffset", i));
											// Memory will update globally when it receives the final value
											// so we wrap it into a new copy of the table with a constant num
											// because setting the const in memory would update the same table multiple times
											Lx.SetIndex(Lx.Index(pushLeaf, "Operands"), 1.0, copiedArg);
											Lx.Call(Lx.Index(Lx.G["table"], "insert"), genLeaves, pushLeaf);
										}
									}
									argumentCount = Lx.Sub(Lx.Add(argumentCount, Lx.Index(Lx.Index(Lx.Index(argumentExpression, argNo), "Memory"), "CopySize")), 1.0);
								}
								else
								{
									pushLeaf = Lx.First(Lx.CallM(self_3, "NewLeaf"));
									Lx.SetIndex(pushLeaf, "Opcode", "push");
									Lx.SetIndex(Lx.Index(pushLeaf, "Operands"), 1.0, Lx.Index(argumentExpression, argNo));
									Lx.Call(Lx.Index(Lx.G["table"], "insert"), genLeaves, pushLeaf);
								}
							}
							else
							{
								pushLeaf = Lx.First(Lx.CallM(self_3, "NewLeaf"));
								Lx.SetIndex(pushLeaf, "Opcode", "push");
								Lx.SetIndex(Lx.Index(pushLeaf, "Operands"), 1.0, Lx.Index(argumentExpression, argNo));
								Lx.Call(Lx.Index(Lx.G["table"], "insert"), genLeaves, pushLeaf);
							}
							if ( Lx.Truthy(functionEntry) )
							{
								if ( Lx.Truthy(Lx.Index(Lx.Index(functionEntry, "Parameters"), argNo)) )
								{
									Lx.SetIndex(pushLeaf, "Comment", Lx.Concat(Lx.Index(label_2, "Name"), Lx.Concat(" arg #", Lx.Concat(argNo, Lx.Concat(" (", Lx.Concat(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), Lx.Or(Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_3, "TOKEN_TEXT"), "TYPE"), 2.0), Lx.Index(Lx.Index(Lx.Index(functionEntry, "Parameters"), argNo), "Type")), () => Lx.Index(Lx.Index(Lx.Index(functionEntry, "Parameters"), argNo), "Type")))), Lx.Concat(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "rep"), "*", Lx.Index(Lx.Index(Lx.Index(functionEntry, "Parameters"), argNo), "PtrLevel"))), Lx.Concat(" ", Lx.Concat(Lx.Index(Lx.Index(Lx.Index(functionEntry, "Parameters"), argNo), "Name"), ")")))))))));
								}
								else
								{
									Lx.SetIndex(pushLeaf, "Comment", Lx.Concat(Lx.Index(label_2, "Name"), Lx.Concat(" arg #", Lx.Concat(argNo, " (unknown)"))));
								}
							}
						}
					}
					// Call function
					if ( (Lx.Truthy(functionEntry) && Lx.Truthy(Lx.Index(functionEntry, "InlineCode"))) )
					{
						{
							double _t8 = Lx.N(1.0), _t9 = Lx.N(Lx.Len(Lx.Index(functionEntry, "InlineCode"))), _t10 = Lx.N(1.0);
							for ( ; _t10 > 0 ? _t8 <= _t9 : _t8 >= _t9; _t8 += _t10 )
							{
								object? i_2 = _t8;
								//          self:AddLeafToTail(functionEntry.InlineCode[i])
								if ( !Lx.Eq(Lx.Index(Lx.Index(Lx.Index(functionEntry, "InlineCode"), i_2), "Opcode"), "LABEL") )
								{
									Lx.Call(Lx.Index(Lx.G["table"], "insert"), genLeaves, Lx.Index(Lx.Index(functionEntry, "InlineCode"), i_2));
								}
							}
						}
					}
					else
					{
						// Push argument count to stack
						object? argCountLeaf = Lx.First(Lx.CallM(self_3, "NewLeaf"));
						Lx.SetIndex(argCountLeaf, "Opcode", "mov");
						Lx.SetIndex(argCountLeaf, "ExplictAssign", true);
						Lx.SetIndex(Lx.Index(argCountLeaf, "Operands"), 1.0, Lx.Tbl(("Register", 3.0))); // ECX is the argument count register
						Lx.SetIndex(Lx.Index(argCountLeaf, "Operands"), 2.0, Lx.Tbl(("Constant", argumentCount)));
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), genLeaves, argCountLeaf);
						object? callLeaf = Lx.First(Lx.CallM(self_3, "NewLeaf"));
						Lx.SetIndex(callLeaf, "Opcode", "call");
						Lx.SetIndex(callLeaf, "Comment", Lx.Concat(Lx.Index(label_2, "Name"), "(...)"));
						if ( Lx.Eq(Lx.Index(label_2, "Type"), "Stack") )
						{
							Lx.SetIndex(Lx.Index(callLeaf, "Operands"), 1.0, Lx.Tbl(("Stack", Lx.Index(label_2, "StackOffset"))));
						}
						else
						{
							//{ PointerToLabel = label }
							Lx.SetIndex(Lx.Index(callLeaf, "Operands"), 1.0, Lx.Tbl(("UnknownOperationByLabel", label_2)));
						}
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), genLeaves, callLeaf);
					}
					// Stack cleanup
					if ( Lx.Gt(argumentCount, 0.0) )
					{
						object? stackCleanupLeaf = Lx.First(Lx.CallM(self_3, "NewLeaf"));
						Lx.SetIndex(stackCleanupLeaf, "Opcode", "add");
						Lx.SetIndex(stackCleanupLeaf, "ExplictAssign", true);
						Lx.SetIndex(Lx.Index(stackCleanupLeaf, "Operands"), 1.0, Lx.Tbl(("Register", 7.0)));
						Lx.SetIndex(Lx.Index(stackCleanupLeaf, "Operands"), 2.0, Lx.Tbl(("Constant", argumentCount)));
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), genLeaves, stackCleanupLeaf);
					}
					// Create correct leaf tree
					{
						double _t11 = Lx.N(2.0), _t12 = Lx.N(Lx.Len(genLeaves)), _t13 = Lx.N(1.0);
						for ( ; _t13 > 0 ? _t11 <= _t12 : _t11 >= _t12; _t11 += _t13 )
						{
							object? i_3 = _t11;
							Lx.SetIndex(Lx.Index(genLeaves, i_3), "PreviousLeaf", Lx.Index(genLeaves, Lx.Sub(i_3, 1.0)));
						}
					}
					// Return EAX as the return value
					if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "Functions"), label_2)) )
					{
						if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "StructSize"), Lx.Index(Lx.Index(Lx.Index(self_3, "Functions"), label_2), "ReturnType"))) )
						{
							// Return as memory register that requests copy of x size
							return new object?[] { Lx.Tbl(("MemoryRegister", 1.0), ("ForceTemporary", true), ("CopySize", Lx.Index(Lx.Index(self_3, "StructSize"), Lx.Index(Lx.Index(Lx.Index(self_3, "Functions"), label_2), "ReturnType"))), ("PreviousLeaf", Lx.Index(genLeaves, Lx.Len(genLeaves)))) };
						}
					}
					else if ( Lx.Truthy(Lx.Index(self_3, "CurFunction")) )
					{
						if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "CurFunction"), "ReturnType")) )
						{
							if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "StructSize"), Lx.Index(Lx.Index(self_3, "CurFunction"), "ReturnType"))) )
							{
								return new object?[] { Lx.Tbl(("MemoryRegister", 1.0), ("ForceTemporary", true), ("CopySize", Lx.Index(Lx.Index(self_3, "StructSize"), Lx.Index(Lx.Index(self_3, "CurFunction"), "ReturnType"))), ("PreviousLeaf", Lx.Index(genLeaves, Lx.Len(genLeaves)))) };
							}
						}
					}
					return new object?[] { Lx.Tbl(("Register", 1.0), ("ForceTemporary", true), ("PreviousLeaf", Lx.Index(genLeaves, Lx.Len(genLeaves)))) };
					return Lx.None;
				} ));
		// generate code for array access
		Lx.SetIndex(Lx.G["HCOMP"], "Expression_ArrayAccess", new LuaFn( __a =>
				{
					object? self_4 = Lx.Arg(__a, 0);
					object? label_3 = Lx.Arg(__a, 1);
					object? TOKEN_2 = Lx.Index(self_4, "TOKEN");
					object? operationLeaf_2 = null;
					object? arrayOffsetLeaf = Lx.First(Lx.CallM(self_4, "Expression"));
					Lx.CallM(self_4, "ExpectToken", Lx.Index(TOKEN_2, "RSUBSCR"));
					// Create leaf for calculating address
					object? addressLeaf = Lx.First(Lx.CallM(self_4, "NewLeaf"));
					if ( Lx.Truthy(Lx.Index(label_3, "Array")) ) // Parse array access treating label as pointer to array
					{
						if ( Lx.Eq(Lx.Index(label_3, "Type"), "Stack") )
						{
							if ( Lx.Truthy(Lx.Index(arrayOffsetLeaf, "Constant")) )
							{
								addressLeaf = Lx.Tbl(("Constant", Lx.Add(Lx.Index(label_3, "StackOffset"), Lx.Index(arrayOffsetLeaf, "Constant"))));
								operationLeaf_2 = Lx.Tbl(("Stack", Lx.Add(Lx.Index(label_3, "StackOffset"), Lx.Index(arrayOffsetLeaf, "Constant"))));
							}
							else
							{
								Lx.SetIndex(addressLeaf, "Opcode", "add");
								Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 1.0, Lx.Tbl(("Constant", Lx.Index(label_3, "StackOffset"))));
								Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 2.0, arrayOffsetLeaf);
								operationLeaf_2 = Lx.Tbl(("Stack", addressLeaf));
							}
						}
						else
						{
							Lx.SetIndex(addressLeaf, "Opcode", "add");
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 1.0, arrayOffsetLeaf);
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 2.0, Lx.Tbl(("PointerToLabel", label_3)));
							operationLeaf_2 = Lx.Tbl(("MemoryPointer", addressLeaf));
						}
					}
					else
					{
						// Parse array access treating variable as pointer
						if ( Lx.Eq(Lx.Index(label_3, "Type"), "Stack") )
						{
							Lx.SetIndex(addressLeaf, "Opcode", "add");
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 1.0, Lx.Tbl(("Stack", Lx.Index(label_3, "StackOffset"))));
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 2.0, arrayOffsetLeaf);
							operationLeaf_2 = Lx.Tbl(("MemoryPointer", addressLeaf));
						}
						else if ( Lx.Eq(Lx.Index(label_3, "Type"), "Variable") )
						{
							Lx.SetIndex(addressLeaf, "Opcode", "add");
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 1.0, arrayOffsetLeaf);
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 2.0, Lx.Tbl(("Memory", label_3)));
							operationLeaf_2 = Lx.Tbl(("MemoryPointer", addressLeaf));
						}
						else if ( Lx.Eq(Lx.Index(label_3, "Type"), "Pointer") )
						{
							Lx.SetIndex(addressLeaf, "Opcode", "add");
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 1.0, arrayOffsetLeaf);
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 2.0, Lx.Tbl(("Constant", Lx.Tbl((1.0, Lx.Tbl(("Type", Lx.Index(TOKEN_2, "IDENT")), ("Data", Lx.Index(label_3, "Name")), ("Position", Lx.First(Lx.CallM(self_4, "CurrentSourcePosition")))))))));
							operationLeaf_2 = Lx.Tbl(("MemoryPointer", addressLeaf));
						}
						else if ( Lx.Eq(Lx.Index(label_3, "Type"), "Register") )
						{
							if ( Lx.Eq(Lx.Index(Lx.Index(self_4, "RegisterIdentities"), Lx.Index(label_3, "Name")), Lx.Unm(1.0)) )
							{
								Lx.CallM(self_4, "Error", "Attempting to use register variable after zapping it");
							}
							Lx.SetIndex(addressLeaf, "Opcode", "add");
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 1.0, arrayOffsetLeaf);
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 2.0, Lx.Tbl(("Register", Lx.Index(label_3, "Value"))));
							operationLeaf_2 = Lx.Tbl(("MemoryPointer", addressLeaf));
						}
						else
						{
							Lx.SetIndex(addressLeaf, "Opcode", "add");
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 1.0, arrayOffsetLeaf);
							Lx.SetIndex(Lx.Index(addressLeaf, "Operands"), 2.0, Lx.Tbl(("UnknownOperationByLabel", label_3)));
							operationLeaf_2 = Lx.Tbl(("MemoryPointer", addressLeaf));
						}
					}
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_4, "MatchToken", Lx.Index(TOKEN_2, "INC")))) ) // reg++
					{
						operationLeaf_2 = Lx.First(Lx.CallM(self_4, "Expression_ExplictIncDec", "inc", operationLeaf_2));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_4, "MatchToken", Lx.Index(TOKEN_2, "DEC")))) ) // reg--
					{
						operationLeaf_2 = Lx.First(Lx.CallM(self_4, "Expression_ExplictIncDec", "dec", operationLeaf_2));
					}
					return new object?[] { operationLeaf_2, addressLeaf };
					return Lx.None;
				} ));
		// level3: (<level0>) or <variable>
		Lx.SetIndex(Lx.G["HCOMP"], "Expression_Level3", new LuaFn( __a =>
				{
					object? self_5 = Lx.Arg(__a, 0);
					object? TOKEN_3 = Lx.Index(self_5, "TOKEN");
					object? negateLeaf = null, operationLeaf_3 = null;
					// Negate value if required
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "MINUS")))) ) // "-"
					{
						negateLeaf = Lx.First(Lx.CallM(self_5, "NewLeaf"));
						Lx.SetIndex(negateLeaf, "Opcode", "neg");
					}
					// Logically negate value if required
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "NOT")))) ) // "!"
					{
						negateLeaf = Lx.First(Lx.CallM(self_5, "NewLeaf"));
						Lx.SetIndex(negateLeaf, "Opcode", "lneg");
					}
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "AND")))) ) // Parse retrieve pointer operation (&var)
					{
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "IDENT")))) )
						{
							object? label_4 = Lx.First(Lx.CallM(self_5, "GetLabel", Lx.Index(self_5, "TokenData")));
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "LSUBSCR")))) ) // Parse array access
							{
								var _t14 = Lx.CallM(self_5, "Expression_ArrayAccess", label_4);
								object? _ = Lx.At(_t14, 0);
								object? addressLeaf_2 = Lx.At(_t14, 1);
								if ( Lx.Eq(Lx.Index(label_4, "Type"), "Stack") )
								{
									operationLeaf_3 = Lx.First(Lx.CallM(self_5, "NewLeaf"));
									Lx.SetIndex(operationLeaf_3, "Opcode", "add");
									Lx.SetIndex(Lx.Index(operationLeaf_3, "Operands"), 1.0, Lx.Tbl(("Register", 7.0), ("Segment", 2.0))); // EBP:SS
									Lx.SetIndex(Lx.Index(operationLeaf_3, "Operands"), 2.0, addressLeaf_2);
								}
								else
								{
									operationLeaf_3 = addressLeaf_2;
								}
							}
							else
							{
								if ( Lx.Eq(Lx.Index(label_4, "Type"), "Stack") )
								{
									if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "LSUBSCR")))) ) // Pointer to element of an array on stack
									{
										object? arrayOffsetLeaf_2 = Lx.First(Lx.CallM(self_5, "Expression"));
										Lx.CallM(self_5, "ExpectToken", Lx.Index(TOKEN_3, "RSUBSCR"));
										// Create leaf for calculating address
										object? addressLeaf_3 = null;
										if ( Lx.Truthy(Lx.Index(arrayOffsetLeaf_2, "Constant")) )
										{
											addressLeaf_3 = Lx.Tbl(("Constant", Lx.Add(Lx.Index(label_4, "StackOffset"), Lx.Index(arrayOffsetLeaf_2, "Constant"))));
										}
										else
										{
											addressLeaf_3 = Lx.First(Lx.CallM(self_5, "NewLeaf"));
											Lx.SetIndex(addressLeaf_3, "Opcode", "add");
											Lx.SetIndex(Lx.Index(addressLeaf_3, "Operands"), 1.0, Lx.Tbl(("Constant", Lx.Index(label_4, "StackOffset"))));
											Lx.SetIndex(Lx.Index(addressLeaf_3, "Operands"), 2.0, arrayOffsetLeaf_2);
										}
										// Create leaf that returns pointer to stack
										operationLeaf_3 = Lx.First(Lx.CallM(self_5, "NewLeaf"));
										Lx.SetIndex(operationLeaf_3, "Opcode", "add");
										Lx.SetIndex(Lx.Index(operationLeaf_3, "Operands"), 1.0, Lx.Tbl(("Register", 7.0), ("Segment", 2.0))); // EBP:SS
										Lx.SetIndex(Lx.Index(operationLeaf_3, "Operands"), 2.0, addressLeaf_3);
									}
									else
									{
										// Pointer to a stack variable
										// FIXME: check if var is an array
										// Create leaf that returns pointer to stack
										operationLeaf_3 = Lx.First(Lx.CallM(self_5, "NewLeaf"));
										Lx.SetIndex(operationLeaf_3, "Opcode", "add");
										Lx.SetIndex(Lx.Index(operationLeaf_3, "Operands"), 1.0, Lx.Tbl(("Register", 7.0), ("Segment", 2.0))); // EBP:SS
										Lx.SetIndex(Lx.Index(operationLeaf_3, "Operands"), 2.0, Lx.Tbl(("Constant", Lx.Index(label_4, "StackOffset"))));
									}
								}
								else
								{
									// All other pointers must be resolved by constant expression parser
									// If they are not, it's a bug
									Lx.CallM(self_5, "Error", "Internal error 085");
								}
							}
						}
						else
						{
							Lx.CallM(self_5, "Error", "Identifier expected");
							return Lx.None;
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "TIMES")))) ) // Parse memory read operation
					{
						object? pointerLeaf = Lx.First(Lx.CallM(self_5, "Expression_LevelLeaf", 3.0));
						operationLeaf_3 = Lx.Tbl(("MemoryPointer", pointerLeaf));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "INC")))) ) // Parse ++X
					{
						object? operandLeaf = Lx.First(Lx.CallM(self_5, "Expression_LevelLeaf", 3.0));
						operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_ExplictIncDec", "inc", operandLeaf, true));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "DEC")))) ) // Parse --X
					{
						object? operandLeaf_2 = Lx.First(Lx.CallM(self_5, "Expression_LevelLeaf", 3.0));
						operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_ExplictIncDec", "dec", operandLeaf_2, true));
					}
					else if ( (Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "REGISTER")))) || Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "SEGMENT"))))) )
					{
						object? register = Lx.Index(self_5, "TokenData");
						if ( Lx.Eq(Lx.Index(self_5, "TokenType"), Lx.Index(TOKEN_3, "SEGMENT")) )
						{
							register = Lx.Add(register, 15.0);
						}
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "INC")))) ) // reg++
						{
							operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_ExplictIncDec", "inc", register));
						}
						else if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "DEC")))) ) // reg--
						{
							operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_ExplictIncDec", "dec", register));
						}
						else
						{
							operationLeaf_3 = Lx.Tbl(("Register", register));
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "IDENT")))) )
					{
						// Check if variable lies inside structure
						object? dotPos = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), Lx.Index(self_5, "TokenData"), "[.]"));
						if ( Lx.Truthy(dotPos) )
						{
							object? structName = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), Lx.Index(self_5, "TokenData"), 1.0, Lx.Sub(dotPos, 1.0)));
							object? memberName = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), Lx.Index(self_5, "TokenData"), Lx.Add(dotPos, 1.0)));
							object? structLabel = Lx.First(Lx.CallM(self_5, "GetLabel", structName));
							if ( Lx.Truthy(Lx.Index(structLabel, "Struct")) ) // Fetch structure member
							{
								object? structData = Lx.Index(Lx.Index(self_5, "Structs"), Lx.Index(structLabel, "Struct"));
								// Some error checks
								if ( !(Lx.Truthy(Lx.Index(structData, memberName))) )
								{
									Lx.CallM(self_5, "Error", Lx.Concat("Undefined structure member: ", memberName));
								}
								// Generate leaf
								object? addressLeaf_4 = Lx.First(Lx.CallM(self_5, "NewLeaf"));
								if ( Lx.Eq(Lx.Index(structLabel, "Type"), "Stack") )
								{
									if ( Lx.Truthy(Lx.Index(structLabel, "PointerToStruct")) )
									{
										Lx.SetIndex(addressLeaf_4, "Opcode", "add");
										Lx.SetIndex(Lx.Index(addressLeaf_4, "Operands"), 1.0, Lx.Tbl(("Stack", Lx.Index(structLabel, "StackOffset"))));
										Lx.SetIndex(Lx.Index(addressLeaf_4, "Operands"), 2.0, Lx.Tbl(("Constant", Lx.Index(Lx.Index(structData, memberName), "Offset"))));
										operationLeaf_3 = Lx.Tbl(("MemoryPointer", addressLeaf_4));
									}
									else
									{
										operationLeaf_3 = Lx.Tbl(("Stack", Lx.Sub(Lx.Add(Lx.Index(structLabel, "StackOffset"), Lx.Index(Lx.Index(structData, memberName), "Offset")), 1.0)));
									}
								}
								else if ( Lx.Eq(Lx.Index(structLabel, "Type"), "Variable") )
								{
									if ( Lx.Truthy(Lx.Index(structLabel, "PointerToStruct")) )
									{
										Lx.SetIndex(addressLeaf_4, "Opcode", "add");
										Lx.SetIndex(Lx.Index(addressLeaf_4, "Operands"), 1.0, Lx.Tbl(("Constant", Lx.Index(Lx.Index(structData, memberName), "Offset"))));
										Lx.SetIndex(Lx.Index(addressLeaf_4, "Operands"), 2.0, Lx.Tbl(("Memory", structLabel)));
										operationLeaf_3 = Lx.Tbl(("MemoryPointer", addressLeaf_4));
									}
									else
									{
										Lx.SetIndex(addressLeaf_4, "Opcode", "add");
										Lx.SetIndex(Lx.Index(addressLeaf_4, "Operands"), 1.0, Lx.Tbl(("Constant", Lx.Index(Lx.Index(structData, memberName), "Offset"))));
										Lx.SetIndex(Lx.Index(addressLeaf_4, "Operands"), 2.0, Lx.Tbl(("Constant", Lx.Tbl((1.0, Lx.Tbl(("Type", Lx.Index(Lx.Index(self_5, "TOKEN"), "AND")), ("Position", Lx.First(Lx.CallM(self_5, "CurrentSourcePosition"))))), (2.0, Lx.Tbl(("Type", Lx.Index(Lx.Index(self_5, "TOKEN"), "IDENT")), ("Data", Lx.Index(structLabel, "Name")), ("Position", Lx.First(Lx.CallM(self_5, "CurrentSourcePosition")))))))));
										operationLeaf_3 = Lx.Tbl(("MemoryPointer", addressLeaf_4));
									}
								}
								else
								{
									Lx.CallM(self_5, "Error", "Internal error 164");
								}
								return new object?[] { operationLeaf_3 };
							}
						}
						// Try to fetch it normal way
						object? label_5 = Lx.First(Lx.CallM(self_5, "GetLabel", Lx.Index(self_5, "TokenData")));
						object? forceType = Lx.Index(label_5, "ForceType");
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "INC")))) ) // Parse var++
						{
							operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_ExplictIncDec", "inc", label_5));
						}
						else if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "DEC")))) ) // Parse var--
						{
							operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_ExplictIncDec", "dec", label_5));
						}
						else if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "LPAREN")))) ) // Parse a function call
						{
							operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_FunctionCall", label_5));
						}
						else if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "LSUBSCR")))) ) // Parse array access
						{
							operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_ArrayAccess", label_5));
						}
						else
						{
							// Parse variable access
							if ( Lx.Eq(Lx.Index(label_5, "Type"), "Variable") ) // Read from a variable
							{
								// Array variables are resolved as pointers at constant expression stage
								if ( Lx.Truthy(Lx.Index(label_5, "Struct")) )
								{
									operationLeaf_3 = Lx.Tbl(("Memory", label_5), ("ForceType", forceType));
									Lx.SetIndex(Lx.Index(operationLeaf_3, "Memory"), "CopySize", Lx.Index(Lx.Index(self_5, "StructSize"), Lx.Index(label_5, "Struct")));
								}
								else
								{
									operationLeaf_3 = Lx.Tbl(("Memory", label_5), ("ForceType", forceType));
								}
							}
							else if ( Lx.Eq(Lx.Index(label_5, "Type"), "Unknown") ) // Read from an unknown variable
							{
								operationLeaf_3 = Lx.Tbl(("UnknownOperationByLabel", label_5), ("ForceType", forceType));
							}
							else if ( Lx.Eq(Lx.Index(label_5, "Type"), "Stack") ) // Read from stack
							{
								if ( Lx.Truthy(Lx.Index(label_5, "Array")) )
								{
									// Array on stack - return pointer
									operationLeaf_3 = Lx.First(Lx.CallM(self_5, "NewLeaf"));
									Lx.SetIndex(operationLeaf_3, "Opcode", "add");
									Lx.SetIndex(Lx.Index(operationLeaf_3, "Operands"), 1.0, Lx.Tbl(("Register", 7.0), ("Segment", 2.0))); // EBP:SS
									Lx.SetIndex(Lx.Index(operationLeaf_3, "Operands"), 2.0, Lx.Tbl(("Constant", Lx.Index(label_5, "StackOffset"))));
								}
								else
								{
									// Stack variable
									operationLeaf_3 = Lx.Tbl(("Stack", Lx.Index(label_5, "StackOffset")), ("ForceType", forceType));
								}
							}
							else if ( Lx.Eq(Lx.Index(label_5, "Type"), "Register") )
							{
								// Register variable
								if ( Lx.Eq(Lx.Index(Lx.Index(self_5, "RegisterIdentities"), Lx.Index(label_5, "Name")), Lx.Unm(1.0)) )
								{
									Lx.CallM(self_5, "Error", "Attempting to use register variable after zapping it");
								}
								operationLeaf_3 = Lx.Tbl(("Register", Lx.Index(label_5, "Value")));
							}
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "LPAREN")))) ) // (...)
					{
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_5, "MatchToken", Lx.Index(TOKEN_3, "TYPE")))) )
						{
							object? forceType_2 = Lx.Index(self_5, "TokenData");
							operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_LevelLeaf", 3.0));
							Lx.SetIndex(operationLeaf_3, "ForceType", forceType_2);
						}
						else
						{
							operationLeaf_3 = Lx.First(Lx.CallM(self_5, "Expression_LevelLeaf", 0.0));
						}
						Lx.CallM(self_5, "ExpectToken", Lx.Index(TOKEN_3, "RPAREN"));
					}
					if ( !(Lx.Truthy(operationLeaf_3)) )
					{
						Lx.CallM(self_5, "Error", Lx.Concat("Expression expected, got \"", Lx.Concat(Lx.First(Lx.CallMA(self_5, "PrintTokens", Lx.CallM(self_5, "GetSavedTokens"))), "\"")));
						return Lx.None;
					}
					else
					{
						// Assign sourcecode position to leaf
						if ( !(Lx.Truthy(Lx.Index(operationLeaf_3, "CurrentPosition"))) )
						{
							Lx.SetIndex(operationLeaf_3, "CurrentPosition", Lx.First(Lx.CallM(self_5, "CurrentSourcePosition")));
						}
						// Negate the result if required
						if ( Lx.Truthy(negateLeaf) )
						{
							Lx.SetIndex(Lx.Index(negateLeaf, "Operands"), 1.0, operationLeaf_3);
							return new object?[] { negateLeaf };
						}
						else
						{
							return new object?[] { operationLeaf_3 };
						}
					}
					return Lx.None;
				} ));
		// level2: <level3> * <level2>
		Lx.SetIndex(Lx.G["HCOMP"], "Expression_Level2", new LuaFn( __a =>
				{
					object? self_6 = Lx.Arg(__a, 0);
					object? leftLeaf = Lx.First(Lx.CallM(self_6, "Expression_LevelLeaf", 3.0));
					object? token = Lx.First(Lx.CallM(self_6, "PeekToken"));
					if ( (((Lx.Eq(token, Lx.Index(Lx.Index(self_6, "TOKEN"), "TIMES")) || Lx.Eq(token, Lx.Index(Lx.Index(self_6, "TOKEN"), "SLASH"))) || Lx.Eq(token, Lx.Index(Lx.Index(self_6, "TOKEN"), "POWER"))) || Lx.Eq(token, Lx.Index(Lx.Index(self_6, "TOKEN"), "MODULUS"))) )
					{
						Lx.CallM(self_6, "NextToken");
						object? rightLeaf = Lx.First(Lx.CallM(self_6, "Expression_LevelLeaf", 2.0));
						if ( Lx.Eq(token, Lx.Index(Lx.Index(self_6, "TOKEN"), "TIMES")) )
						{
							return Lx.CallM(self_6, "NewOpcode", "mul", leftLeaf, rightLeaf);
						}
						if ( Lx.Eq(token, Lx.Index(Lx.Index(self_6, "TOKEN"), "SLASH")) )
						{
							return Lx.CallM(self_6, "NewOpcode", "div", leftLeaf, rightLeaf);
						}
						if ( Lx.Eq(token, Lx.Index(Lx.Index(self_6, "TOKEN"), "POWER")) )
						{
							return Lx.CallM(self_6, "NewOpcode", "fpwr", leftLeaf, rightLeaf);
						}
						if ( Lx.Eq(token, Lx.Index(Lx.Index(self_6, "TOKEN"), "MODULUS")) )
						{
							return Lx.CallM(self_6, "NewOpcode", "mod", leftLeaf, rightLeaf);
						}
					}
					else
					{
						return new object?[] { leftLeaf };
					}
					return Lx.None;
				} ));
		// level1: <level2> + <level0>
		Lx.SetIndex(Lx.G["HCOMP"], "Expression_Level1", new LuaFn( __a =>
				{
					object? self_7 = Lx.Arg(__a, 0);
					object? leftLeaf_2 = Lx.First(Lx.CallM(self_7, "Expression_LevelLeaf", 2.0));
					object? token_2 = Lx.First(Lx.CallM(self_7, "PeekToken"));
					if ( (Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "PLUS")) || Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "MINUS"))) )
					{
						// +-
						// Treat "-" as negate instead of subtraction FIXME
						if ( Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "PLUS")) )
						{
							Lx.CallM(self_7, "NextToken");
						}
						object? rightLeaf_2 = Lx.First(Lx.CallM(self_7, "Expression_LevelLeaf", 0.0));
						return Lx.CallM(self_7, "NewOpcode", "add", leftLeaf_2, rightLeaf_2);
					}
					else if ( (Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "LAND")) || Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "LOR"))) )
					{
						// &&, ||
						Lx.CallM(self_7, "NextToken");
						object? rightLeaf_3 = Lx.First(Lx.CallM(self_7, "Expression_LevelLeaf", 0.0));
						if ( Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "LAND")) )
						{
							return Lx.CallM(self_7, "NewOpcode", "and", leftLeaf_2, rightLeaf_3);
						}
						if ( Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "LOR")) )
						{
							return Lx.CallM(self_7, "NewOpcode", "or", leftLeaf_2, rightLeaf_3);
						}
					}
					else if ( ((Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "AND")) || Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "OR"))) || Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "XOR"))) )
					{
						// &, |, ^
						Lx.CallM(self_7, "NextToken");
						object? rightLeaf_4 = Lx.First(Lx.CallM(self_7, "Expression_LevelLeaf", 0.0));
						if ( Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "AND")) )
						{
							return Lx.CallM(self_7, "NewOpcode", "band", leftLeaf_2, rightLeaf_4);
						}
						if ( Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "OR")) )
						{
							return Lx.CallM(self_7, "NewOpcode", "bor", leftLeaf_2, rightLeaf_4);
						}
						if ( Lx.Eq(token_2, Lx.Index(Lx.Index(self_7, "TOKEN"), "XOR")) )
						{
							return Lx.CallM(self_7, "NewOpcode", "bxor", leftLeaf_2, rightLeaf_4);
						}
					}
					else
					{
						return new object?[] { leftLeaf_2 };
					}
					return Lx.None;
				} ));
		// level0: <level1> = <level0>
		Lx.SetIndex(Lx.G["HCOMP"], "Expression_Level0", new LuaFn( __a =>
				{
					object? self_8 = Lx.Arg(__a, 0);
					object? leftLeaf_3 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 1.0));
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "EQUAL")))) ) // =
					{
						object? rightLeaf_5 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						if ( Lx.Truthy(Lx.Index(leftLeaf_3, "Memory")) )
						{
							if ( Lx.Truthy(Lx.Index(rightLeaf_5, "Memory")) )
							{
								if ( (Lx.Truthy(Lx.Index(Lx.Index(leftLeaf_3, "Memory"), "CopySize")) && Lx.Truthy(Lx.Index(Lx.Index(rightLeaf_5, "Memory"), "CopySize"))) )
								{
									object? topLeaf = Lx.First(Lx.CallM(self_8, "NewOpcode", "mov", leftLeaf_3, rightLeaf_5));
									object? curLeaf = topLeaf;
									object? tempLeftLeaf = null, tempRightLeaf = null;
									{
										double _t15 = Lx.N(1.0), _t16 = Lx.N(Lx.Sub(Lx.First(Lx.Call(Lx.Index(Lx.G["math"], "min"), Lx.Index(Lx.Index(leftLeaf_3, "Memory"), "CopySize"), Lx.Index(Lx.Index(rightLeaf_5, "Memory"), "CopySize"))), 1.0)), _t17 = Lx.N(1.0);
										for ( ; _t17 > 0 ? _t15 <= _t16 : _t15 >= _t16; _t15 += _t17 )
										{
											object? i_4 = _t15;
											tempLeftLeaf = Lx.Tbl(("CurrentPosition", Lx.Index(leftLeaf_3, "CurrentPosition")), ("Memory", Lx.Index(leftLeaf_3, "Memory")), ("MemAddrOffset", i_4));
											tempRightLeaf = Lx.Tbl(("CurrentPosition", Lx.Index(rightLeaf_5, "CurrentPosition")), ("Memory", Lx.Index(rightLeaf_5, "Memory")), ("MemAddrOffset", i_4));
											Lx.SetIndex(curLeaf, "PreviousLeaf", Lx.First(Lx.CallM(self_8, "NewOpcode", "mov", tempLeftLeaf, tempRightLeaf)));
											curLeaf = Lx.Index(curLeaf, "PreviousLeaf");
										}
									}
									// example of generated output (because previousleaf is parsed before the leaf containing previousleaf)
									// MOV #0+2,#3+2
									// MOV #0+1,#3+1
									// MOV #0,#3
									// * Mark these both with an offset so they won't warn
									Lx.SetIndex(leftLeaf_3, "MemAddrOffset", 0.0);
									Lx.SetIndex(rightLeaf_5, "MemAddrOffset", 0.0);
									Lx.SetIndex(curLeaf, "Comment", Lx.Index(topLeaf, "Comment"));
									Lx.SetIndex(topLeaf, "Comment", null);
									return new object?[] { topLeaf };
								}
							}
							else if ( Lx.Truthy(Lx.Index(rightLeaf_5, "MemoryRegister")) )
							{
								if ( (Lx.Truthy(Lx.Index(Lx.Index(leftLeaf_3, "Memory"), "CopySize")) && Lx.Truthy(Lx.Index(rightLeaf_5, "CopySize"))) )
								{
									object? topLeaf_2 = Lx.First(Lx.CallM(self_8, "NewOpcode", "mov", leftLeaf_3, rightLeaf_5));
									object? curLeaf_2 = topLeaf_2;
									object? tempLeftLeaf_2 = null;
									{
										double _t18 = Lx.N(1.0), _t19 = Lx.N(Lx.Sub(Lx.First(Lx.Call(Lx.Index(Lx.G["math"], "min"), Lx.Index(Lx.Index(leftLeaf_3, "Memory"), "CopySize"), Lx.Index(rightLeaf_5, "CopySize"))), 1.0)), _t20 = Lx.N(1.0);
										for ( ; _t20 > 0 ? _t18 <= _t19 : _t18 >= _t19; _t18 += _t20 )
										{
											object? i_5 = _t18;
											tempLeftLeaf_2 = Lx.Tbl(("CurrentPosition", Lx.Index(leftLeaf_3, "CurrentPosition")), ("Memory", Lx.Index(leftLeaf_3, "Memory")), ("MemAddrOffset", i_5));
											Lx.SetIndex(curLeaf_2, "PreviousLeaf", Lx.First(Lx.CallM(self_8, "NewOpcode", "inc", Lx.Tbl(("Register", Lx.Index(rightLeaf_5, "MemoryRegister"))))));
											curLeaf_2 = Lx.Index(curLeaf_2, "PreviousLeaf");
											Lx.SetIndex(curLeaf_2, "PreviousLeaf", Lx.First(Lx.CallM(self_8, "NewOpcode", "mov", tempLeftLeaf_2, rightLeaf_5)));
											curLeaf_2 = Lx.Index(curLeaf_2, "PreviousLeaf");
										}
									}
									// example of generated output (because previousleaf is parsed before the leaf containing previousleaf)
									// MOV #0+2,#R0
									// INC R0
									// MOV #0+1,#R0
									// INC R0
									// MOV #0,#R0
									// * Mark these both with an offset so they won't warn
									Lx.SetIndex(leftLeaf_3, "MemAddrOffset", 0.0);
									Lx.SetIndex(rightLeaf_5, "MemAddrOffset", 0.0);
									Lx.SetIndex(curLeaf_2, "Comment", Lx.Index(topLeaf_2, "Comment"));
									Lx.SetIndex(topLeaf_2, "Comment", null);
									return new object?[] { topLeaf_2 };
								}
							}
						}
						// Mark this leaf as an explict assign operation
						object? operationLeaf_4 = Lx.First(Lx.CallM(self_8, "NewOpcode", "mov", leftLeaf_3, rightLeaf_5));
						Lx.SetIndex(operationLeaf_4, "ExplictAssign", true);
						Lx.SetIndex(operationLeaf_4, "ReturnAfterAssign", true);
						return new object?[] { operationLeaf_4 };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "LSS")))) ) // <
					{
						object? rightLeaf_6 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						return Lx.CallM(self_8, "NewOpcode", "max", Lx.First(Lx.CallM(self_8, "NewOpcode", "fsgn", Lx.First(Lx.CallM(self_8, "NewOpcode", "sub", rightLeaf_6, leftLeaf_3)), Lx.Tbl(("TrigonometryHack", true)))), Lx.Tbl(("Constant", 0.0)));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "GTR")))) ) // >
					{
						object? rightLeaf_7 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						return Lx.CallM(self_8, "NewOpcode", "max", Lx.First(Lx.CallM(self_8, "NewOpcode", "fsgn", Lx.First(Lx.CallMA(self_8, "NewOpcode", Lx.Cat(new object?[] { "neg" }, Lx.CallM(self_8, "NewOpcode", "sub", rightLeaf_7, leftLeaf_3)))), Lx.Tbl(("TrigonometryHack", true)))), Lx.Tbl(("Constant", 0.0)));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "LEQ")))) ) // <=
					{
						// FIXME: returns "0", "1", or "2" instead of just 1 or 0
						// Does not alter comparsions, but might be annoying?
						object? rightLeaf_8 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						return Lx.CallM(self_8, "NewOpcode", "max", Lx.First(Lx.CallMA(self_8, "NewOpcode", Lx.Cat(new object?[] { "inc" }, Lx.CallM(self_8, "NewOpcode", "fsgn", Lx.First(Lx.CallM(self_8, "NewOpcode", "sub", rightLeaf_8, leftLeaf_3)), Lx.Tbl(("TrigonometryHack", true)))))), Lx.Tbl(("Constant", 0.0)));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "GEQ")))) ) // >=
					{
						// FIXME: returns "0", "1", or "2" instead of just 1 or 0
						// Does not alter comparsions, but might be annoying?
						object? rightLeaf_9 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						return Lx.CallM(self_8, "NewOpcode", "max", Lx.First(Lx.CallMA(self_8, "NewOpcode", Lx.Cat(new object?[] { "inc" }, Lx.CallM(self_8, "NewOpcode", "fsgn", Lx.First(Lx.CallMA(self_8, "NewOpcode", Lx.Cat(new object?[] { "neg" }, Lx.CallM(self_8, "NewOpcode", "sub", rightLeaf_9, leftLeaf_3)))), Lx.Tbl(("TrigonometryHack", true)))))), Lx.Tbl(("Constant", 0.0)));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "EQL")))) ) // ==
					{
						object? rightLeaf_10 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						return Lx.CallMA(self_8, "NewOpcode", Lx.Cat(new object?[] { "lneg" }, Lx.CallM(self_8, "NewOpcode", "fsgn", Lx.First(Lx.CallM(self_8, "NewOpcode", "fabs", Lx.First(Lx.CallM(self_8, "NewOpcode", "sub", rightLeaf_10, leftLeaf_3)), Lx.Tbl(("TrigonometryHack", true)))), Lx.Tbl(("TrigonometryHack", true)))));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "NEQ")))) ) // !=
					{
						object? rightLeaf_11 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						return Lx.CallM(self_8, "NewOpcode", "fsgn", Lx.First(Lx.CallM(self_8, "NewOpcode", "fabs", Lx.First(Lx.CallM(self_8, "NewOpcode", "sub", rightLeaf_11, leftLeaf_3)), Lx.Tbl(("TrigonometryHack", true)))), Lx.Tbl(("TrigonometryHack", true)));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "EQLADD")))) ) // +=
					{
						object? rightLeaf_12 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						object? operationLeaf_5 = Lx.First(Lx.CallM(self_8, "NewOpcode", "add", leftLeaf_3, rightLeaf_12));
						Lx.SetIndex(operationLeaf_5, "ExplictAssign", true);
						Lx.SetIndex(operationLeaf_5, "ReturnAfterAssign", true);
						return new object?[] { operationLeaf_5 };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "EQLSUB")))) ) // -=
					{
						object? rightLeaf_13 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						object? operationLeaf_6 = Lx.First(Lx.CallM(self_8, "NewOpcode", "sub", leftLeaf_3, rightLeaf_13));
						Lx.SetIndex(operationLeaf_6, "ExplictAssign", true);
						Lx.SetIndex(operationLeaf_6, "ReturnAfterAssign", true);
						return new object?[] { operationLeaf_6 };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "EQLMUL")))) ) // *=
					{
						object? rightLeaf_14 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						object? operationLeaf_7 = Lx.First(Lx.CallM(self_8, "NewOpcode", "mul", leftLeaf_3, rightLeaf_14));
						Lx.SetIndex(operationLeaf_7, "ExplictAssign", true);
						Lx.SetIndex(operationLeaf_7, "ReturnAfterAssign", true);
						return new object?[] { operationLeaf_7 };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "EQLDIV")))) ) // /=
					{
						object? rightLeaf_15 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						object? operationLeaf_8 = Lx.First(Lx.CallM(self_8, "NewOpcode", "div", leftLeaf_3, rightLeaf_15));
						Lx.SetIndex(operationLeaf_8, "ExplictAssign", true);
						Lx.SetIndex(operationLeaf_8, "ReturnAfterAssign", true);
						return new object?[] { operationLeaf_8 };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "SHR")))) ) // >>
					{
						object? rightLeaf_16 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						object? operationLeaf_9 = Lx.First(Lx.CallM(self_8, "NewOpcode", "bshr", leftLeaf_3, rightLeaf_16));
						Lx.SetIndex(operationLeaf_9, "ExplictAssign", true);
						Lx.SetIndex(operationLeaf_9, "ReturnAfterAssign", true);
						return new object?[] { operationLeaf_9 };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_8, "MatchToken", Lx.Index(Lx.Index(self_8, "TOKEN"), "SHL")))) ) // <<
					{
						object? rightLeaf_17 = Lx.First(Lx.CallM(self_8, "Expression_LevelLeaf", 0.0));
						object? operationLeaf_10 = Lx.First(Lx.CallM(self_8, "NewOpcode", "bshl", leftLeaf_3, rightLeaf_17));
						Lx.SetIndex(operationLeaf_10, "ExplictAssign", true);
						Lx.SetIndex(operationLeaf_10, "ReturnAfterAssign", true);
						return new object?[] { operationLeaf_10 };
					}
					else
					{
						return new object?[] { leftLeaf_3 };
					}
					return Lx.None;
				} ));
		// Compile a single expression (statement) and return corresponding leaf
		Lx.SetIndex(Lx.G["HCOMP"], "Expression", new LuaFn( __a =>
				{
					object? self_9 = Lx.Arg(__a, 0);
					object? leaf = Lx.First(Lx.CallM(self_9, "Expression_Level0"));
					return new object?[] { leaf };
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Constant expression parser
		// Each level function returns 3 values
		//   1 Is return value constant (true/false)
		//   2 Is return value precise (false if value depends on floating pointer)
		//   3 Return value (or magic value)
		//level3: (<level0>) or <constant>
		Lx.SetIndex(Lx.G["HCOMP"], "ConstantExpression_Level3", new LuaFn( __a =>
				{
					object? self_10 = Lx.Arg(__a, 0);
					object? constSign = 1.0;
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "MINUS")))) )
					{
						constSign = Lx.Unm(1.0);
					}
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "PLUS")))) )
					{
						constSign = 1.0;
					}
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "AND")))) ) // &pointer
					{
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "IDENT")))) )
						{
							object? label_6 = Lx.First(Lx.CallM(self_10, "GetLabel", Lx.Index(self_10, "TokenData")));
							// Check if it's a pointer of array member (always dynamic)
							if ( (Lx.Truthy(Lx.Index(label_6, "Array")) && Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "LSUBSCR"))))) )
							{
								return new object?[] { false };
							}
							// Check if it's any of the known types
							if ( Lx.Eq(Lx.Index(label_6, "Type"), "Pointer") )
							{
								Lx.CallM(self_10, "Error", Lx.Concat("Ident ", Lx.Concat(Lx.Index(self_10, "TokenData"), " is not a variable")));
							}
							else if ( Lx.Eq(Lx.Index(label_6, "Type"), "Variable") )
							{
								if ( (Lx.Truthy(Lx.Index(label_6, "Value")) && !(Lx.Truthy(Lx.Index(Lx.Index(self_10, "Settings"), "GenerateLibrary")))) )
								{
									return new object?[] { true, true, Lx.Mul(Lx.Index(label_6, "Value"), constSign) };
								}
								else
								{
									return new object?[] { true, false, Lx.Index(Lx.Index(self_10, "Settings"), "MagicValue") };
								}
							}
							else if ( Lx.Eq(Lx.Index(label_6, "Type"), "Stack") )
							{
								// Pointer to stack value is not a constant
								return new object?[] { false };
							}
							else if ( Lx.Eq(Lx.Index(label_6, "Type"), "Register") )
							{
								if ( Lx.Eq(Lx.Index(Lx.Index(self_10, "RegisterIdentities"), Lx.Index(label_6, "Name")), Lx.Unm(1.0)) )
								{
									Lx.CallM(self_10, "Error", "Attempting to use register variable after zapping it");
								}
								// Register variable is not a constant
								return new object?[] { false };
							}
							else if ( Lx.Eq(Lx.Index(label_6, "Type"), "Unknown") )
							{
								return new object?[] { true, false, Lx.Index(Lx.Index(self_10, "Settings"), "MagicValue") };
							}
							else
							{
								Lx.CallM(self_10, "Error", Lx.Concat("Ident ", Lx.Concat(Lx.Index(self_10, "TokenData"), " is not a label/pointer")));
							}
						}
						else
						{
							return new object?[] { false };
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "NUMBER")))) )
					{
						return new object?[] { true, true, Lx.Mul(Lx.Index(self_10, "TokenData"), constSign) };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "CHAR")))) )
					{
						return new object?[] { true, true, Lx.Mul(Lx.Index(self_10, "TokenData"), constSign) };
					}
					else if ( (Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "STRING")))) && !(Lx.Truthy(Lx.Index(self_10, "IgnoreStringInExpression")))) )
					{
						object? stringData = Lx.Index(self_10, "TokenData");
						while ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "STRING")))) )
						{
							stringData = Lx.Concat(stringData, Lx.Index(self_10, "TokenData"));
						}
						if ( Lx.Truthy(Lx.Index(Lx.Index(self_10, "GlobalStringTable"), stringData)) )
						{
							if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_10, "GlobalStringTable"), stringData), "Label"), "Value")) )
							{
								return new object?[] { true, true, Lx.Mul(Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_10, "GlobalStringTable"), stringData), "Label"), "Value"), constSign) };
							}
							else
							{
								return new object?[] { true, false, Lx.Index(Lx.Index(self_10, "Settings"), "MagicValue") };
							}
						}
						else
						{
							if ( Lx.Truthy(Lx.Index(self_10, "StringsTable")) )
							{
								if ( Lx.Truthy(Lx.Index(Lx.Index(self_10, "StringsTable"), stringData)) )
								{
									if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_10, "StringsTable"), stringData), "Label"), "Value")) )
									{
										return new object?[] { true, true, Lx.Mul(Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_10, "StringsTable"), stringData), "Label"), "Value"), constSign) };
									}
									else
									{
										return new object?[] { true, false, Lx.Index(Lx.Index(self_10, "Settings"), "MagicValue") };
									}
								}
								else
								{
									Lx.SetIndex(Lx.Index(self_10, "StringsTable"), stringData, Lx.First(Lx.CallM(self_10, "NewLeaf")));
									Lx.SetIndex(Lx.Index(Lx.Index(self_10, "StringsTable"), stringData), "Opcode", "DATA");
									Lx.SetIndex(Lx.Index(Lx.Index(self_10, "StringsTable"), stringData), "Data", Lx.Tbl((1.0, stringData), (2.0, 0.0)));
									object? stringLabel = Lx.First(Lx.CallM(self_10, "GetTempLabel"));
									Lx.SetIndex(stringLabel, "Leaf", Lx.Index(Lx.Index(self_10, "StringsTable"), stringData));
									Lx.SetIndex(Lx.Index(Lx.Index(self_10, "StringsTable"), stringData), "Label", stringLabel);
									Lx.SetIndex(Lx.Index(self_10, "GlobalStringTable"), stringData, Lx.Index(Lx.Index(self_10, "StringsTable"), stringData));
									return new object?[] { true, false, Lx.Index(Lx.Index(self_10, "Settings"), "MagicValue") };
								}
							}
							else
							{
								return new object?[] { false };
							}
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "IDENT")))) )
					{
						object? label_7 = Lx.First(Lx.CallM(self_10, "GetLabel", Lx.Index(self_10, "TokenData")));
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "LSUBSCR")))) )
						{
							// Array access is never constant
							return new object?[] { false };
						}
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "LPAREN")))) )
						{
							// Function calls are never constant
							return new object?[] { false };
						}
						if ( Lx.Eq(Lx.Index(label_7, "Type"), "Pointer") )
						{
							// Pointers are constant
							if ( (Lx.Truthy(Lx.Index(label_7, "Value")) && !(Lx.Truthy(Lx.Index(Lx.Index(self_10, "Settings"), "GenerateLibrary")))) )
							{
								return new object?[] { true, true, Lx.Mul(Lx.Index(label_7, "Value"), constSign) };
							}
							else
							{
								return new object?[] { true, false, Lx.Index(Lx.Index(self_10, "Settings"), "MagicValue") };
							}
						}
						else if ( Lx.Eq(Lx.Index(label_7, "Type"), "Variable") )
						{
							if ( Lx.Truthy(Lx.Index(label_7, "Array")) )
							{
								// Array variables must be treated as pointers
								if ( (Lx.Truthy(Lx.Index(label_7, "Value")) && !(Lx.Truthy(Lx.Index(Lx.Index(self_10, "Settings"), "GenerateLibrary")))) )
								{
									return new object?[] { true, true, Lx.Mul(Lx.Index(label_7, "Value"), constSign) };
								}
								else
								{
									return new object?[] { true, false, Lx.Index(Lx.Index(self_10, "Settings"), "MagicValue") };
								}
							}
							else
							{
								// Variables are not constant
								return new object?[] { false };
							}
						}
						else if ( Lx.Eq(Lx.Index(label_7, "Type"), "Stack") )
						{
							// Stack variables are not constant
							return new object?[] { false };
						}
						else if ( Lx.Eq(Lx.Index(label_7, "Type"), "Register") )
						{
							if ( Lx.Eq(Lx.Index(Lx.Index(self_10, "RegisterIdentities"), Lx.Index(label_7, "Name")), Lx.Unm(1.0)) )
							{
								Lx.CallM(self_10, "Error", "Attempting to use register variable after zapping it");
							}
							// Register variable is not a constant
							return new object?[] { false };
						}
						else if ( Lx.Eq(Lx.Index(label_7, "Type"), "Unknown") )
						{
							if ( Lx.Truthy(Lx.Index(self_10, "MostLikelyConstantExpression")) )
							{
								// Unknown variables are not constant, but they usually are.
								return new object?[] { true, false, Lx.Index(Lx.Index(self_10, "Settings"), "MagicValue") };
							}
							else
							{
								// It's probably not a constant expression
								return new object?[] { false };
							}
						}
						else
						{
							// If this variable wasn't really constant, the error will be caught
							// on the final output stage when all constant expressions are
							// recalculated
							Lx.CallM(self_10, "Error", Lx.Concat("Ident ", Lx.Concat(Lx.Index(self_10, "TokenData"), " is not a label/pointer")));
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "LPAREN")))) )
					{
						var _t21 = Lx.CallM(self_10, "ConstantExpression_Level0");
						object? isConst = Lx.At(_t21, 0);
						object? isPrecise = Lx.At(_t21, 1);
						object? Value = Lx.At(_t21, 2);
						if ( !(Lx.Truthy(isConst)) )
						{
							return new object?[] { false };
						}
						Lx.CallM(self_10, "MatchToken", Lx.Index(Lx.Index(self_10, "TOKEN"), "RPAREN"));
						//FIXME: this should be expect when you NEED constant value, and match when you TEST FOR constant value
						return new object?[] { true, isPrecise, Lx.Mul(Value, constSign) };
					}
					return new object?[] { false };
					return Lx.None;
				} ));
		//level2: <level3> * <level2>
		Lx.SetIndex(Lx.G["HCOMP"], "ConstantExpression_Level2", new LuaFn( __a =>
				{
					object? self_11 = Lx.Arg(__a, 0);
					var _t22 = Lx.CallM(self_11, "ConstantExpression_Level3");
					object? leftConst = Lx.At(_t22, 0);
					object? leftPrecise = Lx.At(_t22, 1);
					object? leftValue = Lx.At(_t22, 2);
					if ( !(Lx.Truthy(leftConst)) )
					{
						return new object?[] { false };
					}
					object? token_3 = Lx.First(Lx.CallM(self_11, "PeekToken"));
					if ( (((Lx.Eq(token_3, Lx.Index(Lx.Index(self_11, "TOKEN"), "TIMES")) || Lx.Eq(token_3, Lx.Index(Lx.Index(self_11, "TOKEN"), "SLASH"))) || Lx.Eq(token_3, Lx.Index(Lx.Index(self_11, "TOKEN"), "POWER"))) || Lx.Eq(token_3, Lx.Index(Lx.Index(self_11, "TOKEN"), "MODULUS"))) )
					{
						Lx.CallM(self_11, "NextToken");
						var _t23 = Lx.CallM(self_11, "ConstantExpression_Level2");
						object? rightConst = Lx.At(_t23, 0);
						object? rightPrecise = Lx.At(_t23, 1);
						object? rightValue = Lx.At(_t23, 2);
						if ( !(Lx.Truthy(rightConst)) )
						{
							return new object?[] { false };
						}
						if ( Lx.Eq(token_3, Lx.Index(Lx.Index(self_11, "TOKEN"), "TIMES")) )
						{
							return new object?[] { true, Lx.And(leftPrecise, () => rightPrecise), Lx.Mul(leftValue, rightValue) };
						}
						if ( Lx.Eq(token_3, Lx.Index(Lx.Index(self_11, "TOKEN"), "SLASH")) )
						{
							return new object?[] { true, Lx.And(leftPrecise, () => rightPrecise), Lx.Div(leftValue, rightValue) };
						}
						if ( Lx.Eq(token_3, Lx.Index(Lx.Index(self_11, "TOKEN"), "POWER")) )
						{
							return new object?[] { true, Lx.And(leftPrecise, () => rightPrecise), Lx.Pow(leftValue, rightValue) };
						}
						if ( Lx.Eq(token_3, Lx.Index(Lx.Index(self_11, "TOKEN"), "MODULUS")) )
						{
							return new object?[] { true, Lx.And(leftPrecise, () => rightPrecise), Lx.Mod(leftValue, rightValue) };
						}
					}
					else
					{
						return new object?[] { true, leftPrecise, leftValue };
					}
					return Lx.None;
				} ));
		//level1: <level2> + <level0>
		Lx.SetIndex(Lx.G["HCOMP"], "ConstantExpression_Level1", new LuaFn( __a =>
				{
					object? self_12 = Lx.Arg(__a, 0);
					var _t24 = Lx.CallM(self_12, "ConstantExpression_Level2");
					object? leftConst_2 = Lx.At(_t24, 0);
					object? leftPrecise_2 = Lx.At(_t24, 1);
					object? leftValue_2 = Lx.At(_t24, 2);
					if ( !(Lx.Truthy(leftConst_2)) )
					{
						return new object?[] { false };
					}
					object? token_4 = Lx.First(Lx.CallM(self_12, "PeekToken"));
					if ( (Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "PLUS")) || Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "MINUS"))) )
					{
						if ( Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "PLUS")) )
						{
							Lx.CallM(self_12, "NextToken");
						}
						var _t25 = Lx.CallM(self_12, "ConstantExpression_Level0");
						object? rightConst_2 = Lx.At(_t25, 0);
						object? rightPrecise_2 = Lx.At(_t25, 1);
						object? rightValue_2 = Lx.At(_t25, 2);
						if ( !(Lx.Truthy(rightConst_2)) )
						{
							return new object?[] { false };
						}
						return new object?[] { true, Lx.And(leftPrecise_2, () => rightPrecise_2), Lx.Add(leftValue_2, rightValue_2) };
					}
					else if ( (Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "LAND")) || Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "LOR"))) )
					{
						// &&, ||
						Lx.CallM(self_12, "NextToken");
						var _t26 = Lx.CallM(self_12, "ConstantExpression_Level0");
						object? rightConst_3 = Lx.At(_t26, 0);
						object? rightPrecise_3 = Lx.At(_t26, 1);
						object? rightValue_3 = Lx.At(_t26, 2);
						if ( !(Lx.Truthy(rightConst_3)) )
						{
							return new object?[] { false };
						}
						if ( Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "LAND")) )
						{
							if ( (Lx.Gt(leftValue_2, 0.0) && Lx.Gt(rightValue_3, 0.0)) )
							{
								return new object?[] { true, Lx.And(leftPrecise_2, () => rightPrecise_3), 1.0 };
							}
							else
							{
								return new object?[] { true, Lx.And(leftPrecise_2, () => rightPrecise_3), 0.0 };
							}
						}
						if ( Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "LOR")) )
						{
							if ( (Lx.Gt(leftValue_2, 0.0) || Lx.Gt(rightValue_3, 0.0)) )
							{
								return new object?[] { true, Lx.And(leftPrecise_2, () => rightPrecise_3), 1.0 };
							}
							else
							{
								return new object?[] { true, Lx.And(leftPrecise_2, () => rightPrecise_3), 0.0 };
							}
						}
					}
					else if ( ((Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "AND")) || Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "OR"))) || Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "XOR"))) )
					{
						// &, |, ^
						Lx.CallM(self_12, "NextToken");
						var _t27 = Lx.CallM(self_12, "ConstantExpression_Level0");
						object? rightConst_4 = Lx.At(_t27, 0);
						object? rightPrecise_4 = Lx.At(_t27, 1);
						object? rightValue_4 = Lx.At(_t27, 2);
						if ( !(Lx.Truthy(rightConst_4)) )
						{
							return new object?[] { false };
						}
						if ( Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "AND")) )
						{
							return Lx.Cat(new object?[] { true, Lx.And(leftPrecise_2, () => rightPrecise_4) }, Lx.CallM(self_12, "BinaryAnd", leftValue_2, rightValue_4));
						}
						if ( Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "OR")) )
						{
							return Lx.Cat(new object?[] { true, Lx.And(leftPrecise_2, () => rightPrecise_4) }, Lx.CallM(self_12, "BinaryOr", leftValue_2, rightValue_4));
						}
						if ( Lx.Eq(token_4, Lx.Index(Lx.Index(self_12, "TOKEN"), "XOR")) )
						{
							return Lx.Cat(new object?[] { true, Lx.And(leftPrecise_2, () => rightPrecise_4) }, Lx.CallM(self_12, "BinaryXor", leftValue_2, rightValue_4));
						}
					}
					else
					{
						return new object?[] { true, leftPrecise_2, leftValue_2 };
					}
					return Lx.None;
				} ));
		//level0: <level1> = <level1>
		Lx.SetIndex(Lx.G["HCOMP"], "ConstantExpression_Level0", new LuaFn( __a =>
				{
					object? self_13 = Lx.Arg(__a, 0);
					var _t28 = Lx.CallM(self_13, "ConstantExpression_Level1");
					object? leftConst_3 = Lx.At(_t28, 0);
					object? leftPrecise_3 = Lx.At(_t28, 1);
					object? leftValue_3 = Lx.At(_t28, 2);
					if ( !(Lx.Truthy(leftConst_3)) )
					{
						return new object?[] { false };
					}
					if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "EQUAL")))) ) // =
					{
						return new object?[] { false };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "LSS")))) ) // <
					{
						var _t29 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_5 = Lx.At(_t29, 0);
						object? rightPrecise_5 = Lx.At(_t29, 1);
						object? rightValue_5 = Lx.At(_t29, 2);
						if ( !(Lx.Truthy(rightConst_5)) )
						{
							return new object?[] { false };
						}
						if ( Lx.Lt(leftValue_3, rightValue_5) )
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_5), 1.0 };
						}
						else
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_5), 0.0 };
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "GTR")))) ) // >
					{
						var _t30 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_6 = Lx.At(_t30, 0);
						object? rightPrecise_6 = Lx.At(_t30, 1);
						object? rightValue_6 = Lx.At(_t30, 2);
						if ( !(Lx.Truthy(rightConst_6)) )
						{
							return new object?[] { false };
						}
						if ( Lx.Gt(leftValue_3, rightValue_6) )
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_6), 1.0 };
						}
						else
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_6), 0.0 };
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "LEQ")))) ) // <=
					{
						var _t31 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_7 = Lx.At(_t31, 0);
						object? rightPrecise_7 = Lx.At(_t31, 1);
						object? rightValue_7 = Lx.At(_t31, 2);
						if ( !(Lx.Truthy(rightConst_7)) )
						{
							return new object?[] { false };
						}
						if ( Lx.Le(leftValue_3, rightValue_7) )
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_7), 1.0 };
						}
						else
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_7), 0.0 };
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "GEQ")))) ) // >=
					{
						var _t32 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_8 = Lx.At(_t32, 0);
						object? rightPrecise_8 = Lx.At(_t32, 1);
						object? rightValue_8 = Lx.At(_t32, 2);
						if ( !(Lx.Truthy(rightConst_8)) )
						{
							return new object?[] { false };
						}
						if ( Lx.Ge(leftValue_3, rightValue_8) )
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_8), 1.0 };
						}
						else
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_8), 0.0 };
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "EQL")))) ) // ==
					{
						var _t33 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_9 = Lx.At(_t33, 0);
						object? rightPrecise_9 = Lx.At(_t33, 1);
						object? rightValue_9 = Lx.At(_t33, 2);
						if ( !(Lx.Truthy(rightConst_9)) )
						{
							return new object?[] { false };
						}
						if ( Lx.Eq(leftValue_3, rightValue_9) )
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_9), 1.0 };
						}
						else
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_9), 0.0 };
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "NEQ")))) ) // !=
					{
						var _t34 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_10 = Lx.At(_t34, 0);
						object? rightPrecise_10 = Lx.At(_t34, 1);
						object? rightValue_10 = Lx.At(_t34, 2);
						if ( !(Lx.Truthy(rightConst_10)) )
						{
							return new object?[] { false };
						}
						if ( !Lx.Eq(leftValue_3, rightValue_10) )
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_10), 1.0 };
						}
						else
						{
							return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_10), 0.0 };
						}
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "EQLADD")))) ) // +=
					{
						var _t35 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_11 = Lx.At(_t35, 0);
						object? rightPrecise_11 = Lx.At(_t35, 1);
						object? rightValue_11 = Lx.At(_t35, 2);
						if ( !(Lx.Truthy(rightConst_11)) )
						{
							return new object?[] { false };
						}
						return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_11), Lx.Add(leftValue_3, rightValue_11) };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "EQLSUB")))) ) // -=
					{
						var _t36 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_12 = Lx.At(_t36, 0);
						object? rightPrecise_12 = Lx.At(_t36, 1);
						object? rightValue_12 = Lx.At(_t36, 2);
						if ( !(Lx.Truthy(rightConst_12)) )
						{
							return new object?[] { false };
						}
						return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_12), Lx.Sub(leftValue_3, rightValue_12) };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "EQLMUL")))) ) // *=
					{
						var _t37 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_13 = Lx.At(_t37, 0);
						object? rightPrecise_13 = Lx.At(_t37, 1);
						object? rightValue_13 = Lx.At(_t37, 2);
						if ( !(Lx.Truthy(rightConst_13)) )
						{
							return new object?[] { false };
						}
						return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_13), Lx.Mul(leftValue_3, rightValue_13) };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "EQLDIV")))) ) // /=
					{
						var _t38 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_14 = Lx.At(_t38, 0);
						object? rightPrecise_14 = Lx.At(_t38, 1);
						object? rightValue_14 = Lx.At(_t38, 2);
						if ( !(Lx.Truthy(rightConst_14)) )
						{
							return new object?[] { false };
						}
						return new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_14), Lx.Div(leftValue_3, rightValue_14) };
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "SHR")))) ) // >>
					{
						var _t39 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_15 = Lx.At(_t39, 0);
						object? rightPrecise_15 = Lx.At(_t39, 1);
						object? rightValue_15 = Lx.At(_t39, 2);
						if ( !(Lx.Truthy(rightConst_15)) )
						{
							return new object?[] { false };
						}
						return Lx.Cat(new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_15) }, Lx.CallM(self_13, "BinarySHR", leftValue_3, rightValue_15));
					}
					else if ( Lx.Truthy(Lx.First(Lx.CallM(self_13, "MatchToken", Lx.Index(Lx.Index(self_13, "TOKEN"), "SHL")))) ) // <<
					{
						var _t40 = Lx.CallM(self_13, "ConstantExpression_Level0");
						object? rightConst_16 = Lx.At(_t40, 0);
						object? rightPrecise_16 = Lx.At(_t40, 1);
						object? rightValue_16 = Lx.At(_t40, 2);
						if ( !(Lx.Truthy(rightConst_16)) )
						{
							return new object?[] { false };
						}
						return Lx.Cat(new object?[] { true, Lx.And(leftPrecise_3, () => rightPrecise_16) }, Lx.CallM(self_13, "BinarySHL", leftValue_3, rightValue_16));
					}
					return new object?[] { true, leftPrecise_3, leftValue_3 };
					return Lx.None;
				} ));
		// Calculate constant expression and return expression
		Lx.SetIndex(Lx.G["HCOMP"], "ConstantExpression", new LuaFn( __a =>
				{
					object? self_14 = Lx.Arg(__a, 0);
					object? needResultNow = Lx.Arg(__a, 1);
					object? startLevel = Lx.Arg(__a, 2);
					Lx.CallM(self_14, "SaveParserState");
					object? isConst_2 = null, isPrecise_2 = null, value_ = null;
					if ( Lx.Eq(startLevel, 3.0) )
					{
						var _t41 = Lx.CallM(self_14, "ConstantExpression_Level3");
						isConst_2 = Lx.At(_t41, 0);
						isPrecise_2 = Lx.At(_t41, 1);
						value_ = Lx.At(_t41, 2);
					}
					else if ( Lx.Eq(startLevel, 2.0) )
					{
						var _t42 = Lx.CallM(self_14, "ConstantExpression_Level2");
						isConst_2 = Lx.At(_t42, 0);
						isPrecise_2 = Lx.At(_t42, 1);
						value_ = Lx.At(_t42, 2);
					}
					else if ( Lx.Eq(startLevel, 1.0) )
					{
						var _t43 = Lx.CallM(self_14, "ConstantExpression_Level1");
						isConst_2 = Lx.At(_t43, 0);
						isPrecise_2 = Lx.At(_t43, 1);
						value_ = Lx.At(_t43, 2);
					}
					else
					{
						var _t44 = Lx.CallM(self_14, "ConstantExpression_Level0");
						isConst_2 = Lx.At(_t44, 0);
						isPrecise_2 = Lx.At(_t44, 1);
						value_ = Lx.At(_t44, 2);
					}
					if ( Lx.Truthy(isPrecise_2) )
					{
						return new object?[] { true, value_ };
					}
					else
					{
						if ( Lx.Truthy(needResultNow) )
						{
							Lx.CallM(self_14, "RestoreParserState");
							return new object?[] { false };
						}
						if ( Lx.Truthy(isConst_2) )
						{
							// Return list of tokens that correspond to parsed expression
							// This is used to recalculate expression later
							return Lx.Cat(new object?[] { true, null }, Lx.CallM(self_14, "GetSavedTokens"));
						}
						else
						{
							Lx.CallM(self_14, "RestoreParserState");
							return new object?[] { false };
						}
					}
					return Lx.None;
				} ));
	}
}
