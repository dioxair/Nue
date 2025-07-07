namespace Nue.Utils
{
    public class Offsets
    {
        public static uint Lives => 0xB0C98;
        public static uint LivesPart => 0xB0C9C;
        public static uint Bombs => 0xB0CA0;
        public static uint BombsPart => 0xB0CA4;

        public static uint Graze => 0xB0CDC;
        public static uint Power => 0xB0C48;
        public static uint HighScore => 0xB0C40;
        public static uint Score => 0xB0C44;

        public static uint AutoDeathbomb => 0x36D9B;
        public static uint GrazeAllBullets => 0x9C6C;
        public static uint AutocollectItems => 0x25D26;
        public static uint BulletInvincibility => 0x37810;
        public static uint FullInvincibility => 0x38370;
    }

    public class BytePatches
    {
        /// <summary>
        /// nop conditional
        /// </summary>
        public static byte[] AutoDeathbomb = [ 0x90, 0x90, 0x90, 0x90, 0x90, 0x90, 0x90 ];

        /// <summary>
        /// make "no collision" detections for bullets always call sub_4391C0 (which adds to graze counter)
        /// </summary>
        /// <remarks>
        /// 0x00 is the actual byte that performs this, the rest are just filler bytes
        /// </remarks>
        public static byte[] GrazeAllBullets = [ 0x83, 0xF8, 0x00, 0x75];

        /// <summary>
        /// nop conditional
        /// </summary>
        public static byte[] AutocollectItems = [ 0x90, 0x90 ];

        /// <summary>
        /// immediate return for bullet damage function
        /// </summary>
        public static byte[] BulletInvincibility = [ 0xC3 ];

        /// <summary>
        /// immediate return for general damage function
        /// </summary>
        public static byte[] FullInvincibility = [ 0xC3 ];
    }
}
