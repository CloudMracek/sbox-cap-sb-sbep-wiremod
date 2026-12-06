// Translated from wire/client/text_editor/modes/zcpu.lua by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).
// Regenerate with the script instead of editing this file.
#nullable enable
namespace Wire;

public static class ModeZcpu
{
	public static void Load()
	{
		object? math_floor = Lx.Index(Lx.G["math"], "floor");
		object? string_gmatch = Lx.Index(Lx.G["string"], "gmatch");
		object? string_gsub = Lx.Index(Lx.G["string"], "gsub");
		object? draw_WordBox = Lx.Index(Lx.G["draw"], "WordBox");
		object? EDITOR = Lx.Tbl(("UseValidator", true), ("Validator", Lx.Index(Lx.G["CPULib"], "Validate")), ("E2HelperCategory", "ZASM"));
		// As an override, makes GPU and SPU use the ZCPU helper too
		// CPU hint box
		var _t1 = new object?[] { Lx.Tbl((1.0, 0.0), (2.0, 0.0)), false };
		object? oldpos = Lx.At(_t1, 0);
		object? haschecked = Lx.At(_t1, 1);
		Lx.SetIndex(EDITOR, "Think", new LuaFn( __a =>
				{
					object? self = Lx.Arg(__a, 0);
					object? caret = Lx.First(Lx.CallM(self, "CursorToCaret"));
					var _t2 = Lx.CallM(self, "getWordStart", caret, true);
					object? startpos = Lx.At(_t2, 0);
					object? word = Lx.At(_t2, 1);
					if ( (Lx.Truthy(word) && !Lx.Eq(word, "")) )
					{
						if ( !(Lx.Truthy(haschecked)) )
						{
							oldpos = Lx.Tbl((1.0, Lx.Index(startpos, 1.0)), (2.0, Lx.Index(startpos, 2.0)));
							haschecked = true;
							Lx.Call(Lx.Index(Lx.G["timer"], "Simple"), 0.3, new LuaFn( __a =>
												{
													if ( !(Lx.Truthy(self)) )
													{
														return Lx.None;
													}
													if ( !(Lx.Truthy(Lx.Index(self, "CursorToCaret"))) )
													{
														return Lx.None;
													}
													object? caret_2 = Lx.First(Lx.CallM(self, "CursorToCaret"));
													var _t3 = Lx.CallM(self, "getWordStart", caret_2, true);
													object? startpos_2 = Lx.At(_t3, 0);
													object? word_2 = Lx.At(_t3, 1);
													if ( (Lx.Eq(Lx.Index(startpos_2, 1.0), Lx.Index(oldpos, 1.0)) && Lx.Eq(Lx.Index(startpos_2, 2.0), Lx.Index(oldpos, 2.0))) )
													{
														Lx.SetIndex(self, "CurrentVarValue", Lx.Tbl((1.0, startpos_2), (2.0, word_2)));
													}
													return Lx.None;
												} ));
						}
						else if ( ((!Lx.Eq(Lx.Index(oldpos, 1.0), Lx.Index(startpos, 1.0)) || !Lx.Eq(Lx.Index(oldpos, 2.0), Lx.Index(startpos, 2.0))) && Lx.Truthy(haschecked)) )
						{
							haschecked = false;
							Lx.SetIndex(self, "CurrentVarValue", null);
							oldpos = Lx.Tbl((1.0, 0.0), (2.0, 0.0));
						}
					}
					else
					{
						Lx.SetIndex(self, "CurrentVarValue", null);
						haschecked = false;
						oldpos = Lx.Tbl((1.0, 0.0), (2.0, 0.0));
					}
					return Lx.None;
				} ));
		object? colors = Lx.Tbl(("normal", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 255.0, 255.0, 136.0))), (2.0, false))), ("opcode", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 255.0, 136.0, 0.0))), (2.0, false))), ("comment", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 128.0, 128.0, 128.0))), (2.0, false))), ("register", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 255.0, 255.0, 136.0))), (2.0, false))), ("number", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 232.0, 232.0, 0.0))), (2.0, false))), ("string", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 255.0, 136.0, 136.0))), (2.0, false))), ("filename", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 232.0, 232.0, 232.0))), (2.0, false))), ("label", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 255.0, 255.0, 176.0))), (2.0, false))), ("keyword", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 255.0, 136.0, 0.0))), (2.0, false))), ("memref", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 232.0, 232.0, 0.0))), (2.0, false))), ("pmacro", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 136.0, 136.0, 255.0))), (2.0, false))), ("error", Lx.Tbl((1.0, Lx.First(Lx.Call(Lx.G["Color"], 240.0, 96.0, 96.0))), (2.0, false))));
		//		["compare"]  = { Color(255, 186,  40), true},
		// Build lookup table for opcodes
		object? opcodeTable = new LuaT();
		foreach ( var _t4 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.G["CPULib"], "InstructionTable")), 2) )
		{
			object? k = _t4[0];
			object? v = _t4[1];
			if ( !Lx.Eq(Lx.Index(v, "Mnemonic"), "RESERVED") )
			{
				Lx.SetIndex(opcodeTable, Lx.Index(v, "Mnemonic"), true);
			}
		}
		object? RemoveInstructions = null;
		RemoveInstructions = new LuaFn( __a =>
		{
			object? indexes = Lx.Arg(__a, 0);
			foreach ( var _t5 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], indexes), 2) )
			{
				object? _ = _t5[0];
				object? v_2 = _t5[1];
				Lx.SetIndex(opcodeTable, Lx.Index(Lx.Index(Lx.Index(Lx.G["CPULib"], "InstructionTable"), v_2), "Mnemonic"), null);
			}
			return Lx.None;
		} );
		object? CreateInstructions = null;
		CreateInstructions = new LuaFn( __a =>
		{
			object? indexes_2 = Lx.Arg(__a, 0);
			foreach ( var _t6 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], indexes_2), 2) )
			{
				object? __2 = _t6[0];
				object? v_3 = _t6[1];
				object? inst = Lx.Index(Lx.Index(Lx.G["CPULib"], "InstructionTable"), v_3);
				if ( !Lx.Eq(Lx.Index(inst, "Mnemonic"), "RESERVED") )
				{
					Lx.SetIndex(opcodeTable, Lx.Index(inst, "Mnemonic"), true);
				}
			}
			return Lx.None;
		} );
		Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(Lx.G["CPULib"], "RemoveInstructionHooks"), RemoveInstructions);
		Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(Lx.G["CPULib"], "CreateInstructionHooks"), CreateInstructions);
		// Build lookup table for keywords
		object? keywordsList = Lx.Tbl((1.0, "GOTO"), (2.0, "FOR"), (3.0, "IF"), (4.0, "ELSE"), (5.0, "WHILE"), (6.0, "DO"), (7.0, "SWITCH"), (8.0, "CASE"), (9.0, "CONST"), (10.0, "RETURN"), (11.0, "BREAK"), (12.0, "CONTINUE"), (13.0, "EXPORT"), (14.0, "INLINE"), (15.0, "FORWARD"), (16.0, "REGISTER"), (17.0, "DB"), (18.0, "ALLOC"), (19.0, "SCALAR"), (20.0, "VECTOR1F"), (21.0, "VECTOR2F"), (22.0, "UV"), (23.0, "VECTOR3F"), (24.0, "VECTOR4F"), (25.0, "COLOR"), (26.0, "VEC1F"), (27.0, "VEC2F"), (28.0, "VEC3F"), (29.0, "VEC4F"), (30.0, "MATRIX"), (31.0, "STRING"), (32.0, "DB"), (33.0, "DEFINE"), (34.0, "CODE"), (35.0, "DATA"), (36.0, "ORG"), (37.0, "OFFSET"), (38.0, "INT48"), (39.0, "FLOAT"), (40.0, "CHAR"), (41.0, "VOID"), (42.0, "INT"), (43.0, "FLOAT"), (44.0, "CHAR"), (45.0, "VOID"), (46.0, "PRESERVE"), (47.0, "ZAP"), (48.0, "STRUCT"), (49.0, "VECTOR"));
		Lx.SetIndex(EDITOR, "keywordsTable", new LuaT());
		object? keywordsTable = Lx.Index(EDITOR, "keywordsTable");
		foreach ( var _t7 in Lx.ForIn(Lx.Call(Lx.G["pairs"], keywordsList), 2) )
		{
			object? k_2 = _t7[0];
			object? v_4 = _t7[1];
			Lx.SetIndex(keywordsTable, v_4, true);
		}
		// For checking the keywords to remove structs in the editor.
		Lx.SetIndex(EDITOR, "keywordsTableOriginal", Lx.First(Lx.Call(Lx.Index(Lx.G["table"], "Copy"), keywordsTable)));
		// Build lookup table for registers
		object? registersTable = Lx.Tbl(("EAX", true), ("EBX", true), ("ECX", true), ("EDX", true), ("ESI", true), ("EDI", true), ("ESP", true), ("EBP", true), ("CS", true), ("SS", true), ("DS", true), ("ES", true), ("GS", true), ("FS", true), ("KS", true), ("LS", true));
		{
			double _t8 = Lx.N(0.0), _t9 = Lx.N(31.0), _t10 = Lx.N(1.0);
			for ( ; _t10 > 0 ? _t8 <= _t9 : _t8 >= _t9; _t8 += _t10 )
			{
				object? reg = _t8;
				Lx.SetIndex(registersTable, Lx.Concat("R", reg), true);
			}
		}
		{
			double _t11 = Lx.N(0.0), _t12 = Lx.N(1023.0), _t13 = Lx.N(1.0);
			for ( ; _t13 > 0 ? _t11 <= _t12 : _t11 >= _t12; _t11 += _t13 )
			{
				object? port = _t11;
				Lx.SetIndex(registersTable, Lx.Concat("PORT", port), true);
			}
		}
		// Build lookup table for macros
		object? macroTable = Lx.Tbl(("PRAGMA", true), ("INCLUDE", true), ("#INCLUDE##", true), ("DEFINE", true), ("IFDEF", true), ("IFNDEF", true), ("ENDIF", true), ("ELSE", true), ("UNDEF", true));
		Lx.SetIndex(EDITOR, "CommentSelection", new LuaFn( __a =>
				{
					object? self_2 = Lx.Arg(__a, 0);
					object? removecomment = Lx.Arg(__a, 1);
					object? comment_char = "//";
					if ( Lx.Truthy(removecomment) )
					{
						// shift-TAB with a selection --
						object? tmp = Lx.First(Lx.Call(string_gsub, Lx.Concat("\n", Lx.First(Lx.CallM(self_2, "GetSelection"))), Lx.Concat("\n", comment_char), "\n"));
						// makes sure that the first line is outdented
						Lx.CallMA(self_2, "SetSelection", Lx.CallM(tmp, "sub", 2.0));
					}
					else
					{
						// plain TAB with a selection --
						Lx.CallM(self_2, "SetSelection", Lx.Concat(comment_char, Lx.First(Lx.CallM(Lx.First(Lx.CallM(self_2, "GetSelection")), "gsub", "\n", Lx.Concat("\n", comment_char)))));
					}
					return Lx.None;
				} ));
		Lx.SetIndex(EDITOR, "BlockCommentSelection", new LuaFn( __a =>
				{
					object? self_3 = Lx.Arg(__a, 0);
					object? removecomment_2 = Lx.Arg(__a, 1);
					var _t14 = Lx.CallMA(self_3, "MakeSelection", Lx.CallM(self_3, "Selection"));
					object? sel_start = Lx.At(_t14, 0);
					object? sel_caret = Lx.At(_t14, 1);
					object? str = Lx.First(Lx.CallM(self_3, "GetSelection"));
					if ( Lx.Truthy(removecomment_2) )
					{
						if ( (Lx.Truthy(Lx.First(Lx.CallM(str, "find", "^/%*"))) && Lx.Truthy(Lx.First(Lx.CallM(str, "find", "%*/$")))) )
						{
							Lx.CallMA(self_3, "SetSelection", Lx.CallM(str, "gsub", "^/%*(.+)%*/$", "%1"));
							Lx.SetIndex(sel_caret, 2.0, Lx.Sub(Lx.Index(sel_caret, 2.0), 2.0));
						}
					}
					else
					{
						Lx.CallM(self_3, "SetSelection", Lx.Concat("/*", Lx.Concat(str, "*/")));
						if ( Lx.Eq(Lx.Index(sel_caret, 1.0), Lx.Index(sel_start, 1.0)) )
						{
							Lx.SetIndex(sel_caret, 2.0, Lx.Add(Lx.Index(sel_caret, 2.0), 4.0));
						}
						else
						{
							Lx.SetIndex(sel_caret, 2.0, Lx.Add(Lx.Index(sel_caret, 2.0), 2.0));
						}
					}
					return new object?[] { Lx.Tbl((1.0, sel_start), (2.0, sel_caret)) };
					return Lx.None;
				} ));
		Lx.SetIndex(EDITOR, "ShowContextHelp", new LuaFn( __a =>
				{
					object? self_4 = Lx.Arg(__a, 0);
					object? word_3 = Lx.Arg(__a, 1);
					Lx.Call(Lx.Index(Lx.G["E2Helper"], "Show"));
					if ( Lx.Truthy(Lx.Index(Lx.G["E2Helper"], "Modes")) )
					{
						Lx.CallM(Lx.G["E2Helper"], "SetMode", "ZASM");
					}
					else
					{
						Lx.Call(Lx.Index(Lx.G["E2Helper"], "UseCPU"), Lx.Index(Lx.First(Lx.CallM(self_4, "GetParent")), "EditorType"));
					}
					Lx.Call(Lx.Index(Lx.G["E2Helper"], "Show"), word_3);
					return Lx.None;
				} ));
		Lx.SetIndex(EDITOR, "ResetTokenizer", new LuaFn( __a =>
				{
					object? self_5 = Lx.Arg(__a, 0);
					object? row = Lx.Arg(__a, 1);
					if ( Lx.Eq(row, Lx.Index(Lx.Index(self_5, "Scroll"), 1.0)) )
					{
						// As above, but for HL-ZASM: Check whether the line self.Scroll[1] starts within a block comment.
						Lx.SetIndex(self_5, "blockcomment", null);
						{
							double _t15 = Lx.N(1.0), _t16 = Lx.N(Lx.Sub(Lx.Index(Lx.Index(self_5, "Scroll"), 1.0), 1.0)), _t17 = Lx.N(1.0);
							for ( ; _t17 > 0 ? _t15 <= _t16 : _t15 >= _t16; _t15 += _t17 )
							{
								object? k_3 = _t15;
								object? row_2 = Lx.Index(Lx.Index(self_5, "Rows"), k_3);
								foreach ( var _t18 in Lx.ForIn(Lx.Call(string_gmatch, row_2, "[/*][/*]"), 1) )
								{
									object? match = _t18[0];
									if ( Lx.Eq(match, "//") )
									{
										// single line comment start; skip remainder of line
										break;
									}
									else if ( Lx.Eq(match, "/*") )
									{
										Lx.SetIndex(self_5, "blockcomment", true);
									}
									else if ( Lx.Eq(match, "*/") )
									{
										Lx.SetIndex(self_5, "blockcomment", null);
									}
								}
							}
						}
					}
					return Lx.None;
				} ));
		Lx.SetIndex(EDITOR, "SyntaxColorLine", new LuaFn( __a =>
				{
					object? self_6 = Lx.Arg(__a, 0);
					object? row_3 = Lx.Arg(__a, 1);
					object? cols = new LuaT();
					Lx.CallM(self_6, "ResetTokenizer", row_3);
					Lx.CallM(self_6, "NextCharacter");
					if ( Lx.Truthy(Lx.Index(self_6, "blockcomment")) )
					{
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", ".-%*/"))) )
						{
							Lx.SetIndex(self_6, "blockcomment", null);
						}
						else
						{
							Lx.CallM(self_6, "NextPattern", ".*");
						}
						Lx.SetIndex(cols, Lx.Add(Lx.Len(cols), 1.0), Lx.Tbl((1.0, Lx.Index(self_6, "tokendata")), (2.0, Lx.Index(colors, "comment"))));
					}
					object? isGpu = Lx.Eq(Lx.Index(Lx.First(Lx.CallM(self_6, "GetParent")), "EditorType"), "GPU");
					// Remember the last token to prevent structs from being highlighted.
					object? previousToken = "";
					while ( Lx.Truthy(Lx.Index(self_6, "character")) )
					{
						object? tokenname = "";
						Lx.SetIndex(self_6, "tokendata", "");
						Lx.CallM(self_6, "NextPattern", " *");
						if ( !(Lx.Truthy(Lx.Index(self_6, "character"))) )
						{
							break;
						}
						if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", "^[a-zA-Z0-9_@.]+:"))) )
						{
							tokenname = "label";
						}
						else if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", "^[a-zA-Z0-9_@.]+"))) )
						{
							object? sstr = Lx.First(Lx.CallA(Lx.Index(Lx.G["string"], "upper"), Lx.Call(Lx.Index(Lx.G["WireLib"], "Trim"), Lx.Index(self_6, "tokendata"))));
							if ( Lx.Truthy(Lx.Index(opcodeTable, sstr)) )
							{
								tokenname = "opcode";
							}
							else if ( Lx.Truthy(Lx.Index(registersTable, sstr)) )
							{
								tokenname = "register";
							}
							else if ( (Lx.Truthy(Lx.Index(keywordsTable, sstr)) && !Lx.Eq(previousToken, "STRUCT")) ) // Default to number/normal if it's declaring a struct.
							{
								tokenname = "keyword";
							}
							else if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["tonumber"], Lx.Index(self_6, "tokendata")))) )
							{
								tokenname = "number";
							}
							else
							{
								tokenname = "normal";
							}
							previousToken = sstr;
						}
						else if ( (Lx.Eq(Lx.Index(self_6, "character"), "'") || Lx.Eq(Lx.Index(self_6, "character"), "\"")) )
						{
							tokenname = "string";
							object? delimiter = Lx.Index(self_6, "character");
							Lx.CallM(self_6, "NextCharacter");
							while ( !Lx.Eq(Lx.Index(self_6, "character"), delimiter) )
							{
								if ( !(Lx.Truthy(Lx.Index(self_6, "character"))) )
								{
									tokenname = "error";
									break;
								}
								if ( Lx.Eq(Lx.Index(self_6, "character"), "\\") )
								{
									Lx.CallM(self_6, "NextCharacter");
								}
								Lx.CallM(self_6, "NextCharacter");
							}
							Lx.CallM(self_6, "NextCharacter");
						}
						else if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", "^//.*$"))) )
						{
							tokenname = "comment";
						}
						else if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", "^/%*"))) ) // start of a multi-line comment
						{
							//addToken("comment", self.tokendata)
							Lx.SetIndex(self_6, "blockcomment", true);
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", ".-%*/"))) )
							{
								Lx.SetIndex(self_6, "blockcomment", null);
							}
							else
							{
								Lx.CallM(self_6, "NextPattern", ".*");
							}
							tokenname = "comment";
						}
						else if ( Lx.Eq(Lx.Index(self_6, "character"), "#") )
						{
							Lx.CallM(self_6, "NextCharacter");
							if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", "include +<"))) )
							{
								Lx.SetIndex(cols, Lx.Add(Lx.Len(cols), 1.0), Lx.Tbl((1.0, Lx.First(Lx.CallM(Lx.Index(self_6, "tokendata"), "sub", 1.0, Lx.Unm(2.0)))), (2.0, Lx.Index(colors, "pmacro"))));
								Lx.SetIndex(self_6, "tokendata", "<");
								if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", "^[a-zA-Z0-9_/\\]+%.txt>"))) )
								{
									tokenname = "filename";
								}
								else
								{
									Lx.CallM(self_6, "NextPattern", ".*$");
									tokenname = "normal";
								}
							}
							else if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", "include +\""))) )
							{
								Lx.SetIndex(cols, Lx.Add(Lx.Len(cols), 1.0), Lx.Tbl((1.0, Lx.First(Lx.CallM(Lx.Index(self_6, "tokendata"), "sub", 1.0, Lx.Unm(2.0)))), (2.0, Lx.Index(colors, "pmacro"))));
								Lx.SetIndex(self_6, "tokendata", "\"");
								if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", "^[a-zA-Z0-9_/\\]+%.txt\""))) )
								{
									tokenname = "filename";
								}
								else
								{
									Lx.CallM(self_6, "NextPattern", ".*$");
									tokenname = "normal";
								}
							}
							else if ( Lx.Truthy(Lx.First(Lx.CallM(self_6, "NextPattern", "^[a-zA-Z0-9_@.#]+"))) )
							{
								object? sstr_2 = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), Lx.First(Lx.CallA(Lx.Index(Lx.G["string"], "upper"), Lx.Call(Lx.Index(Lx.G["WireLib"], "Trim"), Lx.Index(self_6, "tokendata")))), 2.0));
								if ( Lx.Truthy(Lx.Index(macroTable, sstr_2)) )
								{
									Lx.CallM(self_6, "NextPattern", ".*$");
									tokenname = "pmacro";
								}
								else
								{
									tokenname = "memref";
								}
							}
							else
							{
								tokenname = "memref";
							}
						}
						else if ( (Lx.Eq(Lx.Index(self_6, "character"), "[") || Lx.Eq(Lx.Index(self_6, "character"), "]")) )
						{
							Lx.CallM(self_6, "NextCharacter");
							tokenname = "memref";
						}
						else
						{
							Lx.CallM(self_6, "NextCharacter");
							tokenname = "normal";
						}
						object? color = Lx.Index(colors, tokenname);
						if ( (Lx.Gt(Lx.Len(cols), 1.0) && Lx.Eq(color, Lx.Index(Lx.Index(cols, Lx.Len(cols)), 2.0))) )
						{
							Lx.SetIndex(Lx.Index(cols, Lx.Len(cols)), 1.0, Lx.Concat(Lx.Index(Lx.Index(cols, Lx.Len(cols)), 1.0), Lx.Index(self_6, "tokendata")));
						}
						else
						{
							Lx.SetIndex(cols, Lx.Add(Lx.Len(cols), 1.0), Lx.Tbl((1.0, Lx.Index(self_6, "tokendata")), (2.0, color)));
						}
					}
					return new object?[] { cols };
					return Lx.None;
				} ));
		Lx.SetIndex(EDITOR, "PopulateMenu", new LuaFn( __a =>
				{
					object? self_7 = Lx.Arg(__a, 0);
					object? menu = Lx.Arg(__a, 1);
					if ( !(Lx.Truthy(Lx.Index(self_7, "chosenfile"))) )
					{
						return Lx.None;
					}
					Lx.CallM(menu, "AddSpacer");
					object? caretPos = Lx.First(Lx.CallM(self_7, "CursorToCaret"));
					object? IsBreakpointSet = Lx.First(Lx.Call(Lx.Index(Lx.G["CPULib"], "GetDebugBreakpoint"), Lx.Index(self_7, "chosenfile"), caretPos));
					if ( !(Lx.Truthy(IsBreakpointSet)) )
					{
						Lx.CallM(menu, "AddOption", "Add Breakpoint", new LuaFn( __a =>
										{
											Lx.Call(Lx.Index(Lx.G["CPULib"], "SetDebugBreakpoint"), Lx.Index(self_7, "chosenfile"), caretPos, true);
											return Lx.None;
										} ));
					}
					else
					{
						//				menu:AddOption( "Add Conditional Breakpoint", function()
						//					Derma_StringRequestNoBlur( "Add Conditional Breakpoint", "456", "123",
						//					function( strTextOut )
						//						CPULib.SetDebugBreakpoint( caretPos, strTextOut )
						//					end )
						//				end)
						Lx.CallM(menu, "AddOption", "Remove Breakpoint", new LuaFn( __a =>
										{
											Lx.Call(Lx.Index(Lx.G["CPULib"], "SetDebugBreakpoint"), Lx.Index(self_7, "chosenfile"), caretPos);
											return Lx.None;
										} ));
					}
					Lx.CallM(menu, "AddOption", "Display line using IP", new LuaFn( __a =>
								{
									Lx.SetIndex(Lx.Index(Lx.G["CPULib"], "Debugger"), "PreferredTracker", "IP");
									Lx.SetIndex(Lx.Index(Lx.G["CPULib"], "Debugger"), "PreferredTrackerFriendlyName", "IP");
									return Lx.None;
								} ));
					Lx.CallM(menu, "AddOption", "Display line using CS:IP", new LuaFn( __a =>
								{
									Lx.SetIndex(Lx.Index(Lx.G["CPULib"], "Debugger"), "PreferredTracker", "CSIP");
									Lx.SetIndex(Lx.Index(Lx.G["CPULib"], "Debugger"), "PreferredTrackerFriendlyName", "CS:IP");
									return Lx.None;
								} ));
					Lx.CallM(menu, "AddOption", "Display line using PHYS IP", new LuaFn( __a =>
								{
									Lx.SetIndex(Lx.Index(Lx.G["CPULib"], "Debugger"), "PreferredTracker", "PHYSIP");
									Lx.SetIndex(Lx.Index(Lx.G["CPULib"], "Debugger"), "PreferredTrackerFriendlyName", "PHYS IP");
									return Lx.None;
								} ));
					if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.G["CPULib"], "Debugger"), "FollowTracker")) )
					{
						Lx.CallM(menu, "AddOption", "Don't follow the displayed line", new LuaFn( __a =>
										{
											Lx.SetIndex(Lx.Index(Lx.G["CPULib"], "Debugger"), "FollowTracker", false);
											return Lx.None;
										} ));
					}
					else
					{
						Lx.CallM(menu, "AddOption", "Follow the displayed line", new LuaFn( __a =>
										{
											Lx.SetIndex(Lx.Index(Lx.G["CPULib"], "Debugger"), "FollowTracker", true);
											return Lx.None;
										} ));
					}
					return Lx.None;
				} ));
		Lx.SetIndex(EDITOR, "Paint", new LuaFn( __a =>
				{
					object? self_8 = Lx.Arg(__a, 0);
					// Paint CPU debug hints
					if ( Lx.Truthy(Lx.Index(self_8, "CurrentVarValue")) )
					{
						object? pos = Lx.Index(Lx.Index(self_8, "CurrentVarValue"), 1.0);
						var _t19 = new object?[] { Lx.Mul(Lx.Add(Lx.Index(pos, 2.0), 2.0), Lx.Index(self_8, "FontWidth")), Lx.Mul(Lx.Sub(Lx.Sub(Lx.Index(pos, 1.0), 1.0), Lx.Index(Lx.Index(self_8, "Scroll"), 1.0)), Lx.Index(self_8, "FontHeight")) };
						object? x = Lx.At(_t19, 0);
						object? y = Lx.At(_t19, 1);
						object? txt = Lx.First(Lx.Call(Lx.Index(Lx.G["CPULib"], "GetDebugPopupText"), Lx.Index(Lx.Index(self_8, "CurrentVarValue"), 2.0)));
						if ( Lx.Truthy(txt) )
						{
							Lx.CallA(draw_WordBox, Lx.Cat(new object?[] { 2.0, x, y, txt, "E2SmallFont", Lx.First(Lx.Call(Lx.G["Color"], 0.0, 0.0, 0.0, 255.0)) }, Lx.Call(Lx.G["Color"], 255.0, 255.0, 255.0, 255.0)));
						}
					}
					if ( Lx.Truthy(Lx.Index(Lx.G["CPULib"], "DebuggerAttached")) )
					{
						object? debugWindowText = Lx.First(Lx.Call(Lx.Index(Lx.G["CPULib"], "GetDebugWindowText")));
						foreach ( var _t20 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], debugWindowText), 2) )
						{
							object? k_4 = _t20[0];
							object? v_5 = _t20[1];
							if ( !Lx.Eq(v_5, "") )
							{
								object? y_2 = Lx.Mod(k_4, 24.0);
								object? x_2 = Lx.Mul(15.0, Lx.Sub(Lx.Add(1.0, Lx.First(Lx.Call(math_floor, Lx.Div(Lx.Len(debugWindowText), 24.0)))), Lx.First(Lx.Call(math_floor, Lx.Div(k_4, 24.0)))));
								Lx.CallA(draw_WordBox, Lx.Cat(new object?[] { 2.0, Lx.Sub(Lx.First(Lx.CallM(self_8, "GetWide")), Lx.Mul(Lx.Index(self_8, "FontWidth"), x_2)), Lx.Mul(Lx.Index(self_8, "FontHeight"), Lx.Add(Lx.Unm(1.0), y_2)), v_5, "E2SmallFont", Lx.First(Lx.Call(Lx.G["Color"], 0.0, 0.0, 0.0, 255.0)) }, Lx.Call(Lx.G["Color"], 255.0, 255.0, 255.0, 255.0)));
							}
						}
					}
					return Lx.None;
				} ));
		Lx.SetIndex(Lx.Index(Lx.G["WireTextEditor"], "Modes"), "ZCPU", EDITOR);
		Lx.SetIndex(Lx.Index(Lx.G["WireTextEditor"], "Modes"), "ZGPU", EDITOR);
		object? ZSPU = Lx.Tbl(("UseSoundBrowser", true));
		// Proxy everything else from the ZCPU editor.
		object? ZSPU_Meta = Lx.Tbl(("__index", new LuaFn( __a =>
				{
					object? self_9 = Lx.Arg(__a, 0);
					object? key = Lx.Arg(__a, 1);
					return new object?[] { Lx.Index(EDITOR, key) };
					return Lx.None;
				} )));
		Lx.Call(Lx.G["setmetatable"], ZSPU, ZSPU_Meta);
		Lx.SetIndex(Lx.Index(Lx.G["WireTextEditor"], "Modes"), "ZSPU", ZSPU);
	}
}
