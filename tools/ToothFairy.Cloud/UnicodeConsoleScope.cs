using System.Text;

namespace ToothFairy.CloudOperator;

/// <summary>Use Windows' Unicode console APIs instead of a lossy code-page byte round trip.</summary>
public sealed class UnicodeConsoleScope : IDisposable
{
    private readonly Encoding input=Console.InputEncoding;
    private readonly Encoding output=Console.OutputEncoding;

    public UnicodeConsoleScope()
    {
        // On Windows, Encoding.Unicode selects ReadConsoleW / WriteConsoleW in .NET.
        // CP_UTF8 + ReadFile can turn non-ASCII input into NULs on console hosts.
        // Redirected streams and Unix terminals remain UTF-8; admin still requires a real console.
        Console.InputEncoding=SelectEncoding(OperatingSystem.IsWindows(),Console.IsInputRedirected);
        Console.OutputEncoding=SelectEncoding(OperatingSystem.IsWindows(),Console.IsOutputRedirected);
    }

    public static Encoding SelectEncoding(bool windows,bool redirected)=>
        windows&&!redirected?new UnicodeEncoding(false,false,true):new UTF8Encoding(false,true);

    public void Dispose()
    {
        try { Console.InputEncoding=input; }
        finally { Console.OutputEncoding=output; }
    }
}
