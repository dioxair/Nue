using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Nue.Utils
{
    /// <summary>
    /// Provides memory manipulation capabilities for external 32-bit processes,
    /// including reading/writing values, patching memory regions, and restoring original state.
    /// </summary>
    /// <remarks>
    /// Implements IDisposable to ensure proper cleanup of resources.
    /// Automatically restores all patched memory regions when disposed.
    /// </remarks>
    public class MemoryManager : IDisposable
    {
        private IntPtr _processHandle;
        private readonly Dictionary<IntPtr, byte[]> _patchDictionary = new();

        [Flags]
        private enum ProcessAccessFlags : uint
        {
            VMRead = 0x0010,
            VMWrite = 0x0020,
            VMOperation = 0x0008,
            QueryInformation = 0x0400
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(ProcessAccessFlags access, bool inheritHandle, int pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr baseAddress,
            [Out] byte[] buffer, UIntPtr size, out UIntPtr bytesRead);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr baseAddress,
            byte[] buffer, UIntPtr size, out UIntPtr bytesWritten);

        [DllImport("psapi.dll", SetLastError = true)]
        private static extern bool EnumProcessModules(IntPtr hProcess, [Out] IntPtr[] lphModule, uint cb, out uint lpcbNeeded);

        [DllImport("psapi.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern uint GetModuleBaseName(IntPtr hProcess, IntPtr hModule, StringBuilder lpBaseName, int nSize);

        /// <summary>
        /// Initializes a new instance of the MemoryManager class for the specified process
        /// </summary>
        /// <param name="processName">Name of the target process (without .exe extension)</param>
        /// <exception cref="ArgumentException">Thrown when no process with the given name is found</exception>
        /// <exception cref="Win32Exception">Thrown when process access is denied</exception>
        /// <example>
        /// <code>using var manager = new MemoryManager("notepad");</code>
        /// </example>
        public MemoryManager(string processName)
        {
            Process[] processes = Process.GetProcessesByName(processName);
            if (processes.Length == 0)
                throw new ArgumentException("Process not found", nameof(processName));

            Process process = processes[0];
            int processId = process.Id;

            ProcessAccessFlags access = ProcessAccessFlags.VMRead | ProcessAccessFlags.VMWrite |
                                        ProcessAccessFlags.VMOperation | ProcessAccessFlags.QueryInformation;

            _processHandle = OpenProcess(access, false, processId);

            if (_processHandle == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        /// <summary>
        /// Releases resources and restores all patched memory regions
        /// </summary>
        public void Dispose()
        {
            if (_processHandle != IntPtr.Zero)
            {
                RestoreAll();
                CloseHandle(_processHandle);
                _processHandle = IntPtr.Zero;
            }
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Resolves a module+offset pattern to a memory address
        /// </summary>
        /// <param name="moduleName">Executable module name (e.g., "th12.exe")</param>
        /// <param name="offset">Hexadecimal offset from module base</param>
        /// <returns>Resolved memory address</returns>
        /// <exception cref="KeyNotFoundException">Thrown when module isn't loaded</exception>
        /// <example>
        /// <code>IntPtr address = manager.ResolveAddress("th12.exe", 0xB0C98);</code>
        /// </example>
        public IntPtr ResolveAddress(string moduleName, uint offset)
        {
            IntPtr baseAddress = GetModuleBaseAddress(moduleName);
            return new IntPtr(baseAddress.ToInt32() + (int)offset);
        }

        private IntPtr GetModuleBaseAddress(string moduleName)
        {
            IntPtr[] moduleHandles = new IntPtr[1024];

            if (!EnumProcessModules(_processHandle, moduleHandles, (uint)(IntPtr.Size * moduleHandles.Length), out uint bytesNeeded))
                throw new Win32Exception(Marshal.GetLastWin32Error());

            uint moduleCount = bytesNeeded / (uint)IntPtr.Size;

            for (int i = 0; i < moduleCount; i++)
            {
                StringBuilder nameBuilder = new StringBuilder(260);
                uint result = GetModuleBaseName(_processHandle, moduleHandles[i], nameBuilder, nameBuilder.Capacity);

                if (result == 0)
                    throw new Win32Exception(Marshal.GetLastWin32Error());

                if (nameBuilder.ToString().Equals(moduleName, StringComparison.OrdinalIgnoreCase))
                    return moduleHandles[i];
            }

            throw new KeyNotFoundException($"Module '{moduleName}' not found in process");
        }

        /// <summary>
        /// Writes a value of any structure type to process memory
        /// </summary>
        /// <typeparam name="T">Value type to write (e.g., int, float, bool)</typeparam>
        /// <param name="address">Target memory address</param>
        /// <param name="value">Value to write</param>
        /// <exception cref="Win32Exception">Thrown on memory write failure</exception>
        /// <example>
        /// <remarks>
        /// manager.WriteMemory(address, 42);
        /// manager.WriteMemory(address, 3.14f);
        /// manager.WriteMemory(address, true);
        /// </remarks>
        /// </example>
        public void WriteMemory<T>(IntPtr address, T value) where T : struct
        {
            int size = Marshal.SizeOf<T>();
            byte[] buffer = new byte[size];

            GCHandle handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
            try
            {
                Marshal.StructureToPtr(value, handle.AddrOfPinnedObject(), false);
                WriteBytes(address, buffer);
            }
            finally
            {
                handle.Free();
            }
        }

        /// <summary>
        /// Writes a byte array to process memory
        /// </summary>
        /// <param name="address">Target memory address</param>
        /// <param name="data">Byte array to write</param>
        /// <exception cref="Win32Exception">Thrown on memory write failure</exception>
        /// <remarks>
        /// Prefer type-specific methods for primitive types. This method is ideal for
        /// custom structures or raw byte patterns.
        /// </remarks>
        public void WriteBytes(IntPtr address, byte[] data)
        {
            bool success = WriteProcessMemory(
                _processHandle,
                address,
                data,
                (UIntPtr)data.Length,
                out UIntPtr bytesWritten
            );

            if (!success || bytesWritten.ToUInt32() != data.Length)
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        /// <summary>
        /// Reads a value of any structure type from process memory
        /// </summary>
        /// <typeparam name="T">Value type to read (e.g., int, float, bool)</typeparam>
        /// <param name="address">Source memory address</param>
        /// <returns>Value read from memory</returns>
        /// <exception cref="Win32Exception">Thrown on memory read failure</exception>
        /// <example>
        /// <code>
        /// int health = manager.ReadMemory&lt;int&gt;(healthAddress);
        /// float speed = manager.ReadMemory&lt;float&gt;(speedAddress);
        /// bool isAlive = manager.ReadMemory&lt;bool&gt;(statusAddress);
        /// </code>
        /// </example>
        public T ReadMemory<T>(IntPtr address) where T : struct
        {
            int size = Marshal.SizeOf<T>();
            byte[] buffer = ReadBytes(address, size);

            GCHandle handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
            try
            {
                return Marshal.PtrToStructure<T>(handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }
        }

        /// <summary>
        /// Reads a single byte from process memory
        /// </summary>
        /// <param name="address">Source memory address</param>
        /// <returns>Byte value read from memory</returns>
        /// <exception cref="Win32Exception">Thrown on memory read failure</exception>
        public byte ReadByte(IntPtr address)
        {
            byte[] buffer = ReadBytes(address, 1);
            return buffer[0];
        }

        /// <summary>
        /// Reads a byte array from process memory
        /// </summary>
        /// <param name="address">Source memory address</param>
        /// <param name="length">Number of bytes to read</param>
        /// <returns>Byte array containing read data</returns>
        /// <exception cref="Win32Exception">Thrown on memory read failure</exception>
        /// <remarks>
        /// Useful for checking feature status via byte patterns or checksums
        /// </remarks>
        /// <example>
        /// <code>
        /// // Check if invulnerability is enabled
        /// byte[] pattern = { 0x90, 0x90, 0x90 };
        /// byte[] current = manager.ReadBytes(address, 3);
        /// bool isEnabled = current.SequenceEqual(pattern);
        /// </code>
        /// </example>
        public byte[] ReadBytes(IntPtr address, int length)
        {
            byte[] buffer = new byte[length];

            bool success = ReadProcessMemory(
                _processHandle,
                address,
                buffer,
                (UIntPtr)length,
                out UIntPtr bytesRead
            );

            if (!success || bytesRead.ToUInt32() != length)
                throw new Win32Exception(Marshal.GetLastWin32Error());

            return buffer;
        }

        /// <summary>
        /// Patches a memory region with new bytes and stores original values
        /// </summary>
        /// <param name="address">Memory address to patch</param>
        /// <param name="newBytes">Byte array containing new values</param>
        /// <exception cref="InvalidOperationException">Thrown when address is already patched</exception>
        /// <exception cref="Win32Exception">Thrown on memory read/write failure</exception>
        /// <remarks>
        /// Original bytes are stored internally and can be restored with Restore/RestoreAll
        /// </remarks>
        /// <example>
        /// <code>
        /// // Apply NOP patch
        /// manager.Patch(address, new byte[] { 0x90, 0x90, 0x90 });
        /// </code>
        /// </example>
        public void Patch(IntPtr address, byte[] newBytes)
        {
            if (_patchDictionary.ContainsKey(address))
                throw new InvalidOperationException("Address already patched");

            byte[] original = ReadBytes(address, newBytes.Length);
            _patchDictionary[address] = original;
            WriteBytes(address, newBytes);
        }

        public bool IsPatched(IntPtr address)
        {
            return _patchDictionary.ContainsKey(address);
        }

        /// <summary>
        /// Restores original bytes at a previously patched memory address
        /// </summary>
        /// <param name="address">Memory address to restore</param>
        /// <exception cref="KeyNotFoundException">Thrown when address wasn't patched</exception>
        /// <exception cref="Win32Exception">Thrown on memory write failure</exception>
        public void Restore(IntPtr address)
        {
            if (!_patchDictionary.TryGetValue(address, out byte[] original))
                throw new KeyNotFoundException("Address not patched");

            WriteBytes(address, original);
            _patchDictionary.Remove(address);
        }

        /// <summary>
        /// Restores all patched memory regions to their original state
        /// </summary>
        /// <remarks>
        /// Automatically called during Dispose(). Useful for temporary patches.
        /// </remarks>
        public void RestoreAll()
        {
            foreach (KeyValuePair<IntPtr, byte[]> kvp in _patchDictionary)
                WriteBytes(kvp.Key, kvp.Value);

            _patchDictionary.Clear();
        }
    }
}