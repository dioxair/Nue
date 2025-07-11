using System;
using System.Globalization;
using System.Linq;

namespace Nue.Utils
{
    public class Touhou : IDisposable
    {
        private readonly MemoryManager _memoryManager = new("th12");
        private const string TouhouProcessName = "th12.exe";

        public Touhou() => InstallHudUpdateHook();

        private bool _disposed;

        public int Score
        {
            get => GetInteger(Offsets.Score) * 10;
            set => SetInteger(Offsets.Score, value / 10);
        }

        public int HighScore
        {
            get => GetInteger(Offsets.HighScore * 10);
            set => SetInteger(Offsets.HighScore, value / 10);
        }

        public int Graze
        {
            get => GetInteger(Offsets.Graze);
            set => SetInteger(Offsets.Graze, value);
        }


        public float Power
        {
            get => GetScaledInteger(Offsets.Power, 100f);
            set => SetScaledInteger(Offsets.Power, value, 100f);
        }

        public float Lives
        {
            get => GetSplitFloat(Offsets.Lives, Offsets.LivesPart);
            set => SetSplitFloat(Offsets.Lives, Offsets.LivesPart, value);
        }

        public float Bombs
        {
            get => GetSplitFloat(Offsets.Bombs, Offsets.BombsPart);
            set => SetSplitFloat(Offsets.Bombs, Offsets.BombsPart, value);
        }


        public bool AutoDeathbomb
        {
            get => GetBooleanFlag(Offsets.AutoDeathbomb, BytePatches.AutoDeathbomb);
            set => SetBooleanFlag(Offsets.AutoDeathbomb, BytePatches.AutoDeathbomb, value);
        }

        public bool GrazeAllBullets
        {
            get => GetBooleanFlag(Offsets.GrazeAllBullets, BytePatches.GrazeAllBullets);
            set => SetBooleanFlag(Offsets.GrazeAllBullets, BytePatches.GrazeAllBullets, value);
        }

        public bool AutocollectItems
        {
            get => GetBooleanFlag(Offsets.AutocollectItems, BytePatches.AutocollectItems);
            set => SetBooleanFlag(Offsets.AutocollectItems, BytePatches.AutocollectItems, value);
        }

        public bool BulletInvincibility
        {
            get => GetBooleanFlag(Offsets.BulletInvincibility, BytePatches.BulletInvincibility);
            set => SetBooleanFlag(Offsets.BulletInvincibility, BytePatches.BulletInvincibility, value);
        }

        public bool FullInvincibility
        {
            get => GetBooleanFlag(Offsets.FullInvincibility, BytePatches.FullInvincibility);
            set => SetBooleanFlag(Offsets.FullInvincibility, BytePatches.FullInvincibility, value);
        }

        /// <summary>
        /// In Touhou 12, the HUD elements for Lives and Spell Cards (bombs) are normally updated only 
        /// when specific in-game events trigger a refresh. As a result, any changes made to these values 
        /// programmatically may not appear immediately on the screen. 
        /// 
        /// This function injects custom code into the game to force the HUD to update every frame, making sure 
        /// that any changes to Lives or Bombs are reflected instantly during gameplay.
        /// </summary>
        private void InstallHudUpdateHook()
        {
            // a function that runs every frame when the player is playing.
            IntPtr baseFuncAddr = _memoryManager.ResolveAddress("th12.exe", 0x22BD0);
            // a free location in the game's memory
            IntPtr codeCaveAddr = _memoryManager.ResolveAddress("th12.exe", 0x97ADD);

            /*
               th12.exe+97ADD - 57                    - push edi
               th12.exe+97ADE - 8B F9                 - mov edi,ecx
               th12.exe+97AE0 - A1 E4434B00           - mov eax,[th12.exe+B43E4]
               th12.exe+97AE5 - 85 C0                 - test eax,eax
               th12.exe+97AE7 - 0F84 32000000         - je th12.exe+97B1F
               th12.exe+97AED - 0FB7 05 9C0C4B00      - movzx eax,word ptr [th12.exe+B0C9C]
               th12.exe+97AF4 - 50                    - push eax
               th12.exe+97AF5 - FF 35 980C4B00        - push [th12.exe+B0C98]
               th12.exe+97AFB - FF 35 E4434B00        - push [th12.exe+B43E4]
               th12.exe+97B01 - E8 5A53F8FF           - call th12.exe+1CE60 ; calls update lives hud function
               th12.exe+97B06 - 0FB7 05 A40C4B00      - movzx eax,word ptr [th12.exe+B0CA4]
               th12.exe+97B0D - 50                    - push eax
               th12.exe+97B0E - FF 35 A00C4B00        - push [th12.exe+B0CA0]
               th12.exe+97B14 - FF 35 E4434B00        - push [th12.exe+B43E4]
               th12.exe+97B1A - E8 2154F8FF           - call th12.exe+1CF40 ; calls update bombs hud function
               th12.exe+97B1F - 8B CF                 - mov ecx,edi
               th12.exe+97B21 - E8 9AACF8FF           - call th12.exe+227C0
               th12.exe+97B26 - 5F                    - pop edi
               th12.exe+97B27 - C3                    - ret 
             */
            _memoryManager.Patch(codeCaveAddr, [
                0x57, 0x8B, 0xF9, 0xA1, 0xE4, 0x43, 0x4B, 0x00, 0x85, 0xC0, 0x0F, 0x84, 0x32, 0x00, 0x00, 0x00, 0x0F,
                0xB7, 0x05, 0x9C, 0x0C, 0x4B, 0x00, 0x50, 0xFF, 0x35, 0x98, 0x0C, 0x4B, 0x00, 0xFF, 0x35, 0xE4, 0x43,
                0x4B, 0x00, 0xE8, 0x5A, 0x53, 0xF8, 0xFF, 0x0F, 0xB7, 0x05, 0xA4, 0x0C, 0x4B, 0x00, 0x50, 0xFF, 0x35,
                0xA0, 0x0C, 0x4B, 0x00, 0xFF, 0x35, 0xE4, 0x43, 0x4B, 0x00, 0xE8, 0x21, 0x54, 0xF8, 0xFF, 0x8B, 0xCF,
                0xE8, 0x9A, 0xAC, 0xF8, 0xFF, 0x5F, 0xC3
            ]);
            // replace `push edi` with a jump to the code cave
            _memoryManager.Patch(baseFuncAddr, [0xE9, 0x08, 0x4F, 0x07, 0x00]);
        }


        private int GetInteger(uint offset)
        {
            IntPtr addr = _memoryManager.ResolveAddress(TouhouProcessName, offset);
            return _memoryManager.ReadMemory<int>(addr);
        }

        private void SetInteger(uint offset, int value)
        {
            IntPtr addr = _memoryManager.ResolveAddress(TouhouProcessName, offset);
            _memoryManager.WriteMemory(addr, value);
        }

        private float GetScaledInteger(uint offset, float scaleFactor)
        {
            IntPtr addr = _memoryManager.ResolveAddress(TouhouProcessName, offset);
            int rawValue = _memoryManager.ReadMemory<int>(addr);
            return rawValue / scaleFactor;
        }

        private void SetScaledInteger(uint offset, float value, float scaleFactor)
        {
            int rawValue = (int)Math.Round(value * scaleFactor);
            IntPtr addr = _memoryManager.ResolveAddress(TouhouProcessName, offset);
            _memoryManager.WriteMemory(addr, rawValue);
        }

        private float GetSplitFloat(uint wholeOffset, uint fractionalOffset)
        {
            IntPtr wholeAddr = _memoryManager.ResolveAddress(TouhouProcessName, wholeOffset);
            IntPtr fractionalAddr = _memoryManager.ResolveAddress(TouhouProcessName, fractionalOffset);

            int whole = _memoryManager.ReadMemory<int>(wholeAddr);
            int fractional = _memoryManager.ReadMemory<int>(fractionalAddr);

            return whole + fractional * 0.1f;
        }

        private void SetSplitFloat(uint wholeOffset, uint fractionalOffset, float value)
        {
            string valueString = value.ToString(CultureInfo.InvariantCulture);
            if (CountDecimalPlaces(valueString) > 1) return;

            int integerPart = (int)value;
            int fractionalPart = (int)Math.Round((value - integerPart) * 10);

            IntPtr wholeAddr = _memoryManager.ResolveAddress(TouhouProcessName, wholeOffset);
            IntPtr fractionalAddr = _memoryManager.ResolveAddress(TouhouProcessName, fractionalOffset);

            _memoryManager.WriteMemory(wholeAddr, integerPart);
            _memoryManager.WriteMemory(fractionalAddr, fractionalPart);
        }

        private bool GetBooleanFlag(uint offset, byte[] expectedPatch)
        {
            IntPtr address = _memoryManager.ResolveAddress(TouhouProcessName, offset);
            byte[] currentBytes = _memoryManager.ReadBytes(address, expectedPatch.Length);
            return AreByteArraysEqual(currentBytes, expectedPatch);
        }

        private void SetBooleanFlag(uint offset, byte[] patchBytes, bool value)
        {
            IntPtr address = _memoryManager.ResolveAddress(TouhouProcessName, offset);
            if (value)
            {
                if (!_memoryManager.IsPatched(address))
                    _memoryManager.Patch(address, patchBytes);
            }
            else
            {
                if (_memoryManager.IsPatched(address))
                    _memoryManager.Restore(address);
            }
        }

        private int CountDecimalPlaces(string number)
        {
            int decimalIndex = number.IndexOf('.');
            return decimalIndex == -1 ? 0 : number.Length - decimalIndex - 1;
        }

        private bool AreByteArraysEqual(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            return !a.Where((t, i) => t != b[i]).Any();
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;
            if (disposing) _memoryManager.Dispose();

            _disposed = true;
        }
    }
}