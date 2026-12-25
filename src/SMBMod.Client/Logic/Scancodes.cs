namespace SMBMod.Client.Logic;

/// <summary>Turns the client's key codes (SDL key codes) into the SDL scancodes that PICO-8's stat(28) takes.</summary>
public static class Scancodes
{
    private const int ScancodeBit = 0x40000000, ScancodeMask = 0x1ff;

    // By character code, as the keys lie on a US keyboard. On other layouts a key may type what takes Shift there,
    // so those characters are here too, with the key they share.
    private static ReadOnlySpan<byte> Ascii =>
    [
        0, 0, 0, 0, 0, 0, 0, 0, 42, 43, 0, 0, 0, 40, 0, 0,                 // Backspace 8, Tab 9, Enter 13
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        44, 30, 52, 32, 33, 34, 36, 52, 38, 39, 37, 46, 54, 45, 55, 56,    // space ! " # $ % & ' ( ) * + , - . /
        39, 30, 31, 32, 33, 34, 35, 36, 37, 38, 51, 51, 54, 46, 55, 56,    // 0 to 9 : ; < = > ?
        31, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18,          // @ A to O
        19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 47, 49, 48, 35, 45,    // P to Z [ \ ] ^ _
        53, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18,          // ` a to o
        19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 47, 49, 48, 53, 76,    // p to z { | } ~ Delete
    ];

    /// <summary>1 to 255, or 0 for a key without a scancode that PICO-8 knows.</summary>
    public static int FromKeyCode(int keyCode)
    {
        if (keyCode < 0) return 0;
        if (keyCode < Ascii.Length) return Ascii[keyCode];
        int scancode = keyCode >= ScancodeBit ? keyCode & ScancodeMask : 0;
        return scancode < 256 ? scancode : 0;
    }
}
