using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VkAvatarChanger
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class AppConfig
    {
        public string BrowserExe { get; set; } = "chrome.exe";
        public string VkProfileUrl { get; set; } = "https://vk.com";
        public string ImagePath { get; set; } = "";
        public int ProfileBtnX { get; set; } = 145;
        public int ProfileBtnY { get; set; } = 161;
        public int AvatarX { get; set; } = 350;
        public int AvatarY { get; set; } = 387;
        public int UpdateBtnX { get; set; } = 350;
        public int UpdateBtnY { get; set; } = 556;
        public int SelectFileX { get; set; } = 624;
        public int SelectFileY { get; set; } = 455;
        public int SaveCropX { get; set; } = 669;
        public int SaveCropY { get; set; } = 892;
        public int Checkbox1X { get; set; } = 550;
        public int Checkbox1Y { get; set; } = 675;
        public int Checkbox2X { get; set; } = 550;
        public int Checkbox2Y { get; set; } = 703;
        public int SaveMiniX { get; set; } = 667;
        public int SaveMiniY { get; set; } = 788;
    }

    public class MainForm : Form
    {
        [DllImport("user32.dll")] static extern bool SetCursorPos(int X, int Y);
        [DllImport("user32.dll")] static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, int dwExtraInfo);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")] static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr hWndNewOwner);
        [DllImport("user32.dll")] static extern bool CloseClipboard();
        [DllImport("user32.dll")] static extern bool EmptyClipboard();
        [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr hMem);
        [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr hMem);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        const uint MOUSEEVENTF_LEFTUP = 0x0004;
        const int SW_MAXIMIZE = 3;
        const string ConfigFile = "config.json";

        private static readonly string[] steps = {
            "1. Кнопка профиля",
            "2. Аватарка",
            "3. Обновить фото",
            "4. Выбрать файл",
            "5. Сохранить область",
            "6. Чекбокс 1",
            "7. Чекбокс 2",
            "8. Сохранить миниатюру"
        };

        private RadioButton rbWorkMode = null!;
        private RadioButton rbCalibrationMode = null!;
        private Panel pnlWork = null!;
        private Panel pnlCalibration = null!;

        private TextBox txtBrowser = null!;
        private TextBox txtUrl = null!;
        private TextBox txtImagePath = null!;
        private DateTimePicker dtpTargetTime = null!;
        private Button btnStart = null!;
        private Button btnCancel = null!;
        private Label lblStatus = null!;

        private Dictionary<string, (NumericUpDown X, NumericUpDown Y)> coordInputs = new();

        private System.Windows.Forms.Timer calibrationTimer = null!;
        private Label lblLiveCoords = null!;
        private CheckBox chkTopMost = null!;
        private ComboBox cmbQuickAssign = null!;

        private CancellationTokenSource? cts;

        public MainForm()
        {
            Text = "Автосмена аватарки ВК";
            Size = new Size(540, 620);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            InitUI();
            LoadConfig();
        }

        private void InitUI()
        {
            GroupBox gbMode = new GroupBox { Text = "Режим работы", Location = new Point(12, 10), Size = new Size(500, 55) };
            rbWorkMode = new RadioButton { Text = "Рабочий режим (Автокликер)", Location = new Point(15, 22), AutoSize = true, Checked = true };
            rbCalibrationMode = new RadioButton { Text = "Режим поиска координат (Калибровка)", Location = new Point(230, 22), AutoSize = true };

            rbWorkMode.CheckedChanged += ModeChanged;
            rbCalibrationMode.CheckedChanged += ModeChanged;

            gbMode.Controls.Add(rbWorkMode);
            gbMode.Controls.Add(rbCalibrationMode);
            Controls.Add(gbMode);

            pnlWork = new Panel { Location = new Point(12, 70), Size = new Size(500, 500) };
            Controls.Add(pnlWork);

            int y = 5;
            pnlWork.Controls.Add(new Label { Text = "Браузер (.exe):", Location = new Point(5, y + 3), AutoSize = true });
            txtBrowser = new TextBox { Location = new Point(120, y), Width = 140 };
            pnlWork.Controls.Add(txtBrowser);

            pnlWork.Controls.Add(new Label { Text = "Ссылка ВК:", Location = new Point(270, y + 3), AutoSize = true });
            txtUrl = new TextBox { Location = new Point(345, y), Width = 150 };
            pnlWork.Controls.Add(txtUrl);

            y += 35;
            pnlWork.Controls.Add(new Label { Text = "Картинка:", Location = new Point(5, y + 3), AutoSize = true });
            txtImagePath = new TextBox { Location = new Point(120, y), Width = 290 };
            Button btnBrowse = new Button { Text = "Обзор...", Location = new Point(415, y - 1), Width = 80 };
            btnBrowse.Click += (s, e) =>
            {
                using OpenFileDialog ofd = new OpenFileDialog { Filter = "Изображения|*.jpg;*.jpeg;*.png;*.webp|Все файлы|*.*" };
                if (ofd.ShowDialog() == DialogResult.OK) txtImagePath.Text = ofd.FileName;
            };
            pnlWork.Controls.Add(txtImagePath);
            pnlWork.Controls.Add(btnBrowse);

            y += 35;
            pnlWork.Controls.Add(new Label { Text = "Время запуска:", Location = new Point(5, y + 3), AutoSize = true });
            dtpTargetTime = new DateTimePicker
            {
                Location = new Point(120, y),
                Width = 200,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy HH:mm:ss",
                Value = DateTime.Now.AddMinutes(1)
            };
            pnlWork.Controls.Add(dtpTargetTime);

            y += 40;
            GroupBox gbCoords = new GroupBox { Text = "Координаты нажатий (X / Y)", Location = new Point(0, y), Size = new Size(495, 275) };
            pnlWork.Controls.Add(gbCoords);

            for (int i = 0; i < steps.Length; i++)
            {
                int rowY = 25 + i * 30;
                gbCoords.Controls.Add(new Label { Text = steps[i], Location = new Point(15, rowY + 3), Width = 180 });

                gbCoords.Controls.Add(new Label { Text = "X:", Location = new Point(205, rowY + 3), AutoSize = true });
                NumericUpDown numX = new NumericUpDown { Location = new Point(225, rowY), Width = 75, Maximum = 10000, Minimum = -10000 };

                gbCoords.Controls.Add(new Label { Text = "Y:", Location = new Point(315, rowY + 3), AutoSize = true });
                NumericUpDown numY = new NumericUpDown { Location = new Point(335, rowY), Width = 75, Maximum = 10000, Minimum = -10000 };

                gbCoords.Controls.Add(numX);
                gbCoords.Controls.Add(numY);
                coordInputs[steps[i]] = (numX, numY);
            }

            y += 285;
            btnStart = new Button { Text = "Запустить ожидание", Location = new Point(0, y), Size = new Size(200, 38), BackColor = Color.LightGreen };
            btnStart.Click += BtnStart_Click;

            btnCancel = new Button { Text = "Отмена", Location = new Point(210, y), Size = new Size(110, 38), Enabled = false };
            btnCancel.Click += (s, e) => cts?.Cancel();

            Button btnSave = new Button { Text = "Сохранить настройки", Location = new Point(330, y), Size = new Size(165, 38) };
            btnSave.Click += (s, e) => { SaveConfig(); MessageBox.Show("Настройки сохранены!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information); };

            pnlWork.Controls.Add(btnStart);
            pnlWork.Controls.Add(btnCancel);
            pnlWork.Controls.Add(btnSave);

            y += 45;
            lblStatus = new Label { Text = "Готов к работе.", Location = new Point(0, y), Size = new Size(495, 40), Font = new Font(Font, FontStyle.Bold) };
            pnlWork.Controls.Add(lblStatus);

            pnlCalibration = new Panel { Location = new Point(12, 70), Size = new Size(500, 500), Visible = false };
            Controls.Add(pnlCalibration);

            lblLiveCoords = new Label
            {
                Text = "X = 0, Y = 0",
                Location = new Point(10, 20),
                Size = new Size(480, 60),
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlCalibration.Controls.Add(lblLiveCoords);

            chkTopMost = new CheckBox
            {
                Text = "Держать окно поверх всех окон (удобно при наведении на браузер)",
                Location = new Point(20, 95),
                AutoSize = true,
                Checked = true
            };
            chkTopMost.CheckedChanged += (s, e) => TopMost = chkTopMost.Checked;
            pnlCalibration.Controls.Add(chkTopMost);

            GroupBox gbQuick = new GroupBox { Text = "Быстрая запись координат по клавише F2", Location = new Point(10, 135), Size = new Size(480, 120) };
            pnlCalibration.Controls.Add(gbQuick);

            gbQuick.Controls.Add(new Label { Text = "Выберите шаг, наведите мышь на кнопку в ВК и нажмите F2:", Location = new Point(15, 28), AutoSize = true });

            cmbQuickAssign = new ComboBox { Location = new Point(15, 55), Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbQuickAssign.Items.AddRange(steps);
            cmbQuickAssign.SelectedIndex = 0;
            gbQuick.Controls.Add(cmbQuickAssign);

            Button btnCaptureNow = new Button { Text = "Записать (F2)", Location = new Point(345, 53), Width = 115, Height = 27 };
            btnCaptureNow.Click += (s, e) => CaptureCurrentCoord();
            gbQuick.Controls.Add(btnCaptureNow);

            KeyPreview = true;
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F2 && rbCalibrationMode.Checked)
                {
                    CaptureCurrentCoord();
                }
            };

            calibrationTimer = new System.Windows.Forms.Timer { Interval = 50 };
            calibrationTimer.Tick += (s, e) =>
            {
                GetCursorPos(out POINT p);
                lblLiveCoords.Text = $"X = {p.X},   Y = {p.Y}";
            };
        }

        private void ModeChanged(object? sender, EventArgs e)
        {
            if (rbCalibrationMode.Checked)
            {
                pnlWork.Visible = false;
                pnlCalibration.Visible = true;
                TopMost = chkTopMost.Checked;
                calibrationTimer.Start();
            }
            else
            {
                calibrationTimer.Stop();
                TopMost = false;
                pnlCalibration.Visible = false;
                pnlWork.Visible = true;
            }
        }

        private void CaptureCurrentCoord()
        {
            if (cmbQuickAssign.SelectedItem is not string selectedStep) return;
            GetCursorPos(out POINT p);
            coordInputs[selectedStep].X.Value = p.X;
            coordInputs[selectedStep].Y.Value = p.Y;
            SaveConfig();
            if (cmbQuickAssign.SelectedIndex < cmbQuickAssign.Items.Count - 1)
                cmbQuickAssign.SelectedIndex++;
            System.Media.SystemSounds.Beep.Play();
        }

        private async void BtnStart_Click(object? sender, EventArgs e)
        {
            string imagePath = txtImagePath.Text.Trim().Trim('"');
            if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath))
            {
                MessageBox.Show("Укажите существующий файл картинки!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveConfig();
            cts = new CancellationTokenSource();
            SetControlsEnabled(false);

            DateTime targetTime = dtpTargetTime.Value;
            string browserExe = txtBrowser.Text.Trim();
            string vkProfileUrl = txtUrl.Text.Trim();
            var c = GetCoordsFromUI();

            try
            {
                while (DateTime.Now < targetTime)
                {
                    TimeSpan left = targetTime - DateTime.Now;
                    lblStatus.Text = $"Ожидание запуска... Осталось: {left:hh\\:mm\\:ss}";
                    await Task.Delay(500, cts.Token);
                }

                lblStatus.Text = "Открываю браузер...";
                OpenNewBrowserWindow(browserExe, vkProfileUrl);
                await Task.Delay(4000, cts.Token);
                ShowWindow(GetForegroundWindow(), SW_MAXIMIZE);
                await Task.Delay(500, cts.Token);

                lblStatus.Text = "Выполняю клики...";
                await Task.Run(async () =>
                {
                    ClickAt(c.ProfileBtnX, c.ProfileBtnY);
                    await Task.Delay(2000, cts.Token);
                    ClickAt(c.AvatarX, c.AvatarY);
                    await Task.Delay(2000, cts.Token);
                    ClickAt(c.UpdateBtnX, c.UpdateBtnY);
                    await Task.Delay(2000, cts.Token);
                    ClickAt(c.SelectFileX, c.SelectFileY);
                    await Task.Delay(2000, cts.Token);

                    Invoke(new Action(() => SetClipboardText(imagePath)));
                    await Task.Delay(200, cts.Token);
                    PressCtrlV();
                    await Task.Delay(500, cts.Token);
                    PressEnter();
                    await Task.Delay(1500, cts.Token);

                    ClickAt(c.SaveCropX, c.SaveCropY);
                    await Task.Delay(2000, cts.Token);
                    ClickAt(c.Checkbox1X, c.Checkbox1Y);
                    await Task.Delay(400, cts.Token);
                    ClickAt(c.Checkbox2X, c.Checkbox2Y);
                    await Task.Delay(400, cts.Token);
                    ClickAt(c.SaveMiniX, c.SaveMiniY);
                }, cts.Token);

                lblStatus.Text = "Готово! Аватарка успешно обновлена.";
            }
            catch (TaskCanceledException)
            {
                lblStatus.Text = "Выполнение отменено пользователем.";
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Ошибка: {ex.Message}";
            }
            finally
            {
                SetControlsEnabled(true);
            }
        }

        private void SetControlsEnabled(bool enabled)
        {
            btnStart.Enabled = enabled;
            btnCancel.Enabled = !enabled;
            rbWorkMode.Enabled = enabled;
            rbCalibrationMode.Enabled = enabled;
        }

        private AppConfig GetCoordsFromUI()
        {
            return new AppConfig
            {
                BrowserExe = txtBrowser.Text.Trim(),
                VkProfileUrl = txtUrl.Text.Trim(),
                ImagePath = txtImagePath.Text.Trim(),
                ProfileBtnX = (int)coordInputs["1. Кнопка профиля"].X.Value,
                ProfileBtnY = (int)coordInputs["1. Кнопка профиля"].Y.Value,
                AvatarX = (int)coordInputs["2. Аватарка"].X.Value,
                AvatarY = (int)coordInputs["2. Аватарка"].Y.Value,
                UpdateBtnX = (int)coordInputs["3. Обновить фото"].X.Value,
                UpdateBtnY = (int)coordInputs["3. Обновить фото"].Y.Value,
                SelectFileX = (int)coordInputs["4. Выбрать файл"].X.Value,
                SelectFileY = (int)coordInputs["4. Выбрать файл"].Y.Value,
                SaveCropX = (int)coordInputs["5. Сохранить область"].X.Value,
                SaveCropY = (int)coordInputs["5. Сохранить область"].Y.Value,
                Checkbox1X = (int)coordInputs["6. Чекбокс 1"].X.Value,
                Checkbox1Y = (int)coordInputs["6. Чекбокс 1"].Y.Value,
                Checkbox2X = (int)coordInputs["7. Чекбокс 2"].X.Value,
                Checkbox2Y = (int)coordInputs["7. Чекбокс 2"].Y.Value,
                SaveMiniX = (int)coordInputs["8. Сохранить миниатюру"].X.Value,
                SaveMiniY = (int)coordInputs["8. Сохранить миниатюру"].Y.Value,
            };
        }

        private void SaveConfig()
        {
            var cfg = GetCoordsFromUI();
            File.WriteAllText(ConfigFile, JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true }));
        }

        private void LoadConfig()
        {
            AppConfig cfg = File.Exists(ConfigFile)
                ? JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigFile)) ?? new AppConfig()
                : new AppConfig();

            txtBrowser.Text = cfg.BrowserExe;
            txtUrl.Text = cfg.VkProfileUrl;
            txtImagePath.Text = cfg.ImagePath;

            coordInputs["1. Кнопка профиля"].X.Value = cfg.ProfileBtnX;
            coordInputs["1. Кнопка профиля"].Y.Value = cfg.ProfileBtnY;
            coordInputs["2. Аватарка"].X.Value = cfg.AvatarX;
            coordInputs["2. Аватарка"].Y.Value = cfg.AvatarY;
            coordInputs["3. Обновить фото"].X.Value = cfg.UpdateBtnX;
            coordInputs["3. Обновить фото"].Y.Value = cfg.UpdateBtnY;
            coordInputs["4. Выбрать файл"].X.Value = cfg.SelectFileX;
            coordInputs["4. Выбрать файл"].Y.Value = cfg.SelectFileY;
            coordInputs["5. Сохранить область"].X.Value = cfg.SaveCropX;
            coordInputs["5. Сохранить область"].Y.Value = cfg.SaveCropY;
            coordInputs["6. Чекбокс 1"].X.Value = cfg.Checkbox1X;
            coordInputs["6. Чекбокс 1"].Y.Value = cfg.Checkbox1Y;
            coordInputs["7. Чекбокс 2"].X.Value = cfg.Checkbox2X;
            coordInputs["7. Чекбокс 2"].Y.Value = cfg.Checkbox2Y;
            coordInputs["8. Сохранить миниатюру"].X.Value = cfg.SaveMiniX;
            coordInputs["8. Сохранить миниатюру"].Y.Value = cfg.SaveMiniY;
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
            catch
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }

        static void ClickAt(int x, int y)
        {
            SetCursorPos(x, y);
            Thread.Sleep(100);
            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
            Thread.Sleep(50);
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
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
}