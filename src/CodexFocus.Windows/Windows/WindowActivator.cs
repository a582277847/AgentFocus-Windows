using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CodexFocus.Windows.Windows;

public sealed record WindowMatch(
    IntPtr Handle,
    string Title,
    string ProcessName,
    int Left,
    int Top,
    int Right,
    int Bottom,
    int ProcessId = 0)
{
    public string Description => string.IsNullOrWhiteSpace(Title)
        ? ProcessName
        : $"{Title} ({ProcessName})";

    public int Area => Math.Max(0, Right - Left) * Math.Max(0, Bottom - Top);
}

public sealed class WindowActivator
{
    private static readonly ConcurrentDictionary<uint, (string Name, long ExpiresTick)> ProcessNameCache = new();
    private const long ProcessCacheTtlMs = 10_000;

    public WindowMatch? FindFirst(IReadOnlyList<string> processNames)
    {
        return FindFirst(processNames, allowTitleMatch: false);
    }

    public WindowMatch? FindFirst(IReadOnlyList<string> keywords, bool allowTitleMatch)
    {
        return WindowMatcher.SelectBest(EnumerateWindows(), keywords, Environment.ProcessId, allowTitleMatch);
    }

    public WindowMatch? FindFirst(IReadOnlyList<WindowMatch> snapshot, IReadOnlyList<string> keywords, bool allowTitleMatch)
    {
        return WindowMatcher.SelectBest(snapshot, keywords, Environment.ProcessId, allowTitleMatch);
    }

    public WindowMatch? FindByHandle(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        return TryCreateWindowMatch(handle);
    }

    public WindowMatch? GetForegroundWindowMatch()
    {
        var handle = NativeMethods.GetForegroundWindow();
        return handle == IntPtr.Zero ? null : TryCreateWindowMatch(handle);
    }

    public IReadOnlyList<WindowMatch> EnumerateSelectableWindows()
    {
        var currentPid = Environment.ProcessId;
        return EnumerateWindows()
            .Where(w => w.ProcessId != currentPid && !string.IsNullOrWhiteSpace(w.Title) && w.Area > 10_000)
            .OrderByDescending(w => w.Title.Contains("抖音", StringComparison.OrdinalIgnoreCase) ||
                                    w.Title.Contains("Douyin", StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(w.ProcessName, "msedge", StringComparison.OrdinalIgnoreCase))
            .ThenBy(w => w.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(w => w.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public bool Activate(WindowMatch match, bool keepTopmost = false)
    {
        var target = match.Handle;
        if (NativeMethods.IsIconic(target))
        {
            NativeMethods.ShowWindow(target, NativeMethods.SwRestore);
        }
        else
        {
            NativeMethods.ShowWindow(target, NativeMethods.SwShow);
        }

        if (NativeMethods.GetForegroundWindow() == target)
        {
            if (keepTopmost)
            {
                SetTopmost(target, true);
            }

            return true;
        }

        // Try direct activation first (succeeds when our app is foreground, without sending Alt
        // which could otherwise focus Edge's window menu and eat the next hotkey like 'U').
        NativeMethods.BringWindowToTop(target);
        NativeMethods.SetForegroundWindow(target);
        if (NativeMethods.GetForegroundWindow() == target)
        {
            if (keepTopmost)
            {
                SetTopmost(target, true);
            }

            return true;
        }

        // Send a silent Alt key tap only when running in background and direct activation was blocked.
        SendAltKeyTap();

        var foreground = NativeMethods.GetForegroundWindow();
        var foregroundThread = foreground != IntPtr.Zero
            ? NativeMethods.GetWindowThreadProcessId(foreground, out _)
            : 0u;
        var targetThread = NativeMethods.GetWindowThreadProcessId(target, out _);
        var currentThread = NativeMethods.GetCurrentThreadId();

        var attachedForeground = false;
        var attachedTarget = false;
        try
        {
            if (foregroundThread != 0 && foregroundThread != currentThread)
            {
                attachedForeground = NativeMethods.AttachThreadInput(currentThread, foregroundThread, true);
            }

            if (targetThread != 0 && targetThread != currentThread && targetThread != foregroundThread)
            {
                attachedTarget = NativeMethods.AttachThreadInput(currentThread, targetThread, true);
            }

            NativeMethods.BringWindowToTop(target);
            NativeMethods.SetForegroundWindow(target);
        }
        finally
        {
            if (attachedTarget)
            {
                NativeMethods.AttachThreadInput(currentThread, targetThread, false);
            }

            if (attachedForeground)
            {
                NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
            }
        }

        if (NativeMethods.GetForegroundWindow() == target)
        {
            if (keepTopmost)
            {
                SetTopmost(target, true);
            }

            return true;
        }

        // Final fallback: briefly pulse HWND_TOPMOST to force Z-order above current window
        NativeMethods.SetWindowPos(
            target,
            NativeMethods.HwndTopMost,
            0,
            0,
            0,
            0,
            NativeMethods.SwpNoMove | NativeMethods.SwpNoSize | NativeMethods.SwpShowWindow);
        if (!keepTopmost)
        {
            NativeMethods.SetWindowPos(
                target,
                NativeMethods.HwndNoTopMost,
                0,
                0,
                0,
                0,
                NativeMethods.SwpNoMove | NativeMethods.SwpNoSize | NativeMethods.SwpShowWindow);
        }

        NativeMethods.BringWindowToTop(target);
        return NativeMethods.SetForegroundWindow(target) || NativeMethods.GetForegroundWindow() == target;
    }

    public bool SetTopmost(IntPtr handle, bool topmost)
    {
        if (handle == IntPtr.Zero)
        {
            return false;
        }

        var insertAfter = topmost ? NativeMethods.HwndTopMost : NativeMethods.HwndNoTopMost;
        return NativeMethods.SetWindowPos(
            handle,
            insertAfter,
            0,
            0,
            0,
            0,
            NativeMethods.SwpNoMove | NativeMethods.SwpNoSize | NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);
    }

    private static void SendAltKeyTap()
    {
        var inputs = new[]
        {
            new NativeMethods.Input
            {
                Type = NativeMethods.InputKeyboard,
                Union = new NativeMethods.InputUnion
                {
                    Keyboard = new NativeMethods.KeyboardInput
                    {
                        Vk = NativeMethods.VkMenu,
                        Flags = NativeMethods.KeyEventExtendedKey
                    }
                }
            },
            new NativeMethods.Input
            {
                Type = NativeMethods.InputKeyboard,
                Union = new NativeMethods.InputUnion
                {
                    Keyboard = new NativeMethods.KeyboardInput
                    {
                        Vk = NativeMethods.VkMenu,
                        Flags = NativeMethods.KeyEventExtendedKey | NativeMethods.KeyEventKeyUp
                    }
                }
            }
        };

        NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>());
    }

    public bool ResizeWindow(WindowMatch match, int width, int height, bool topmost)
    {
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        if (NativeMethods.IsIconic(match.Handle))
        {
            NativeMethods.ShowWindow(match.Handle, NativeMethods.SwRestore);
        }

        var insertAfter = topmost ? NativeMethods.HwndTopMost : NativeMethods.HwndNoTopMost;
        return NativeMethods.SetWindowPos(
            match.Handle,
            insertAfter,
            0,
            0,
            width,
            height,
            NativeMethods.SwpNoMove | NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);
    }

    public bool SendSpaceKey()
    {
        return SendKey(NativeMethods.VkSpace, withAlt: false);
    }

    public bool SendKey(ushort vk, bool withAlt = false)
    {
        var list = new List<NativeMethods.Input>();
        if (withAlt)
        {
            list.Add(new NativeMethods.Input
            {
                Type = NativeMethods.InputKeyboard,
                Union = new NativeMethods.InputUnion
                {
                    Keyboard = new NativeMethods.KeyboardInput
                    {
                        Vk = NativeMethods.VkMenu,
                        Flags = NativeMethods.KeyEventExtendedKey
                    }
                }
            });
        }

        var scan = (ushort)NativeMethods.MapVirtualKeyW(vk, 0);
        list.Add(new NativeMethods.Input
        {
            Type = NativeMethods.InputKeyboard,
            Union = new NativeMethods.InputUnion
            {
                Keyboard = new NativeMethods.KeyboardInput { Vk = vk, Scan = scan }
            }
        });
        list.Add(new NativeMethods.Input
        {
            Type = NativeMethods.InputKeyboard,
            Union = new NativeMethods.InputUnion
            {
                Keyboard = new NativeMethods.KeyboardInput { Vk = vk, Scan = scan, Flags = NativeMethods.KeyEventKeyUp }
            }
        });

        if (withAlt)
        {
            list.Add(new NativeMethods.Input
            {
                Type = NativeMethods.InputKeyboard,
                Union = new NativeMethods.InputUnion
                {
                    Keyboard = new NativeMethods.KeyboardInput
                    {
                        Vk = NativeMethods.VkMenu,
                        Flags = NativeMethods.KeyEventExtendedKey | NativeMethods.KeyEventKeyUp
                    }
                }
            });
        }

        var inputs = list.ToArray();
        return NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>()) == inputs.Length;
    }

    public bool ClickCenter(WindowMatch match)
    {
        if (!NativeMethods.GetWindowRect(match.Handle, out var rect) || rect.Width <= 0 || rect.Height <= 0)
        {
            return false;
        }

        if (!NativeMethods.SetCursorPos(rect.CenterX, rect.CenterY))
        {
            return false;
        }

        var inputs = new[]
        {
            new NativeMethods.Input
            {
                Type = NativeMethods.InputMouse,
                Union = new NativeMethods.InputUnion
                {
                    Mouse = new NativeMethods.MouseInput { Flags = NativeMethods.MouseEventLeftDown }
                }
            },
            new NativeMethods.Input
            {
                Type = NativeMethods.InputMouse,
                Union = new NativeMethods.InputUnion
                {
                    Mouse = new NativeMethods.MouseInput { Flags = NativeMethods.MouseEventLeftUp }
                }
            }
        };

        return NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>()) == inputs.Length;
    }

    public IReadOnlyList<WindowMatch> EnumerateWindows()
    {
        var windows = new List<WindowMatch>();
        NativeMethods.EnumWindows((handle, _) =>
        {
            var match = TryCreateWindowMatch(handle);
            if (match is not null)
            {
                windows.Add(match);
            }

            return true;
        }, IntPtr.Zero);

        return windows;
    }

    private static WindowMatch? TryCreateWindowMatch(IntPtr handle)
    {
        if (!NativeMethods.IsWindowVisible(handle))
        {
            return null;
        }

        var title = GetWindowTitle(handle);
        NativeMethods.GetWindowThreadProcessId(handle, out var processId);
        var processName = TryGetProcessName(processId);
        if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(processName))
        {
            return null;
        }

        if (!NativeMethods.GetWindowRect(handle, out var rect) || rect.Width <= 0 || rect.Height <= 0)
        {
            return null;
        }

        return new WindowMatch(handle, title, processName, rect.Left, rect.Top, rect.Right, rect.Bottom, unchecked((int)processId));
    }

    private static string GetWindowTitle(IntPtr handle)
    {
        var length = NativeMethods.GetWindowTextLengthW(handle);
        if (length <= 0)
        {
            return "";
        }

        var builder = new StringBuilder(length + 1);
        NativeMethods.GetWindowTextW(handle, builder, builder.Capacity);
        return builder.ToString();
    }

    private static string TryGetProcessName(uint processId)
    {
        var now = Environment.TickCount64;
        if (ProcessNameCache.TryGetValue(processId, out var cached) && cached.ExpiresTick > now)
        {
            return cached.Name;
        }

        string name;
        try
        {
            using var process = Process.GetProcessById((int)processId);
            name = process.ProcessName;
        }
        catch (ArgumentException)
        {
            name = "";
        }
        catch (InvalidOperationException)
        {
            name = "";
        }

        if (ProcessNameCache.Count > 512)
        {
            ProcessNameCache.Clear();
        }

        ProcessNameCache[processId] = (name, now + ProcessCacheTtlMs);
        return name;
    }

}

public static class WindowMatcher
{
    public static WindowMatch? SelectBest(IEnumerable<WindowMatch> windows, IReadOnlyList<string> processNames, int currentProcessId)
    {
        return SelectBest(windows, processNames, currentProcessId, allowTitleMatch: false);
    }

    public static WindowMatch? SelectBest(
        IEnumerable<WindowMatch> windows,
        IReadOnlyList<string> keywords,
        int currentProcessId,
        bool allowTitleMatch)
    {
        var list = windows.ToList();
        var exactProcessMatch = list
            .Where(window => IsCandidate(window, keywords, currentProcessId))
            .OrderByDescending(window => window.Area)
            .FirstOrDefault();

        if (exactProcessMatch is not null || !allowTitleMatch)
        {
            return exactProcessMatch;
        }

        return list
            .Where(window => IsTitleCandidate(window, keywords, currentProcessId))
            .OrderBy(window => IsRegularBrowserTitle(window.Title) ? 1 : 0)
            .ThenByDescending(window => window.Area)
            .FirstOrDefault();
    }

    private static bool IsRegularBrowserTitle(string title)
    {
        return (title.Contains("Microsoft", StringComparison.OrdinalIgnoreCase) &&
                title.Contains("Edge", StringComparison.OrdinalIgnoreCase)) ||
               title.Contains("Google Chrome", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsCandidate(WindowMatch window, IReadOnlyList<string> processNames, int currentProcessId)
    {
        if (currentProcessId > 0 && window.ProcessId == currentProcessId)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(window.ProcessName))
        {
            return false;
        }

        return processNames
            .Where(processName => !string.IsNullOrWhiteSpace(processName))
            .Any(processName => ProcessNamesEqual(window.ProcessName, processName));
    }

    public static bool IsTitleCandidate(WindowMatch window, IReadOnlyList<string> keywords, int currentProcessId)
    {
        if (currentProcessId > 0 && window.ProcessId == currentProcessId)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(window.Title))
        {
            return false;
        }

        return keywords
            .Where(keyword => !string.IsNullOrWhiteSpace(keyword))
            .Any(keyword => window.Title.Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static bool ProcessNamesEqual(string actual, string expected)
    {
        return string.Equals(
            NormalizeProcessName(actual),
            NormalizeProcessName(expected),
            StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeProcessName(string value)
    {
        return Path.GetFileNameWithoutExtension(value.Trim());
    }
}
