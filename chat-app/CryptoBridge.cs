using System.Runtime.InteropServices;
using System.Text;

namespace ChatApp;

internal static class CryptoBridge
{
    private const string LibName = "librust_crypto.so";

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr generate_key();

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr encrypt(IntPtr key, IntPtr plaintext);

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr decrypt(IntPtr key, IntPtr encoded);

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern void free_string(IntPtr s);

    public static string GenerateKey()
    {
        IntPtr ptr = generate_key();
        string result = Marshal.PtrToStringAnsi(ptr)!;
        free_string(ptr);
        return result;
    }

    public static string Encrypt(string keyBase64, string plaintext)
    {
        IntPtr keyPtr = Marshal.StringToHGlobalAnsi(keyBase64);
        IntPtr textPtr = Marshal.StringToHGlobalAnsi(plaintext);
        IntPtr resultPtr = encrypt(keyPtr, textPtr);
        string result = Marshal.PtrToStringAnsi(resultPtr)!;
        free_string(resultPtr);
        Marshal.FreeHGlobal(keyPtr);
        Marshal.FreeHGlobal(textPtr);
        return result;
    }

    public static string Decrypt(string keyBase64, string encoded)
    {
        IntPtr keyPtr = Marshal.StringToHGlobalAnsi(keyBase64);
        IntPtr encPtr = Marshal.StringToHGlobalAnsi(encoded);
        IntPtr resultPtr = decrypt(keyPtr, encPtr);
        string result = Marshal.PtrToStringAnsi(resultPtr)!;
        free_string(resultPtr);
        Marshal.FreeHGlobal(keyPtr);
        Marshal.FreeHGlobal(encPtr);
        return result;
    }
}
