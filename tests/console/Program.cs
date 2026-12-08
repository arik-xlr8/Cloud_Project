using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using ToothFairy;
using ToothFairy.CloudOperator;

// Local Windows console regression only. No AWS clients, account configuration or real input.
// Run through Test-OperatorConsole.ps1, which creates a separate hidden console for each case.
var resultPath=args[2];
try
{
    var cp=uint.Parse(args[0]);var fixedMode=args[1]=="fixed";
    if(!OperatingSystem.IsWindows()||!Native.SetConsoleCP(cp)||!Native.GetConsoleMode(Native.GetStdHandle(-10),out _))
        throw new InvalidOperationException("Native Windows console required");
    var originalInput=Console.InputEncoding.CodePage;var originalOutput=Console.OutputEncoding.CodePage;
    var results=new List<object>();var exactCount=0;
    using(var console=fixedMode?new UnicodeConsoleScope():null)
    {
        foreach(var expected in new[]{"arık","gözler","çağrı","ışık","şükrü","özge"})
        {
            Native.Feed(expected);
            var actual=Console.ReadLine()??"";
            var accepted=true;try{Rules.Username(actual);}catch(DomainException e)when(e.Code=="invalid_username"){accepted=false;}
            if(actual==expected&&accepted)exactCount++;
            results.Add(new{expected,exact=actual==expected,accepted,containsNul=actual.Contains('\0')});
        }
        if(fixedMode)
        {
            var synthetic="Synthetic " + string.Concat(new[]{'Ç','ı','ğ','Ö','ş','Ü'});
            Native.Feed(synthetic);
            if(Console.ReadLine()!=synthetic)throw new InvalidOperationException("Display name round trip failed");
            Native.Feed(synthetic);
            if(HiddenPasswordInput.Read(()=>Console.ReadKey(true))!=synthetic)throw new InvalidOperationException("Hidden Unicode key input failed");
        }
    }
    var restored=Console.InputEncoding.CodePage==originalInput&&Console.OutputEncoding.CodePage==originalOutput;
    File.WriteAllText(resultPath,JsonSerializer.Serialize(new{nativeCodePage=cp,fixedMode,exactCount,restored,results}),Encoding.UTF8);
    return fixedMode&&(exactCount!=6||!restored)?1:0;
}
catch(Exception e){File.WriteAllText(resultPath,JsonSerializer.Serialize(new{error=e.GetType().Name}),Encoding.UTF8);return 1;}

static class Native
{
    public static void Feed(string value)
    {
        var events=(value+"\r").Select(c=>new InputRecord{EventType=1,KeyDown=1,RepeatCount=1,VirtualKey=c=='\r'?(ushort)13:(ushort)65,UnicodeChar=c}).ToArray();
        if(!WriteConsoleInputW(GetStdHandle(-10),events,(uint)events.Length,out var written)||written!=events.Length)
            throw new InvalidOperationException("Synthetic console input failed");
    }
    [StructLayout(LayoutKind.Explicit,Size=20,CharSet=CharSet.Unicode)] private struct InputRecord
    {
        [FieldOffset(0)] public ushort EventType;
        [FieldOffset(4)] public int KeyDown;
        [FieldOffset(8)] public ushort RepeatCount;
        [FieldOffset(10)] public ushort VirtualKey;
        [FieldOffset(14)] public char UnicodeChar;
    }
    [DllImport("kernel32.dll")] public static extern IntPtr GetStdHandle(int id);
    [DllImport("kernel32.dll")] public static extern bool SetConsoleCP(uint codePage);
    [DllImport("kernel32.dll")] public static extern bool GetConsoleMode(IntPtr handle,out uint mode);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] private static extern bool WriteConsoleInputW(IntPtr handle,InputRecord[] records,uint count,out uint written);
}
