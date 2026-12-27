using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace PranKey;

public enum PrankMode
{
    Repeat,
    Drop,
    Nearby
}

public sealed class KeyboardPrankService : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyUp = 0x0105;
    private const uint VkBack = 0x08;
    private const uint LlkhfExtended = 0x01;
    private const uint LlkhfInjected = 0x10;
    private const uint LlkhfAltDown = 0x20;
    private const uint MapVkVkToVsc = 0;
    private const uint MapVkVkToChar = 2;

    private const uint InputKeyboard = 1;
    private const uint KeyEventFExtendedKey = 0x0001;
    private const uint KeyEventFKeyUp = 0x0002;

    private const int VkShift = 0x10;
    private const int VkControl = 0x11;
    private const int VkMenu = 0x12; // Alt
    private const int VkLWin = 0x5B;
    private const int VkRWin = 0x5C;

    private const string TogglePhrase = "prankey";

    private static readonly int InputSize = Marshal.SizeOf<INPUT>();
    private static readonly UIntPtr MagicExtraInfo = new(0x50524E4Bu); // "PRNK"

    // Physical QWERTY neighbor map by virtual key so finger-slips work on any installed layout.
    private static readonly Dictionary<Keys, Keys[]> NearbyKeyMap = new()
    {
        [Keys.D1] = new[] { Keys.D2, Keys.Q },
        [Keys.D2] = new[] { Keys.D1, Keys.D3, Keys.Q, Keys.W },
        [Keys.D3] = new[] { Keys.D2, Keys.D4, Keys.W, Keys.E },
        [Keys.D4] = new[] { Keys.D3, Keys.D5, Keys.E, Keys.R },
        [Keys.D5] = new[] { Keys.D4, Keys.D6, Keys.R, Keys.T },
        [Keys.D6] = new[] { Keys.D5, Keys.D7, Keys.T, Keys.Y },
        [Keys.D7] = new[] { Keys.D6, Keys.D8, Keys.Y, Keys.U },
        [Keys.D8] = new[] { Keys.D7, Keys.D9, Keys.U, Keys.I },
        [Keys.D9] = new[] { Keys.D8, Keys.D0, Keys.I, Keys.O },
        [Keys.D0] = new[] { Keys.D9, Keys.O, Keys.P },

        [Keys.Q] = new[] { Keys.W, Keys.A, Keys.D1, Keys.D2 },
        [Keys.W] = new[] { Keys.Q, Keys.E, Keys.A, Keys.S, Keys.D2, Keys.D3 },
        [Keys.E] = new[] { Keys.W, Keys.R, Keys.S, Keys.D, Keys.D3, Keys.D4 },
        [Keys.R] = new[] { Keys.E, Keys.T, Keys.D, Keys.F, Keys.D4, Keys.D5 },
        [Keys.T] = new[] { Keys.R, Keys.Y, Keys.F, Keys.G, Keys.D5, Keys.D6 },
        [Keys.Y] = new[] { Keys.T, Keys.U, Keys.G, Keys.H, Keys.D6, Keys.D7 },
        [Keys.U] = new[] { Keys.Y, Keys.I, Keys.H, Keys.J, Keys.D7, Keys.D8 },
        [Keys.I] = new[] { Keys.U, Keys.O, Keys.J, Keys.K, Keys.D8, Keys.D9 },
        [Keys.O] = new[] { Keys.I, Keys.P, Keys.K, Keys.L, Keys.D9, Keys.D0 },
        [Keys.P] = new[] { Keys.O, Keys.L, Keys.D0 },

        [Keys.A] = new[] { Keys.Q, Keys.W, Keys.S, Keys.Z },
        [Keys.S] = new[] { Keys.W, Keys.E, Keys.A, Keys.D, Keys.Z, Keys.X },
        [Keys.D] = new[] { Keys.E, Keys.R, Keys.S, Keys.F, Keys.X, Keys.C },
        [Keys.F] = new[] { Keys.R, Keys.T, Keys.D, Keys.G, Keys.C, Keys.V },
        [Keys.G] = new[] { Keys.T, Keys.Y, Keys.F, Keys.H, Keys.V, Keys.B },
        [Keys.H] = new[] { Keys.Y, Keys.U, Keys.G, Keys.J, Keys.B, Keys.N },
        [Keys.J] = new[] { Keys.U, Keys.I, Keys.H, Keys.K, Keys.N, Keys.M },
        [Keys.K] = new[] { Keys.I, Keys.O, Keys.J, Keys.L, Keys.M },
        [Keys.L] = new[] { Keys.O, Keys.P, Keys.K },

        [Keys.Z] = new[] { Keys.A, Keys.S, Keys.X },
        [Keys.X] = new[] { Keys.S, Keys.D, Keys.Z, Keys.C },
        [Keys.C] = new[] { Keys.D, Keys.F, Keys.X, Keys.V },
        [Keys.V] = new[] { Keys.F, Keys.G, Keys.C, Keys.B },
        [Keys.B] = new[] { Keys.G, Keys.H, Keys.V, Keys.N },
        [Keys.N] = new[] { Keys.H, Keys.J, Keys.B, Keys.M },
        [Keys.M] = new[] { Keys.J, Keys.K, Keys.N }
    };

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    private readonly LowLevelKeyboardProc _hookProc;
    private readonly SynchronizationContext? _syncContext;
    private readonly Random _random = new();
    private readonly object _stateLock = new();

    private readonly HashSet<uint> _suppressedVks = new();
    private IntPtr _hookHandle = IntPtr.Zero;
    private bool _enabled;
    private bool _disposed;
    private int _toggleMatchLength;

    private int _minKeys = 50;
    private int _maxKeys = 70;
    private int _keysTyped;
    private int _nextThreshold;
    private int _totalPranks;
    private string _lastPrankSummary = "-";

    private bool _enableRepeat = true;
    private bool _enableDrop;
    private bool _enableNearby;

    public event EventHandler? StateChanged;

    public bool IsRunning => _hookHandle != IntPtr.Zero && _enabled;
    public int MinKeys => _minKeys;
    public int MaxKeys => _maxKeys;
    public int KeysTyped => _keysTyped;
    public int NextThreshold => _nextThreshold;
    public int TotalPranks => _totalPranks;
    public string LastPrankSummary => _lastPrankSummary;

    public bool EnableRepeat
    {
        get => _enableRepeat;
        set
        {
            if (_enableRepeat == value)
            {
                return;
            }

            _enableRepeat = value;
            OnStateChanged();
        }
    }

    public bool EnableDrop
    {
        get => _enableDrop;
        set
        {
            if (_enableDrop == value)
            {
                return;
            }

            _enableDrop = value;
            OnStateChanged();
        }
    }

    public bool EnableNearby
    {
        get => _enableNearby;
        set
        {
            if (_enableNearby == value)
            {
                return;
            }

            _enableNearby = value;
            OnStateChanged();
        }
    }

    public KeyboardPrankService(int minKeys = 50, int maxKeys = 70)
    {
        _hookProc = HookCallback;
        _syncContext = SynchronizationContext.Current;
        SetRange(minKeys, maxKeys);
    }

    public void SetRange(int minKeys, int maxKeys)
    {
        if (minKeys < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(minKeys), "Minimum keys must be at least 1.");
        }

        if (maxKeys < minKeys)
        {
            throw new ArgumentOutOfRangeException(nameof(maxKeys), "Maximum keys must be greater than or equal to minimum keys.");
        }

        lock (_stateLock)
        {
            _minKeys = minKeys;
            _maxKeys = maxKeys;

            if (_nextThreshold < _minKeys || _nextThreshold > _maxKeys)
            {
                RollNextThresholdLocked();
                _keysTyped = 0;
            }
        }

        OnStateChanged();
    }

    public void Start()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(KeyboardPrankService));
        }

        if (_hookHandle == IntPtr.Zero)
        {
            using Process currentProcess = Process.GetCurrentProcess();
            using ProcessModule? currentModule = currentProcess.MainModule;
            IntPtr moduleHandle = currentModule != null
                ? GetModuleHandle(currentModule.ModuleName)
                : IntPtr.Zero;

            _hookHandle = SetWindowsHookEx(WhKeyboardLl, _hookProc, moduleHandle, 0);
            if (_hookHandle == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                throw new Win32Exception(error, "Failed to install global keyboard hook.");
            }
        }

        if (_enabled)
        {
            return;
        }

        lock (_stateLock)
        {
            if (_nextThreshold < _minKeys || _nextThreshold > _maxKeys)
            {
                RollNextThresholdLocked();
                _keysTyped = 0;
            }
        }

        _enabled = true;
        OnStateChanged();
    }

    public void Stop()
    {
        if (!_enabled)
        {
            return;
        }

        _enabled = false;
        _suppressedVks.Clear();
        OnStateChanged();
    }

    public void ResetCounters()
    {
        lock (_stateLock)
        {
            _keysTyped = 0;
            _totalPranks = 0;
            _lastPrankSummary = "-";
            RollNextThresholdLocked();
        }

        OnStateChanged();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _enabled = false;
        if (_hookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }

        _suppressedVks.Clear();
        _toggleMatchLength = 0;
        _disposed = true;
    }

    private void RollNextThresholdLocked()
    {
        _nextThreshold = _random.Next(_minKeys, _maxKeys + 1);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            if ((msg == WmKeyUp || msg == WmSysKeyUp) && _suppressedVks.Count > 0)
            {
                KbdLlHookStruct upData = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
                if (_suppressedVks.Remove(upData.vkCode))
                {
                    return (IntPtr)1;
                }
            }
            else if (msg == WmKeyDown)
            {
                KbdLlHookStruct hookData = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);

                bool isInjected = (hookData.flags & LlkhfInjected) != 0 || hookData.dwExtraInfo == MagicExtraInfo;
                bool isAltDown = (hookData.flags & LlkhfAltDown) != 0;
                if (!isInjected && !isAltDown && !IsNonShiftModifierHeld())
                {
                    if (hookData.vkCode == VkBack)
                    {
                        if (_toggleMatchLength > 0)
                        {
                            _toggleMatchLength--;
                        }
                    }
                    else if (IsRegularCharacterKey(hookData.vkCode, out IntPtr layout, out char ch))
                    {
                        if (TryMatchTogglePhrase(ch))
                        {
                            _enabled = !_enabled;
                            if (!_enabled)
                            {
                                _suppressedVks.Clear();
                            }

                            PostToCaller(OnStateChanged);
                            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
                        }

                        if (_enabled && (_enableRepeat || _enableDrop || _enableNearby) && !IsKeyDown(VkShift))
                        {
                            if (TrySelectPrankOnHit((Keys)hookData.vkCode, out PrankMode mode, out Keys nearbyKey))
                            {
                                bool isExtended = (hookData.flags & LlkhfExtended) != 0;
                                ushort vk = (ushort)hookData.vkCode;
                                ushort scan = (ushort)hookData.scanCode;

                                if (mode == PrankMode.Repeat)
                                {
                                    PostToCaller(() =>
                                    {
                                        if (!IsRunning)
                                        {
                                            return;
                                        }

                                        SendKeyPress(vk, scan, isExtended);
                                        OnStateChanged();
                                    });
                                }
                                else if (mode == PrankMode.Drop)
                                {
                                    _suppressedVks.Add(hookData.vkCode);
                                    PostToCaller(OnStateChanged);
                                    return (IntPtr)1;
                                }
                                else if (mode == PrankMode.Nearby)
                                {
                                    _suppressedVks.Add(hookData.vkCode);
                                    ushort nearbyVk = (ushort)nearbyKey;
                                    ushort nearbyScan = (ushort)MapVirtualKeyEx(nearbyVk, MapVkVkToVsc, layout);
                                    PostToCaller(() =>
                                    {
                                        if (!IsRunning)
                                        {
                                            return;
                                        }

                                        SendKeyPress(nearbyVk, nearbyScan, false);
                                        OnStateChanged();
                                    });
                                    return (IntPtr)1;
                                }
                            }
                            else
                            {
                                PostToCaller(OnStateChanged);
                            }
                        }
                    }
                }
            }
        }

        return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private bool TrySelectPrankOnHit(Keys key, out PrankMode selectedMode, out Keys nearbyKey)
    {
        selectedMode = PrankMode.Repeat;
        nearbyKey = Keys.None;

        bool repeat = _enableRepeat;
        bool drop = _enableDrop;
        bool nearby = _enableNearby;

        int enabledCount = (repeat ? 1 : 0) + (drop ? 1 : 0) + (nearby ? 1 : 0);
        if (enabledCount == 0)
        {
            return false;
        }

        lock (_stateLock)
        {
            _keysTyped++;
            if (_keysTyped < _nextThreshold)
            {
                return false;
            }

            int pick = _random.Next(enabledCount);
            PrankMode chosen = PrankMode.Repeat;
            int idx = 0;
            if (repeat)
            {
                if (idx == pick) chosen = PrankMode.Repeat;
                idx++;
            }
            if (drop)
            {
                if (idx == pick) chosen = PrankMode.Drop;
                idx++;
            }
            if (nearby)
            {
                if (idx == pick) chosen = PrankMode.Nearby;
            }

            if (chosen == PrankMode.Nearby)
            {
                if (NearbyKeyMap.TryGetValue(key, out Keys[]? neighbors) && neighbors.Length > 0)
                {
                    nearbyKey = neighbors[_random.Next(neighbors.Length)];
                }
                else if (repeat && drop)
                {
                    chosen = _random.Next(2) == 0 ? PrankMode.Repeat : PrankMode.Drop;
                }
                else if (repeat)
                {
                    chosen = PrankMode.Repeat;
                }
                else if (drop)
                {
                    chosen = PrankMode.Drop;
                }
                else
                {
                    // No valid nearby key for this character; keep the counter armed for the next eligible key.
                    _keysTyped = _nextThreshold;
                    return false;
                }
            }

            _keysTyped = 0;
            RollNextThresholdLocked();

            selectedMode = chosen;
            _totalPranks++;
            _lastPrankSummary = chosen switch
            {
                PrankMode.Repeat => $"Repeat '{key}'",
                PrankMode.Drop => $"Drop '{key}'",
                PrankMode.Nearby => $"Swap '{key}' -> '{nearbyKey}'",
                _ => "-"
            };
            return true;
        }
    }

    private void PostToCaller(Action action)
    {
        if (_syncContext != null)
        {
            _syncContext.Post(_ => action(), null);
        }
        else
        {
            ThreadPool.QueueUserWorkItem(_ => action());
        }
    }

    private void OnStateChanged()
    {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool TryMatchTogglePhrase(char ch)
    {
        char lower = char.ToLowerInvariant(ch);
        if (lower == TogglePhrase[_toggleMatchLength])
        {
            _toggleMatchLength++;
            if (_toggleMatchLength == TogglePhrase.Length)
            {
                _toggleMatchLength = 0;
                return true;
            }

            return false;
        }

        _toggleMatchLength = lower == TogglePhrase[0] ? 1 : 0;
        return false;
    }

    private static bool IsNonShiftModifierHeld()
    {
        return IsKeyDown(VkControl)
            || IsKeyDown(VkMenu)
            || IsKeyDown(VkLWin)
            || IsKeyDown(VkRWin);
    }

    private static bool IsKeyDown(int virtualKey)
    {
        return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
    }

    private static bool IsRegularCharacterKey(uint vkCode, out IntPtr keyboardLayout, out char ch)
    {
        ch = '\0';
        IntPtr foregroundWindow = GetForegroundWindow();
        uint threadId = foregroundWindow != IntPtr.Zero
            ? GetWindowThreadProcessId(foregroundWindow, out _)
            : 0;
        keyboardLayout = GetKeyboardLayout(threadId);

        uint mapped = MapVirtualKeyEx(vkCode, MapVkVkToChar, keyboardLayout);
        if (mapped == 0 || (mapped & 0x80000000u) != 0)
        {
            return false;
        }

        ch = (char)(mapped & 0xFFFF);
        return !char.IsControl(ch);
    }

    private static void SendKeyPress(ushort vkCode, ushort scanCode, bool isExtended)
    {
        uint baseFlags = isExtended ? KeyEventFExtendedKey : 0u;

        INPUT[] inputs = new INPUT[]
        {
            new INPUT
            {
                type = InputKeyboard,
                union = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = vkCode,
                        wScan = scanCode,
                        dwFlags = baseFlags,
                        time = 0,
                        dwExtraInfo = MagicExtraInfo
                    }
                }
            },
            new INPUT
            {
                type = InputKeyboard,
                union = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = vkCode,
                        wScan = scanCode,
                        dwFlags = baseFlags | KeyEventFKeyUp,
                        time = 0,
                        dwExtraInfo = MagicExtraInfo
                    }
                }
            }
        };

        _ = SendInput((uint)inputs.Length, inputs, InputSize);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KbdLlHookStruct
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion union;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public MOUSEINPUT mi;

        [FieldOffset(0)]
        public KEYBDINPUT ki;

        [FieldOffset(0)]
        public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint idThread);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKeyEx(uint uCode, uint uMapType, IntPtr dwhkl);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
}
