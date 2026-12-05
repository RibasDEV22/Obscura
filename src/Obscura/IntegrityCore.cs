using System.Security.Cryptography;
using System.Runtime.InteropServices;

namespace Obscura;

internal static partial class IntegrityCore
{
    private static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
    private const uint NoUi = 2, WholeChain = 1, FileChoice = 1, Verify = 1, Close = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct WinTrustFileInfo { public uint Size; public nint FileName; public nint FileHandle; public nint KnownSubject; }
    [StructLayout(LayoutKind.Sequential)]
    private struct WinTrustData
    {
        public uint Size; public nint PolicyCallback; public nint SipClientData;
        public uint UiChoice; public uint RevocationChecks; public uint UnionChoice;
        public nint File; public uint StateAction; public nint StateData;
        public nint UrlReference; public uint ProviderFlags; public uint UiContext;
        public nint SignatureSettings;
    }
    [LibraryImport("wintrust.dll", EntryPoint = "WinVerifyTrust")]
    private static partial int WinVerifyTrust(nint hwnd, in Guid action, ref WinTrustData data);

    public static bool IsAuthenticodeTrusted(string path)
    {
        nint name = 0, file = 0;
        try
        {
            name = Marshal.StringToCoTaskMemUni(path);
            var info = new WinTrustFileInfo { Size = (uint)Marshal.SizeOf<WinTrustFileInfo>(), FileName = name };
            file = Marshal.AllocHGlobal(Marshal.SizeOf<WinTrustFileInfo>());
            Marshal.StructureToPtr(info, file, false);
            var data = new WinTrustData { Size = (uint)Marshal.SizeOf<WinTrustData>(), UiChoice = NoUi,
                RevocationChecks = WholeChain, UnionChoice = FileChoice, File = file, StateAction = Verify };
            int result = WinVerifyTrust(0, in GenericVerifyV2, ref data);
            data.StateAction = Close;
            _ = WinVerifyTrust(0, in GenericVerifyV2, ref data);
            return result == 0;
        }
        finally { if (file != 0) Marshal.FreeHGlobal(file); if (name != 0) Marshal.FreeCoTaskMem(name); }
    }

    public static bool HashMatches(string path, string expected)
    {
        using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        string actual = Convert.ToHexString(SHA256.HashData(input));
        return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(actual), Convert.FromHexString(expected));
    }

}
