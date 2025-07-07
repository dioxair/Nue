namespace Nue.Utils
{
    public class Offsets
    {
        public static uint Lives => 0xB0C98;
        public static uint LivesPart => 0xB0C9C;
        public static uint Bombs => 0xB0CA0;
        public static uint BombsPart => 0xB0CA4;

        public static uint GrazeNumber => 0xB0CDC;
        public static uint Power => 0xB0C48;
        public static uint HighScore => 0xB0C40;
        public static uint Score => 0xB0C44;

        public static uint AutoDeathbomb => 0x36D9B;
        public static uint AutocollectItems => 0x25D26;
        public static uint BulletInvincibility => 0x37810;
        public static uint FullInvincibility => 0x38370;
        public static uint Disable1stGrazeJmp => 0x9C6F;
        public static uint Disable2ndGrazeJmp => 0x9F5C;
    }

    public class BytePatches
    {
        // nop conditional
        public static byte[] AutoDeathbomb = [ 0x90, 0x90, 0x90, 0x90, 0x90, 0x90, 0x90 ];

        // nop conditional
        public static byte[] AutocollectItems = [ 0x90, 0x90 ];

        // immediate return for bullet damage function
        public static byte[] BulletInvincibility = [ 0xC3 ];

        // immediate return for general damage function
        public static byte[] FullInvincibility = [ 0xC3 ];

        // unconditional `jmp` to always skip over graze
        public static byte[] DisableGrazeJmp = [ 0xEB ];
    }
}
