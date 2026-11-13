using System;

namespace Wire.Sbox;

/// <summary>
/// The hand-over points of the Expression 2 editor: <see cref="Open"/> asks the Wire tab to show the editor (the E2 tool's "open editor"
/// right click, a chip's download), <see cref="Upload"/> is raised when the editor's Upload button hands its validated script over.
/// </summary>
public static class E2EditorHub
{
	/// <summary>Set by <see cref="Open"/>, taken by the Wire tab the next time it is shown.</summary>
	public static bool OpenRequested;
	public static string RequestedCode;
	public static string RequestedPath;

	/// <summary>The last script the editor uploaded (what a freshly placed chip should be given).</summary>
	public static string UploadedCode;
	public static event Action<string> Upload;

	public static void Open( string code = null, string path = null )
	{
		OpenRequested = true;
		RequestedCode = code;
		RequestedPath = path;
	}

	internal static void RaiseUpload( string code )
	{
		UploadedCode = code;
		Upload?.Invoke( code );
	}
}
