using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

class Program
{
    [DllImport("user32.dll")]
    static extern bool SetCursorPos(int X, int Y);

    [DllImport("user32.dll")]
    static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, int dwExtraInfo);

    [DllImport("user32.dll")]
    static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    static extern bool OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll")]
    static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    static extern bool EmptyClipboard();

    [DllImport("user32.dll")]
    static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

    [DllImport("kernel32.dll")]
    static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

    [DllImport("kernel32.dll")]
    static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll")]
    static extern bool GlobalUnlock(IntPtr hMem);

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X; public int Y; }

    const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    const uint MOUSEEVENTF_LEFTUP = 0x0004;
    const int SW_MAXIMIZE = 3;

    static void Main()
    {
        bool calibrationMode = false;

        if (calibrationMode)
        {
            Console.WriteLine("Режим поиска координат! Наводите мышь на нужные кнопки в ВК.");
            Console.WriteLine("Нажмите Ctrl+C в консоли, чтобы остановить.\n");
            while (true)
            {
                GetCursorPos(out POINT p);
                Console.Write($"\rТекущие координаты: X = {p.X}, Y = {p.Y}      ");
                Thread.Sleep(100);
            }
        }

        string browserExe = "chrome.exe"; 
        
        string vkProfileUrl = "https://vk.com"; 

        DateTime targetTime = new DateTime(2026, 12, 3, 17, 25, 0); 

        int profileBtnX = 145, profileBtnY = 161;
        int avatarX = 350, avatarY = 387;
        int updateBtnX = 350, updateBtnY = 556;
        int selectFileX = 624, selectFileY = 455;
        int saveCropX = 669, saveCropY = 892;
        int checkbox1X = 550, checkbox1Y = 675;
        int checkbox2X = 550, checkbox2Y = 703;
        int saveMiniX = 667, saveMiniY = 788;

        string imagePath = "";
        while (true)
        {
            Console.Write("Введите путь к картинке (или перетащите файл сюда) и нажмите Enter:\n> ");
            string? input = Console.ReadLine();

            if (!string.IsNullOrWhiteSpace(input))
            {
                imagePath = input.Trim().Trim('"');
                if (File.Exists(imagePath))
                {
                    Console.WriteLine($"Файл найден: {Path.GetFileName(imagePath)}\n");
                    break;
                }
            }
            Console.WriteLine("Ошибка: файл не найден по указанному пути. Попробуйте еще раз.\n");
        }

        Console.WriteLine($"Ждем наступления: {targetTime}...");
        while (DateTime.Now < targetTime)
        {
            Thread.Sleep(1000);
        }

        Console.WriteLine("Время пришло! Открываю новое окно браузера с профилем ВК...");
        OpenNewBrowserWindow(browserExe, vkProfileUrl);
        
        Thread.Sleep(4000); 

        ShowWindow(GetForegroundWindow(), SW_MAXIMIZE);
        Thread.Sleep(500);

        Console.WriteLine("Выполняю клики...");

        Click(profileBtnX, profileBtnY);
        Thread.Sleep(2000);

        Click(avatarX, avatarY);
        Thread.Sleep(2000);

        Click(updateBtnX, updateBtnY);
        Thread.Sleep(2000);

        Click(selectFileX, selectFileY);
        Thread.Sleep(2000);

        SetClipboardText(imagePath);
        Thread.Sleep(200);
        PressCtrlV();
        Thread.Sleep(500);
        PressEnter();
        Thread.Sleep(1500);

        Click(saveCropX, saveCropY);
        Thread.Sleep(2000);

        Click(checkbox1X, checkbox1Y);
        Thread.Sleep(400);

        Click(checkbox2X, checkbox2Y);
        Thread.Sleep(400);

        Click(saveMiniX, saveMiniY);

        Console.WriteLine("Готово! Аватарка обновлена без публикации поста.");
    }

    static void OpenNewBrowserWindow(string browserExe, string url)
    {
        try
        {
            string arg = browserExe.ToLower().Contains("firefox") 
                ? $"-new-window \"{url}\"" 
                : $"--new-window \"{url}\"";

            Process.Start(new ProcessStartInfo
            {
                FileName = browserExe,
                Arguments = arg,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Не удалось запустить {browserExe}: {ex.Message}");
            Console.WriteLine("Пробую открыть ссылку в браузере по умолчанию...");
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
    }

    static void Click(int x, int y)
    {
        SetCursorPos(x, y);
        Thread.Sleep(100);
        mouse_event(MOUSEEVENTF_LEFTDOWN, x, y, 0, 0);
        Thread.Sleep(50);
        mouse_event(MOUSEEVENTF_LEFTUP, x, y, 0, 0);
    }

    static void PressCtrlV()
    {
        keybd_event(0x11, 0, 0, 0);
        keybd_event(0x56, 0, 0, 0);
        Thread.Sleep(50);
        keybd_event(0x56, 0, 2, 0);
        keybd_event(0x11, 0, 2, 0);
    }

    static void PressEnter()
    {
        keybd_event(0x0D, 0, 0, 0);
        Thread.Sleep(50);
        keybd_event(0x0D, 0, 2, 0);
    }

    static void SetClipboardText(string text)
    {
        OpenClipboard(IntPtr.Zero);
        EmptyClipboard();
        byte[] bytes = Encoding.Unicode.GetBytes(text + "\0");
        IntPtr hGlobal = GlobalAlloc(0x0042, (UIntPtr)bytes.Length);
        IntPtr target = GlobalLock(hGlobal);
        Marshal.Copy(bytes, 0, target, bytes.Length);
        GlobalUnlock(hGlobal);
        SetClipboardData(13, hGlobal);
        CloseClipboard();
    }
}