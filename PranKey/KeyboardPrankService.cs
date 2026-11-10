using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace PranKey;

public sealed class KeyboardPrankService : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const uint LlkhfExtended = 0x01;
    private const uint LlkhfInjected = 0x10;
    private const uint LlkhfAltDown = 0x20;
    private const uint MapVkVkToChar = 2;

    private const uint InputKeyboard = 1;
    private const uint KeyEventFExtendedKey = 0x0001;
    private const uint KeyEventFKeyUp = 0x0002;

    private static readonly UIntPtr MagicExtraInfo = new(0x50524E4Bu); // "PRNK"

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    private readonly LowLevelKeyboardProc _hookProc;
    private readonly SynchronizationContext? _syncContext;
    private readonly Random _random = new();
    private readonly object _stateLock = new();

    private IntPtr _hookHandle = IntPtr.Zero;
    private bool _disposed;
    private int _minKeys = 20;
    private int _maxKeys = 50;
    private int _keysTyped;
    private int _nextThreshold;
    private int _totalPranks;
    private string _lastPrankSummary = "-";

    public event EventHandler? StateChanged;

    public bool IsRunning => _hookHandle != IntPtr.Zero;
    public int MinKeys => _minKeys;
    public int MaxKeys => _maxKeys;
    public int KeysTyped => _keysTyped;
    public int NextThreshold => _nextThreshold;
    public int TotalPranks => _totalPranks;
    public string LastPrankSummary => _lastPrankSummary;

    public KeyboardPrankService(int minKeys = 20, int maxKeys = 50)
    {
        _hookProc = HookCallback;
        _syncContext = SynchronizationContext.Current;
        SetRange(minKeys, maxKeys);
    }

    public void SetRange(int minKeys, int maxKeys)
    {
        if (minKeys < 1) throw new ArgumentOutOfRangeException(nameof(minKeys));
        if (maxKeys < minKeys) throw new ArgumentOutOfRangeException(nameof(maxKeys));
        lock (_stateLock)
        {
            _minKeys = minKeys;
            _maxKeys = maxKeys;
            if (_nextThreshold < _minKeys || _nextThreshold > _maxKeys)
                _nextThreshold = _random.Next(_minKeys, _maxKeys + 1);
        }
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Start()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(KeyboardPrankService));
        if (IsRunning) return;
        using Process currentProcess = Process.GetCurrentProcess();
        using ProcessModule? currentModule = currentProcess.MainModule;
        IntPtr moduleHandle = currentModule != null ? GetModuleHandle(currentModule.ModuleName) : IntPtr.Zero;
        _hookHandle = SetWindowsHookEx(WhKeyboardLl, _hookProc, moduleHandle, 0);
        if (_hookHandle == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to install global keyboard hook.");
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        if (!IsRunning) return;
        UnhookWindowsHookEx(_hookHandle);
        _hookHandle = IntPtr.Zero;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ResetCounters()
    {
        lock (_stateLock)
        {
            _keysTyped = 0;
            _totalPranks = 0;
            _lastPrankSummary = "-";
            _nextThreshold = _random.Next(_minKeys, _maxKeys + 1);
        }
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed) return;
        Stop();
        _disposed = true;
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam.ToInt32() == WmKeyDown)
        {
            KbdLlHookStruct hookData = (KbdLlHookStruct)Marshal.PtrToStructure(lParam, typeof(KbdLlHookStruct));
            bool isInjected = (hookData.flags & LlkhfInjected) != 0 || hookData.dwExtraInfo == MagicExtraInfo;
            bool isAltDown = (hookData.flags & LlkhfAltDown) != 0;
            if (!isInjected && !isAltDown && !IsAnyModifierHeld() && IsRegularCharacterKey(hookData.vkCode))
            {
                bool shouldTrigger = false;
                lock (_stateLock)
                {
                    _keysTyped++;
                    if (_keysTyped >= _nextThreshold)
                    {
                        _keysTyped = 0;
                        _nextThreshold = _random.Next(_minKeys, _maxKeys + 1);
                        _totalPranks++;
                        _lastPrankSummary = $"Repeat '{(Keys)hookData.vkCode}'";
                        shouldTrigger = true;
                    }
                }
                if (shouldTrigger)
                {
                    bool isExtended = (hookData.flags & LlkhfExtended) != 0;
                    ushort vk = (ushort)hookData.vkCode;
                    ushort scan = (ushort)hookData.scanCode;
                    PostToCaller(() =>
                    {
                        SendKeyPress(vk, scan, isExtended);
                        StateChanged?.Invoke(this, EventArgs.Empty);
                    });
                }
                else
                {
                    PostToCaller(() => StateChanged?.Invoke(this, EventArgs.Empty));
                }
            }
        }
        return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private void PostToCaller(Action action)
    {
        if (_syncContext != null) _syncContext.Post(_ => action(), null);
        else ThreadPool.QueueUserWorkItem(_ => action());
    }

    private static void SendKeyPress(ushort vkCode, ushort scanCode, bool isExtended)
    {
        uint baseFlags = isExtended ? KeyEventFExtendedKey : 0u;
        INPUT[] inputs = new INPUT[]
        {
            new INPUT { type = InputKeyboard, union = new InputUnion { ki = new KEYBDINPUT { wVk = vkCode, wScan = scanCode, dwFlags = baseFlags, dwExtraInfo = MagicExtraInfo } } },
            new INPUT { type = InputKeyboard, union = new InputUnion { ki = new KEYBDINPUT { wVk = vkCode, wScan = scanCode, dwFlags = baseFlags | KeyEventFKeyUp, dwExtraInfo = MagicExtraInfo } } }
        };
        _ = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
    }

    [StructLayout(LayoutKind.Sequential)] private struct KbdLlHookStruct { public uint vkCode, scanCode, flags, time; public UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct INPUT { public uint type; public InputUnion union; }
    [StructLayout(LayoutKind.Explicit)] private struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; [FieldOffset(0)] public HARDWAREINPUT hi; }
    [StructLayout(LayoutKind.Sequential)] private struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct HARDWAREINPUT { public uint uMsg; public ushort wParamL, wParamH; }

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern IntPtr GetModuleHandle(string? lpModuleName);
        private static bool IsAnyModifierHeld()
    {
        int[] mods = { 0x10, 0xA0, 0xA1, 0x11, 0xA2, 0xA3, 0x12, 0xA4, 0xA5, 0x5B, 0x5C };
        foreach (int vk in mods)
            if ((GetAsyncKeyState(vk) & 0x8000) != 0) return true;
        return false;
    }

    private static bool IsRegularCharacterKey(uint vkCode)
    {
        IntPtr fg = GetForegroundWindow();
        uint tid = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out _) : 0;
        uint mapped = MapVirtualKeyEx(vkCode, MapVkVkToChar, GetKeyboardLayout(tid));
        if (mapped == 0 || (mapped & 0x80000000u) != 0) return false;
        return !char.IsControl((char)(mapped & 0xFFFF));
    }

    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(uint idThread);
    [DllImport("user32.dll")] private static extern uint MapVirtualKeyEx(uint uCode, uint uMapType, IntPtr dwhkl);
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
}