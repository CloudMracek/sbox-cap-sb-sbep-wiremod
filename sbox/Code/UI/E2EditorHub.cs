using System;

namespace Wire.Sbox;

/// <summary>
/// The hand-over points of the Expression 2 editor: <see cref="Open"/> shows the editor window (the E2 tool's "open editor" right
/// click, a chip's download, the Wire tab), <see cref="Upload"/> is raised when the editor's Upload button hands its validated script over.
/// </summary>
public static class E2EditorHub
{
	/// <summary>The last script the editor uploaded (what a freshly placed chip should be given).</summary>
	public static string UploadedCode;
	public static event Action<string> Upload;

	public static void Open( string code = null, string path = null ) => E2EditorHost.Open( code, path );

	internal static void RaiseUpload( string code )
	{
		UploadedCode = code;
		Upload?.Invoke( code );
	}
}
