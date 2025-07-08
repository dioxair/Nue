using System;
using System.Globalization;
using System.Linq;

namespace Nue.Utils
{
    public class Touhou : IDisposable
    {
        private readonly MemoryManager _memoryManager = new("th12");
        private const string TouhouProcessName = "th12.exe";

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
                _memoryManager.Patch(address, patchBytes);
            else
                _memoryManager.Restore(address);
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