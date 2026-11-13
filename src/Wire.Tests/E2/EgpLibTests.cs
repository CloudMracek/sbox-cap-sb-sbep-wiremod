using System.Collections.Generic;
using Wire.E2;
using Wire.Egp;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>core/egpfunctions.lua and core/egpobjects.lua. W is a gmod_wire_egp screen owned by Bob (the chip's owner); the result is S.</summary>
public class EgpLibTests
{
	const string Box = "W:egpBox(1, vec2(10, 20), vec2(30, 40)) ";
	const string Two = "W:egpBox(1, vec2(10, 20), vec2(30, 40)) W:egpBox(2, vec2(1, 2), vec2(3, 4)) ";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "void wirelink:egpSaveFrame( string index )", Box + """W:egpSaveFrame("a") W:egpClear() W:egpLoadFrame("a") S = "" + W:egpNumObjects()""", "1" },
		{ "void wirelink:egpSaveFrame( index )", Box + """W:egpSaveFrame(5) W:egpClear() W:egpLoadFrame(5) S = "" + W:egpNumObjects()""", "1" },
		{ "void wirelink:egpLoadFrame( string index )", Box + """W:egpSaveFrame("a") W:egpClear() S = "" + W:egpNumObjects() W:egpLoadFrame("a") S += W:egpNumObjects()""", "01" },
		{ "void wirelink:egpLoadFrame( number index )", Box + """W:egpSaveFrame(2) W:egpClear() W:egpLoadFrame(2) S = "" + W:egpHasObject(1)""", "1" },
		{ "void wirelink:egpOrder(number index, number order)", """#if (Q == 1) { """ + Two + """W:egpOrder(1, 2) } else { S = "" + W:egpOrder(1) + W:egpOrder(2) }""", "21" },
		{ "number wirelink:egpOrder( number index )", Two + """S = "" + W:egpOrder(1) + W:egpOrder(2) + W:egpOrder(9)""", "12-1" },
		{ "void wirelink:egpOrderAbove(number index, number abovethis)", """#if (Q == 1) { """ + Two + """W:egpOrderAbove(1, 2) } else { S = "" + W:egpOrder(1) + W:egpOrder(2) }""", "21" },
		{ "void wirelink:egpOrderBelow( number index, number belowthis )", """#if (Q == 1) { """ + Two + """W:egpBox(3, vec2(1, 1), vec2(1, 1)) W:egpOrderBelow(3, 2) } else { S = "" + W:egpOrder(3) }""", "1" },
		{ "egpobject wirelink:egpBox( number index, vector2 pos, vector2 size )", Box + """S = W:egpObjectType(1) + W:egpPos(1):x() + W:egpSize(1):y()""", "Box1040" },
		{ "egpobject wirelink:egpBoxOutline( number index, vector2 pos, vector2 size )", """W:egpBoxOutline(1, vec2(1, 2), vec2(3, 4)) S = W:egpObjectType(1)""", "BoxOutline" },
		{ "egpobject wirelink:egpRoundedBox( number index, vector2 pos, vector2 size )", """W:egpRoundedBox(1, vec2(1, 2), vec2(3, 4)) S = W:egpObjectType(1)""", "RoundedBox" },
		{ "void wirelink:egpRadius( number index, number radius )", """W:egpRoundedBox(1, vec2(1, 2), vec2(3, 4)) W:egpRadius(1, 7) S = "" + W:egpRadius(1)""", "7" },
		{ "egpobject wirelink:egpRoundedBoxOutline( number index, vector2 pos, vector2 size )", """W:egpRoundedBoxOutline(1, vec2(1, 2), vec2(3, 4)) S = W:egpObjectType(1)""", "RoundedBoxOutline" },
		{ "egpobject wirelink:egpText( number index, string text, vector2 pos )", """local O = W:egpText(1, "hi", vec2(5, 6)) S = O["text", string] + W:egpPos(1):y()""", "hi6" },
		{ "egpobject wirelink:egpTextLayout( number index, string text, vector2 pos, vector2 size )", """local O = W:egpTextLayout(1, "hi", vec2(5, 6), vec2(7, 8)) S = O["text", string] + W:egpSize(1):x()""", "hi7" },
		{ "void wirelink:egpSetText( number index, string text )", """local O = W:egpText(1, "hi", vec2(5, 6)) W:egpSetText(1, "yo") S = O["text", string]""", "yo" },
		{ "void wirelink:egpAlign( number index, number halign )", """local O = W:egpText(1, "hi", vec2(5, 6)) W:egpAlign(1, 2) S = "" + O["halign", number]""", "2" },
		{ "void wirelink:egpAlign( number index, number halign, number valign )", """local O = W:egpText(1, "hi", vec2(5, 6)) W:egpAlign(1, 1, 9) S = "" + O["halign", number] + O["valign", number]""", "12" },
		{ "void wirelink:egpFiltering( number index, number filtering )", Box + """W:egpFiltering(1, 9) S = "ok" """, "ok" },
		{ "void wirelink:egpGlobalFiltering( number filtering )", Box + """W:egpGlobalFiltering(2) S = "ok" """, "ok" },
		{ "void wirelink:egpFont( number index, string font )", """local O = W:egpText(1, "hi", vec2(5, 6)) W:egpFont(1, "Arial") S = O["font", string]""", "Arial" },
		{ "void wirelink:egpFont( number index, string font, number size )", """local O = W:egpText(1, "hi", vec2(5, 6)) W:egpFont(1, "Arial", 33) S = O["font", string] + O["size", number]""", "Arial33" },
		{ "egpobject wirelink:egpPoly( number index, ...args )", """W:egpPoly(1, vec2(0, 0), vec2(10, 0), vec2(0, 10)) S = W:egpObjectType(1) + W:egpVertices(1):count()""", "Poly3" },
		{ "egpobject wirelink:egpPoly( number index, array args )", """W:egpPoly(1, array(vec2(0, 0), vec2(10, 0), vec2(0, 10), vec2(5, 5))) S = "" + W:egpVertices(1):count()""", "4" },
		{ "egpobject wirelink:egpPolyOutline( number index, ...args )", """W:egpPolyOutline(1, vec2(0, 0), vec2(10, 0), vec2(0, 10)) S = W:egpObjectType(1)""", "PolyOutline" },
		{ "egpobject wirelink:egpPolyOutline( number index, array args )", """W:egpPolyOutline(1, array(vec2(0, 0), vec2(10, 0), vec2(0, 10))) S = W:egpObjectType(1)""", "PolyOutline" },
		{ "void wirelink:egpAddVertices( number index, array args )", """W:egpPoly(1, vec2(0, 0), vec2(10, 0), vec2(0, 10)) W:egpAddVertices(1, array(vec2(1, 1), vec2(2, 2), vec2(3, 3), vec2(4, 4))) S = "" + W:egpVertices(1):count()""", "4" },
		{ "egpobject wirelink:egpLineStrip( number index, ...args )", """W:egpLineStrip(1, vec2(0, 0), vec2(10, 0)) S = W:egpObjectType(1) + W:egpVertices(1):count()""", "LineStrip2" },
		{ "egpobject wirelink:egpLineStrip( number index, array args )", """W:egpLineStrip(1, array(vec2(0, 0), vec2(10, 0), vec2(5, 5))) S = "" + W:egpVertices(1):count()""", "3" },
		{ "egpobject wirelink:egpLine( number index, vector2 pos1, vector2 pos2 )", """W:egpLine(1, vec2(1, 2), vec2(3, 4)) S = W:egpObjectType(1) + W:egpVertices(1):count()""", "Line2" },
		{ "egpobject wirelink:egpCircle( number index, vector2 pos, vector2 size )", """W:egpCircle(1, vec2(1, 2), vec2(3, 4)) S = W:egpObjectType(1)""", "Circle" },
		{ "egpobject wirelink:egpCircleOutline( number index, vector2 pos, vector2 size )", """W:egpCircleOutline(1, vec2(1, 2), vec2(3, 4)) S = W:egpObjectType(1)""", "CircleOutline" },
		{ "egpobject wirelink:egpTriangle( number index, vector2 v1, vector2 v2, vector2 v3 )", """W:egpTriangle(1, vec2(0, 0), vec2(5, 0), vec2(0, 5)) S = W:egpObjectType(1) + W:egpVertices(1):count()""", "Poly3" },
		{ "egpobject wirelink:egpTriangleOutline( number index, vector2 v1, vector2 v2, vector2 v3 )", """W:egpTriangleOutline(1, vec2(0, 0), vec2(5, 0), vec2(0, 5)) S = W:egpObjectType(1)""", "PolyOutline" },
		{ "egpobject wirelink:egpWedge( number index, vector2 pos, vector2 size )", """W:egpWedge(1, vec2(1, 2), vec2(3, 4)) S = W:egpObjectType(1)""", "Wedge" },
		{ "egpobject wirelink:egpWedgeOutline( number index, vector2 pos, vector2 size )", """W:egpWedgeOutline(1, vec2(1, 2), vec2(3, 4)) S = W:egpObjectType(1)""", "WedgeOutline" },
		{ "egpobject wirelink:egp3DTracker( number index, vector pos )", """W:egp3DTracker(1, vec(1, 2, 3)) S = W:egpObjectType(1)""", "3DTracker" },
		{ "egpobject wirelink:egp3DTracker( number index, vector pos, number directionality )", """W:egp3DTracker(1, vec(1, 2, 3), -5) S = W:egpObjectType(1)""", "3DTracker" },
		{ "void wirelink:egpPos( number index, vector pos )", """W:egp3DTracker(1, vec(1, 2, 3)) W:egpPos(1, vec(4, 5, 6)) S = "ok" """, "ok" },
		{ "void wirelink:egpSize( number index, vector2 size )", Box + """W:egpSize(1, vec2(7, 8)) S = "" + W:egpSize(1):x() + W:egpSize(1):y()""", "78" },
		{ "void wirelink:egpSize( number index, number size )", """W:egpText(1, "hi", vec2(5, 6)) W:egpSize(1, 40) S = "" + W:egpSizeNum(1)""", "40" },
		{ "void wirelink:egpPos( number index, vector2 pos )", Box + """W:egpPos(1, vec2(7, 8)) S = "" + W:egpPos(1):x() + W:egpPos(1):y()""", "78" },
		{ "void wirelink:egpAngle( number index, number angle )", Box + """W:egpAngle(1, 45) S = "" + W:egpAngle(1)""", "45" },
		{ "void wirelink:egpAngle( number index, vector2 worldpos, vector2 axispos, number angle )", Box + """W:egpAngle(1, vec2(100, 100), vec2(10, 0), 90) S = "" + (W:egpPos(1):x() != 10)""", "1" },
		{ "void wirelink:egpColor( number index, vector4 color )", Box + """W:egpColor(1, vec4(1, 2, 3, 4)) S = "" + W:egpColor4(1):x() + W:egpColor4(1):w()""", "14" },
		{ "void wirelink:egpColor( number index, vector color )", Box + """W:egpColor(1, vec(5, 6, 7)) S = "" + W:egpColor(1):y()""", "6" },
		{ "void wirelink:egpColor( number index, r,g,b,a )", Box + """W:egpColor(1, 9, 8, 7, 6) S = "" + W:egpColor4(1):x() + W:egpAlpha(1)""", "96" },
		{ "void wirelink:egpAlpha( number index, number a )", Box + """W:egpAlpha(1, 77) S = "" + W:egpAlpha(1)""", "77" },
		{ "void wirelink:egpMaterial( number index, string material )", Box + """W:egpMaterial(1, "vgui/white") S = W:egpMaterial(1)""", "vgui/white" },
		{ "void wirelink:egpMaterialFromScreen( number index, entity gpu )", Box + """W:egpMaterialFromScreen(1, entity()) S = W:egpMaterial(1):left(6)""", "Entity" },
		{ "void wirelink:egpFidelity( number index, number fidelity )", """W:egpCircle(1, vec2(1, 2), vec2(3, 4)) W:egpFidelity(1, 1) S = "" + W:egpFidelity(1)""", "3" },
		{ "number wirelink:egpFidelity( number index )", """W:egpCircle(1, vec2(1, 2), vec2(3, 4)) W:egpFidelity(1, 20) S = "" + W:egpFidelity(1) + W:egpFidelity(9)""", "20-1" },
		{ "void wirelink:egpParent( number index, number parentindex )", Two + """W:egpParent(2, 1) S = "" + W:egpParent(2)""", "1" },
		{ "void wirelink:egpParent( number index, entity parent )", """W:egp3DTracker(1, vec(1, 2, 3)) W:egpParent(1, entity()) S = "" + W:egpTrackerParent(1):isValid()""", "1" },
		{ "entity wirelink:egpTrackerParent(number index)", """W:egp3DTracker(1, vec(1, 2, 3)) S = "" + W:egpTrackerParent(1):isValid()""", "0" },
		{ "void wirelink:egpParentToCursor( number index )", Two + """W:egpParentToCursor(2) S = "" + W:egpParent(2)""", "-1" },
		{ "void wirelink:egpUnParent( number index )", Two + """W:egpParent(2, 1) W:egpUnParent(2) S = "" + (W:egpParent(2) == 1)""", "0" },
		{ "number wirelink:egpParent( number index )", Two + """S = "" + W:egpParent(2)""", "0" },
		{ "void wirelink:egpClear()", Two + """W:egpClear() S = "" + W:egpNumObjects()""", "0" },
		{ "void wirelink:egpRemove( number index )", Two + """W:egpRemove(1) S = "" + W:egpNumObjects() + W:egpHasObject(1)""", "10" },
		{ "vector2 wirelink:egpPos( number index )", Box + """S = "" + W:egpPos(1):x() + W:egpPos(9):x()""", "10-1" },
		{ "vector wirelink:egpGlobalPos( number index )", Box + """S = "" + W:egpGlobalPos(1):x() + W:egpGlobalPos(9):x()""", "100" },
		{ "array wirelink:egpGlobalVertices( number index )", """W:egpPoly(1, vec2(0, 0), vec2(10, 0), vec2(0, 10)) S = "" + W:egpGlobalVertices(1):count() + W:egpGlobalVertices(9):count()""", "33" },
		{ "vector2 wirelink:egpSize( number index )", Box + """S = "" + W:egpSize(1):x() + W:egpSize(9):x()""", "30-1" },
		{ "number wirelink:egpSizeNum( number index )", """W:egpText(1, "hi", vec2(5, 6)) S = "" + (W:egpSizeNum(1) > 0) + W:egpSizeNum(9)""", "1-1" },
		{ "vector4 wirelink:egpColor4( number index )", Box + """S = "" + W:egpColor4(9):x()""", "-1" },
		{ "vector wirelink:egpColor( number index )", Box + """S = "" + W:egpColor(9):x()""", "-1" },
		{ "number wirelink:egpAlpha( number index )", Box + """S = "" + W:egpAlpha(9)""", "-1" },
		{ "number wirelink:egpAngle( number index )", Box + """S = "" + W:egpAngle(1) + W:egpAngle(9)""", "0-1" },
		{ "string wirelink:egpMaterial( number index )", Box + """S = "[" + W:egpMaterial(9) + "]" """, "[]" },
		{ "number wirelink:egpRadius( number index )", Box + """S = "" + W:egpRadius(1)""", "-1" },
		{ "array wirelink:egpVertices( number index )", """W:egpLine(1, vec2(1, 2), vec2(3, 4)) local V = W:egpVertices(1) S = "" + V:vector2(2):x()""", "3" },
		{ "array wirelink:egpObjectIndexes()", Two + """S = "" + W:egpObjectIndexes():count()""", "2" },
		{ "array wirelink:egpObjectTypes()", Two + """W:egpCircle(5, vec2(1, 2), vec2(3, 4)) S = W:egpObjectTypes():string(5) + W:egpObjectTypes():string(1)""", "CircleBox" },
		{ "string wirelink:egpObjectType(number index)", Box + """S = W:egpObjectType(1) + "|" + W:egpObjectType(9)""", "Box|" },
		{ "egpobject wirelink:egpCopy( index, fromindex )", Box + """local C = W:egpCopy(2, 1) S = C:getObjectType() + W:egpNumObjects()""", "Box2" },
		{ "vector2 wirelink:egpCursor( entity ply )", """S = "" + W:egpCursor(owner()):x()""", "-1" },
		{ "vector2 egpScrSize( entity ply )", """S = "" + egpScrSize(owner()):x()""", "-1" },
		{ "number egpScrW( entity ply )", """S = "" + egpScrW(owner())""", "-1" },
		{ "number egpScrH( entity ply )", """S = "" + egpScrH(owner())""", "-1" },
		{ "number wirelink:egpHasObject( index )", Box + """S = "" + W:egpHasObject(1) + W:egpHasObject(2)""", "10" },
		{ "number wirelink:egpObjectContainsPoint(number index, vector2 point)", Box + """S = "" + W:egpObjectContainsPoint(1, vec2(20, 30)) + W:egpObjectContainsPoint(1, vec2(500, 500))""", "10" },
		{ "void wirelink:egpScale( vector2 xScale, vector2 yScale )", """#if (Q == 1) { """ + """W:egpScale(vec2(0, 100), vec2(0, 100)) W:egpBox(1, vec2(1, 1), vec2(1, 1)) } else { S = "" + W:egpSize():x() }""", "100" },
		{ "void wirelink:egpResolution( vector2 topleft, vector2 bottomright )", """#if (Q == 1) { """ + """W:egpResolution(vec2(0, 0), vec2(1024, 1024)) W:egpBox(1, vec2(1, 1), vec2(1, 1)) } else { S = "" + W:egpOrigin():x() }""", "512" },
		{ "vector2 wirelink:egpOrigin()", """#if (Q == 1) { """ + """W:egpResolution(vec2(0, 0), vec2(100, 200)) W:egpBox(1, vec2(1, 1), vec2(1, 1)) } else { S = "" + W:egpOrigin():x() + W:egpOrigin():y() }""", "50100" },
		{ "vector2 wirelink:egpSize()", """#if (Q == 1) { """ + """W:egpResolution(vec2(0, 0), vec2(100, 200)) W:egpBox(1, vec2(1, 1), vec2(1, 1)) } else { S = "" + W:egpSize():y() }""", "200" },
		{ "void wirelink:egpDrawTopLeft( number onoff )", Box + """W:egpDrawTopLeft(1) S = "ok" """, "ok" },
		{ "vector wirelink:egpToWorld( vector2 pos )", """S = "" + W:egpToWorld(vec2(1, 1)):x()""", "0" },
		{ "void wirelink:egpHudToggle()", """W:egpHudToggle() S = "ok" """, "ok" },
		{ "void wirelink:egpHudEnable(enable)", """W:egpHudEnable(1) S = "ok" """, "ok" },
		{ "array wirelink:egpConnectedUsers()", """S = "" + W:egpConnectedUsers():count()""", "0" },
		{ "number wirelink:egpNumObjects()", Two + """S = "" + W:egpNumObjects()""", "2" },
		{ "number egpMaxObjects()", """S = "" + egpMaxObjects()""", "300" },
		{ "number egpMaxUmsgPerSecond()", """S = "" + egpMaxUmsgPerSecond()""", "10000" },
		{ "number egpBytesLeft()", """S = "" + (egpBytesLeft() > 0)""", "1" },
		{ "number egpCanSendUmsg()", """S = "" + egpCanSendUmsg()""", "1" },
		{ "number egpClearQueue()", Box + """S = "" + egpClearQueue() + egpQueue()""", "10" },
		{ "number egpQueue()", """S = "" + (egpQueue() >= 0)""", "1" },
		{ "void wirelink:egpRunOnQueue( yesno )", """W:egpRunOnQueue(1) W:egpRunOnQueue(0) S = "ok" """, "ok" },
		{ "number egpQueueClk()", """S = "" + egpQueueClk()""", "0" },
		{ "number egpQueueClk( wirelink screen )", """S = "" + egpQueueClk(W)""", "0" },
		{ "number egpQueueClk( entity screen )", """S = "" + egpQueueClk(W:entity())""", "0" },
		{ "entity egpQueueScreen()", """S = "" + egpQueueScreen():isValid()""", "0" },
		{ "wirelink egpQueueScreenWirelink()", """if (egpQueueScreenWirelink()) { S = "y" } else { S = "n" }""", "n" },
		{ "entity egpQueuePlayer()", """S = "" + egpQueuePlayer():isValid()""", "0" },
		{ "number egpQueueClkPly( entity ply )", """S = "" + egpQueueClkPly(owner())""", "0" },
	};

	public static readonly TheoryData<string, string, string> ObjCases = new()
	{
		{ "number operator_is(egpobject egpo)", """local O = W:egpBox(1, vec2(1, 2), vec2(3, 4)) if (O) { S = "y" } if (noegpobject()) { S += "y" } else { S += "n" }""", "yn" },
		{ "number operator==(egpobject lhs, egpobject rhs)", """local O = W:egpBox(1, vec2(1, 2), vec2(3, 4)) S = "" + (O == W:egpobject(1)) + (O == noegpobject())""", "10" },
		{ "egpobject egpobject:modify(table arguments)", Box + """local O = W:egpobject(1) O:modify(table("x" = 77, "bogus" = 1, "y" = "str")) S = "" + O["x", number] + O["y", number]""", "7720" },
		{ "void egpobject:setOrder(order)", """#if (Q == 1) { """ + Two + """W:egpobject(1):setOrder(2) } else { S = "" + W:egpobject(1):getOrder() }""", "2" },
		{ "number egpobject:getOrder()", Two + """S = "" + W:egpobject(2):getOrder()""", "2" },
		{ "void egpobject:setOrderAbove(egpobject abovethis)", """#if (Q == 1) { """ + Two + """W:egpobject(1):setOrderAbove(W:egpobject(2)) } else { S = "" + W:egpobject(1):getOrder() }""", "2" },
		{ "void egpobject:setOrderBelow(egpobject belowthis)", """#if (Q == 1) { """ + Two + """W:egpBox(3, vec2(1, 1), vec2(1, 1)) W:egpobject(3):setOrderBelow(W:egpobject(2)) } else { S = "" + W:egpOrder(3) }""", "1" },
		{ "void egpobject:setText(string text)", """local O = W:egpText(1, "hi", vec2(5, 6)) O:setText("yo") S = O["text", string]""", "yo" },
		{ "void egpobject:setText(string text, string font, number size)", """local O = W:egpText(1, "hi", vec2(5, 6)) O:setText("yo", "Arial", 30) S = O["text", string] + O["font", string] + O["size", number]""", "yoArial30" },
		{ "void egpobject:setAlign(number halign)", """local O = W:egpText(1, "hi", vec2(5, 6)) O:setAlign(2) S = "" + O["halign", number]""", "2" },
		{ "void egpobject:setAlign(number halign, number valign)", """local O = W:egpText(1, "hi", vec2(5, 6)) O:setAlign(0, 1) S = "" + O["halign", number] + O["valign", number]""", "01" },
		{ "void egpobject:setFiltering(number filtering)", Box + """W:egpobject(1):setFiltering(2) S = "ok" """, "ok" },
		{ "void egpobject:setFont(string font)", """local O = W:egpText(1, "hi", vec2(5, 6)) O:setFont("Arial") S = O["font", string]""", "Arial" },
		{ "void egpobject:setFont(string font, number size)", """local O = W:egpText(1, "hi", vec2(5, 6)) O:setFont("Arial", 25) S = O["font", string] + O["size", number]""", "Arial25" },
		{ "void egpobject:setPos(vector pos)", """local O = W:egp3DTracker(1, vec(1, 2, 3)) O:setPos(vec(4, 5, 6)) S = "ok" """, "ok" },
		{ "void egpobject:setSize(vector2 size)", Box + """local O = W:egpobject(1) O:setSize(vec2(7, 8)) S = "" + O:getSize():x() + O:getSize():y()""", "78" },
		{ "void egpobject:setSize(width, height)", Box + """local O = W:egpobject(1) O:setSize(5, 6) S = "" + O:getSize():x() + O:getSize():y()""", "56" },
		{ "void egpobject:setSize(number size)", """local O = W:egpText(1, "hi", vec2(5, 6)) O:setSize(44) S = "" + O:getSizeNum()""", "44" },
		{ "void egpobject:setPos(vector2 pos)", Box + """local O = W:egpobject(1) O:setPos(vec2(7, 8)) S = "" + O:getPos():x() + O:getPos():y()""", "78" },
		{ "void egpobject:setPos(x, y)", Box + """local O = W:egpobject(1) O:setPos(3, 4) S = "" + O:getPos():x() + O:getPos():y()""", "34" },
		{ "void egpobject:setPos(x, y, x2, y2)", """local O = W:egpLine(1, vec2(1, 2), vec2(3, 4)) O:setPos(5, 6, 7, 8) S = "" + O:getVertices():vector2(1):x() + O:getVertices():vector2(2):y()""", "58" },
		{ "void egpobject:setAngle(number angle)", Box + """local O = W:egpobject(1) O:setAngle(30) S = "" + O:getAngle()""", "30" },
		{ "void egpobject:setPos(x, y, angle)", Box + """local O = W:egpobject(1) O:setPos(3, 4, 50) S = "" + O:getPosAng():x() + O:getPosAng():z()""", "350" },
		{ "void egpobject:rotateAroundAxis(vector2 worldpos, vector2 axispos, number angle)", Box + """local O = W:egpobject(1) O:rotateAroundAxis(vec2(100, 100), vec2(10, 0), 90) S = "" + (O:getPos():x() != 10)""", "1" },
		{ "void egpobject:setVertices(array verts)", """local O = W:egpPoly(1, vec2(0, 0), vec2(10, 0), vec2(0, 10)) O:setVertices(array(vec2(1, 1), vec2(2, 2), vec2(3, 3), vec2(4, 4))) S = "" + O:getVertices():count()""", "4" },
		{ "void egpobject:setVertices(...args)", """local O = W:egpPoly(1, vec2(0, 0), vec2(10, 0), vec2(0, 10)) O:setVertices(vec2(1, 1), vec2(2, 2), vec2(3, 3), vec2(4, 4), vec2(5, 5)) S = "" + O:getVertices():count()""", "5" },
		{ "void egpobject:setColor(vector4 color)", Box + """local O = W:egpobject(1) O:setColor(vec4(1, 2, 3, 4)) S = "" + O:getColor4():x() + O:getColor4():w()""", "14" },
		{ "void egpobject:setColor(vector color)", Box + """local O = W:egpobject(1) O:setColor(vec(5, 6, 7)) S = "" + O:getColor():y()""", "6" },
		{ "void egpobject:setColor(r, g, b, a)", Box + """local O = W:egpobject(1) O:setColor(9, 8, 7, 6) S = "" + O:getColor4():x() + O:getAlpha()""", "96" },
		{ "void egpobject:setAlpha(number a)", Box + """local O = W:egpobject(1) O:setAlpha(99) S = "" + O:getAlpha()""", "99" },
		{ "void egpobject:setMaterial(string material)", Box + """local O = W:egpobject(1) O:setMaterial("vgui/white") S = O:getMaterial()""", "vgui/white" },
		{ "void egpobject:setMaterialFromScreen(entity gpu)", Box + """local O = W:egpobject(1) O:setMaterialFromScreen(entity()) S = O:getMaterial():left(6)""", "Entity" },
		{ "void egpobject:setFidelity(number fidelity)", """local O = W:egpCircle(1, vec2(1, 2), vec2(3, 4)) O:setFidelity(500) S = "" + O:getFidelity()""", "180" },
		{ "number egpobject:getFidelity()", Box + """S = "" + W:egpobject(1):getFidelity()""", "-1" },
		{ "void egpobject:parentTo(egpobject parent)", Two + """W:egpobject(2):parentTo(W:egpobject(1)) S = "" + W:egpobject(2):parentIndex()""", "1" },
		{ "void egpobject:parentTo(number parentindex)", Two + """W:egpobject(2):parentTo(1) S = "" + W:egpobject(2):parentIndex()""", "1" },
		{ "void wirelink:egpParent(egpobject child, egpobject parent)", Two + """W:egpParent(W:egpobject(2), W:egpobject(1)) S = "" + W:egpobject(2):parentIndex()""", "1" },
		{ "void egpobject:trackerParent(entity parent)", """local O = W:egp3DTracker(1, vec(1, 2, 3)) O:trackerParent(entity()) S = "" + O:trackerParent():isValid()""", "1" },
		{ "entity egpobject:trackerParent()", """local O = W:egp3DTracker(1, vec(1, 2, 3)) S = "" + O:trackerParent():isValid()""", "0" },
		{ "void egpobject:parentToCursor()", Two + """W:egpobject(2):parentToCursor() S = "" + W:egpobject(2):parentIndex()""", "-1" },
		{ "void egpobject:unparent()", Two + """local O = W:egpobject(2) O:parentTo(1) O:unparent() S = "" + (O:parentIndex() == 1)""", "0" },
		{ "number egpobject:parentIndex()", Two + """S = "" + W:egpobject(2):parentIndex()""", "0" },
		{ "egpobject egpobject:parent()", Two + """W:egpobject(2):parentTo(1) S = "" + (W:egpobject(2):parent() == W:egpobject(1))""", "1" },
		{ "void wirelink:egpRemove(egpobject obj)", Two + """W:egpRemove(W:egpobject(1)) S = "" + W:egpNumObjects()""", "1" },
		{ "void egpobject:remove()", Two + """local O = W:egpobject(1) O:remove() S = "" + W:egpNumObjects() + (O ? 1 : 0)""", "10" },
		{ "void egpobject:draw()", Two + """local O = W:egpobject(1) O:hide() O:draw() S = "" + W:egpNumObjects()""", "2" },
		{ "void egpobject:hide()", Two + """local O = W:egpobject(1) O:hide() S = "" + W:egpNumObjects()""", "1" },
		{ "number egpobject:isVisible()", Box + """local O = W:egpobject(1) S = "" + O:isVisible() O:hide() S += O:isVisible()""", "10" },
		{ "vector egpobject:globalPos()", Box + """S = "" + W:egpobject(1):globalPos():x()""", "10" },
		{ "array egpobject:globalVertices()", """S = "" + W:egpPoly(1, vec2(0, 0), vec2(10, 0), vec2(0, 10)):globalVertices():count()""", "3" },
		{ "number wirelink:egpHasObject(egpobject object)", Box + """S = "" + W:egpHasObject(W:egpobject(1)) + W:egpHasObject(noegpobject())""", "10" },
		{ "vector2 egpobject:getPos()", Box + """S = "" + W:egpobject(1):getPos():y()""", "20" },
		{ "vector egpobject:getPosAng()", Box + """S = "" + W:egpobject(1):getPosAng():x()""", "10" },
		{ "vector2 egpobject:getSize()", Box + """S = "" + W:egpobject(1):getSize():x()""", "30" },
		{ "number egpobject:getSizeNum()", """S = "" + (W:egpText(1, "a", vec2(1, 1)):getSizeNum() > 0)""", "1" },
		{ "vector4 egpobject:getColor4()", Box + """W:egpColor(1, 1, 2, 3, 4) S = "" + W:egpobject(1):getColor4():z()""", "3" },
		{ "vector egpobject:getColor()", Box + """W:egpColor(1, 1, 2, 3, 4) S = "" + W:egpobject(1):getColor():z()""", "3" },
		{ "number egpobject:getAlpha()", Box + """W:egpAlpha(1, 5) S = "" + W:egpobject(1):getAlpha()""", "5" },
		{ "number egpobject:getAngle()", Box + """W:egpAngle(1, 15) S = "" + W:egpobject(1):getAngle()""", "15" },
		{ "string egpobject:getMaterial()", Box + """S = W:egpobject(1):getMaterial()""", "" },
		{ "number egpobject:getRadius()", """W:egpRoundedBox(1, vec2(1, 2), vec2(3, 4)) W:egpRadius(1, 9) S = "" + W:egpobject(1):getRadius()""", "9" },
		{ "array egpobject:getVertices()", """S = "" + W:egpLine(1, vec2(1, 2), vec2(3, 4)):getVertices():count()""", "2" },
		{ "string egpobject:getObjectType()", Box + """S = W:egpobject(1):getObjectType() + noegpobject():getObjectType()""", "BoxUnknown" },
		{ "egpobject wirelink:egpCopy(number index, egpobject from)", Box + """local C = W:egpCopy(2, W:egpobject(1)) S = C:getObjectType() + W:egpNumObjects()""", "Box2" },
		{ "void egpobject:copyFrom(egpobject from)", Two + """W:egpCircle(3, vec2(1, 2), vec2(3, 4)) W:egpobject(1):copyFrom(W:egpobject(3)) S = W:egpObjectType(1)""", "Circle" },
		{ "number egpobject:containsPoint(vector2 point)", Box + """S = "" + W:egpobject(1):containsPoint(vec2(20, 30)) + W:egpobject(1):containsPoint(vec2(500, 500))""", "10" },
		{ "egpobject wirelink:egpobject(number index)", Box + """S = "" + (W:egpobject(1) != noegpobject()) + (W:egpobject(9) == noegpobject())""", "11" },
		{ "egpobject noegpobject()", """S = "" + (noegpobject() ? 1 : 0)""", "0" },
		{ "string toString(egpobject egpo)", Box + """S = toString(W:egpobject(1)) + toString(noegpobject())""", "[EGPObject] Box[EGPObject] NULL" },
		{ "string egpobject:toString() = e2function string toString(egpobject egpo)", Box + """S = W:egpobject(1):toString()""", "[EGPObject] Box" },
		{ "egpobject wirelink:egpBox(number index, table args)", """local O = W:egpBox(1, table("x" = 5, "w" = 6)) S = "" + O["x", number] + O["w", number]""", "56" },
	};

	static (GameScene Sc, WireEgp Scr, E2Chip Chip) Make( string code )
	{
		var sc = new GameScene();
		var scr = new WireEgp( sc.Wire ) { EgpOwner = sc.Bob };
		var chip = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		chip.Setup( "@inputs W:wirelink Q\n@outputs S:string\nif (inputClkName() == \"Q\") {\n" + code + "\n}" );
		Assert.False( chip.HasError, chip.LastError );
		return (sc, scr, chip);
	}

	static string Go( string code )
	{
		var twice = code.StartsWith( '#' );
		if ( twice ) code = code.Substring( 1 );
		var (_, scr, chip) = Make( code );
		WireLib.TriggerInput( chip, "W", scr );
		WireLib.TriggerInput( chip, "Q", 1.0 );
		if ( twice ) WireLib.TriggerInput( chip, "Q", 2.0 );
		return chip.HasError ? "error: " + GameScene.Message( chip.LastError! ) : (string)chip.GetVar( "S" )!;
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( code ) );
	}

	[Theory, MemberData( nameof( ObjCases ) )]
	public void ObjectSignature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( code ) );
	}
}
