// Aronium Logo Changer: picks an image and installs the LoginLogo plugin into Aronium.
// The plugin DLL is embedded in this exe. C# 5 syntax for the in-box csc.exe.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LogoChanger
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

    class MainForm : Form
    {
        const string ModuleName = "LoginLogo";
        TextBox _aroniumDir;
        PictureBox _preview;
        NumericUpDown _height;
        CheckBox _autoHeight, _restart;
        Label _status;
        string _imagePath;

        public MainForm()
        {
            Text = "Aronium Logo Changer";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(460, 430);
            Font = new Font("Segoe UI", 9f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Controls.Add(new Label { Text = "Aronium folder:", Location = new Point(12, 14), AutoSize = true });
            _aroniumDir = new TextBox { Location = new Point(12, 34), Width = 350, Text = ArgDir() ?? FindAronium() };
            _aroniumDir.Leave += delegate { if (_imagePath == null) ShowCurrent(); };
            Controls.Add(_aroniumDir);
            var browseDir = new Button { Text = "Browse...", Location = new Point(368, 32), Width = 80 };
            browseDir.Click += delegate
            {
                using (var d = new FolderBrowserDialog { SelectedPath = _aroniumDir.Text, Description = "Select the Aronium install folder" })
                    if (d.ShowDialog(this) == DialogResult.OK) _aroniumDir.Text = d.SelectedPath;
            };
            Controls.Add(browseDir);

            var pick = new Button { Text = "Choose logo image...", Location = new Point(12, 72), Width = 436, Height = 30 };
            pick.Click += delegate { PickImage(); };
            Controls.Add(pick);

            _preview = new PictureBox
            {
                Location = new Point(12, 110), Size = new Size(436, 170),
                SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(51, 51, 51)
            };
            Controls.Add(_preview);

            _autoHeight = new CheckBox { Text = "Same size as the original logo", Location = new Point(12, 292), AutoSize = true, Checked = true };
            Controls.Add(_autoHeight);
            Controls.Add(new Label { Text = "Height (px):", Location = new Point(270, 293), AutoSize = true });
            _height = new NumericUpDown { Location = new Point(368, 290), Width = 80, Minimum = 20, Maximum = 400, Value = 120, Enabled = false };
            Controls.Add(_height);
            _autoHeight.CheckedChanged += delegate { _height.Enabled = !_autoHeight.Checked; };

            _restart = new CheckBox { Text = "Restart Aronium after applying", Location = new Point(12, 320), AutoSize = true, Checked = true };
            Controls.Add(_restart);

            var apply = new Button { Text = "Apply logo", Location = new Point(12, 352), Width = 215, Height = 34 };
            apply.Click += delegate { Apply(); };
            Controls.Add(apply);
            var restore = new Button { Text = "Restore original logo", Location = new Point(233, 352), Width = 215, Height = 34 };
            restore.Click += delegate { Restore(); };
            Controls.Add(restore);

            _status = new Label { Location = new Point(12, 396), Size = new Size(436, 30), ForeColor = Color.DimGray };
            Controls.Add(_status);

            ShowCurrent();
        }

        // Optional: AroniumLogoChanger.exe "D:\Path\To\Aronium"
        static string ArgDir()
        {
            var a = Environment.GetCommandLineArgs();
            return a.Length > 1 && File.Exists(Path.Combine(a[1], "Aronium.Pos.exe")) ? a[1].TrimEnd('\\') : null;
        }

        static string FindAronium()
        {
            string[] roots = {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };
            foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
                foreach (var root in roots)
                {
                    try
                    {
                        using (var k = hive.OpenSubKey(root))
                        {
                            if (k == null) continue;
                            foreach (var name in k.GetSubKeyNames())
                                using (var s = k.OpenSubKey(name))
                                {
                                    var dn = s.GetValue("DisplayName") as string;
                                    var loc = s.GetValue("InstallLocation") as string;
                                    if (dn != null && dn.IndexOf("Aronium", StringComparison.OrdinalIgnoreCase) >= 0
                                        && loc != null && File.Exists(Path.Combine(loc, "Aronium.Pos.exe")))
                                        return loc.TrimEnd('\\');
                                }
                        }
                    }
                    catch { }
                }
            foreach (var p in new[] {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Aronium"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Aronium") })
                if (File.Exists(Path.Combine(p, "Aronium.Pos.exe"))) return p;
            return @"C:\Program Files\Aronium";
        }

        string ModuleDir { get { return Path.Combine(_aroniumDir.Text, "Modules", ModuleName); } }

        void ShowCurrent()
        {
            string cur = Path.Combine(ModuleDir, "logo.png");
            if (File.Exists(cur))
            {
                SetPreview(cur);
                _status.Text = "A custom logo is currently installed.";
            }
            else
            {
                ShowOriginalPreview();
                _status.Text = "Aronium's original logo is in use.";
            }
        }

        void ShowOriginalPreview()
        {
            if (_preview.Image != null) { _preview.Image.Dispose(); _preview.Image = null; }
            try { _preview.Image = RenderOriginalLogo(_aroniumDir.Text); }
            catch { /* preview is best-effort */ }
        }

        static string _resolveDir;
        static bool _resolveHooked;

        // Renders Aronium's own vector logo (LogoCircled in themes/shapes.xaml) to a bitmap.
        static Bitmap RenderOriginalLogo(string aroniumDir)
        {
            string pres = Path.Combine(aroniumDir, "Aronium.Pos.Presentation.dll");
            if (!File.Exists(pres)) return null;
            _resolveDir = aroniumDir;
            if (!_resolveHooked)
            {
                _resolveHooked = true;
                AppDomain.CurrentDomain.AssemblyResolve += delegate(object s, ResolveEventArgs e)
                {
                    string f = Path.Combine(_resolveDir, new System.Reflection.AssemblyName(e.Name).Name + ".dll");
                    return File.Exists(f) ? System.Reflection.Assembly.LoadFrom(f) : null;
                };
            }
            System.Reflection.Assembly.LoadFrom(pres);
            var dict = (System.Windows.ResourceDictionary)System.Windows.Application.LoadComponent(
                new Uri("/Aronium.Pos.Presentation;component/themes/shapes.xaml", UriKind.Relative));
            var geo = dict["LogoCircled"] as System.Windows.Media.Geometry;
            if (geo == null) return null;

            var b = geo.Bounds;
            const int size = 300;
            double scale = (size - 20) / Math.Max(b.Width, b.Height);
            var dv = new System.Windows.Media.DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.PushTransform(new System.Windows.Media.TranslateTransform(
                    (size - b.Width * scale) / 2, (size - b.Height * scale) / 2));
                dc.PushTransform(new System.Windows.Media.ScaleTransform(scale, scale));
                dc.PushTransform(new System.Windows.Media.TranslateTransform(-b.X, -b.Y));
                dc.DrawGeometry(new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(0x1C, 0xB5, 0xC9)), null, geo);
            }
            var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(size, size, 96, 96,
                System.Windows.Media.PixelFormats.Pbgra32);
            rtb.Render(dv);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
            using (var ms = new MemoryStream())
            {
                enc.Save(ms);
                ms.Position = 0;
                using (var img = Image.FromStream(ms)) return new Bitmap(img);
            }
        }

        void SetPreview(string file)
        {
            // Load via a copy so the file isn't locked.
            using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read))
            using (var img = Image.FromStream(fs))
            {
                if (_preview.Image != null) _preview.Image.Dispose();
                _preview.Image = new Bitmap(img);
            }
        }

        void PickImage()
        {
            using (var d = new System.Windows.Forms.OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*", Title = "Choose your logo" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try { SetPreview(d.FileName); _imagePath = d.FileName; _status.Text = "Ready: " + Path.GetFileName(d.FileName); }
                catch (Exception ex) { Error("Could not open that image: " + ex.Message); }
            }
        }

        bool CheckAronium()
        {
            if (File.Exists(Path.Combine(_aroniumDir.Text, "Aronium.Pos.exe"))) return true;
            Error("Aronium.Pos.exe was not found in that folder. Choose the Aronium install folder.");
            return false;
        }

        bool StopAronium()
        {
            string exe = Path.GetFullPath(Path.Combine(_aroniumDir.Text, "Aronium.Pos.exe"));
            var procs = Array.FindAll(Process.GetProcessesByName("Aronium.Pos"), delegate(Process p)
            {
                try { return string.Equals(Path.GetFullPath(p.MainModule.FileName), exe, StringComparison.OrdinalIgnoreCase); }
                catch { return true; } // can't inspect: assume it's ours
            });
            if (procs.Length == 0) return false;
            if (MessageBox.Show(this, "Aronium is running and will be closed. Make sure no sale is in progress.\n\nContinue?",
                    Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
                throw new OperationCanceledException();
            foreach (var p in procs) { try { p.CloseMainWindow(); if (!p.WaitForExit(5000)) p.Kill(); p.WaitForExit(5000); } catch { } }
            return true;
        }

        void StartAronium()
        {
            try { Process.Start(new ProcessStartInfo(Path.Combine(_aroniumDir.Text, "Aronium.Pos.exe")) { WorkingDirectory = _aroniumDir.Text }); }
            catch (Exception ex) { Error("Could not start Aronium: " + ex.Message); }
        }

        void Apply()
        {
            if (_imagePath == null) { Error("Choose a logo image first."); return; }
            if (!CheckAronium()) return;
            try
            {
                bool wasRunning = StopAronium();
                Directory.CreateDirectory(ModuleDir);

                using (var res = typeof(MainForm).Assembly.GetManifestResourceStream("LoginLogo.dll"))
                using (var outp = File.Create(Path.Combine(ModuleDir, "LoginLogo.dll")))
                    res.CopyTo(outp);

                // Always store as PNG, whatever the source format.
                string tmp = Path.Combine(ModuleDir, "logo.tmp");
                using (var fs = new FileStream(_imagePath, FileMode.Open, FileAccess.Read))
                using (var img = Image.FromStream(fs))
                    img.Save(tmp, System.Drawing.Imaging.ImageFormat.Png);
                string dest = Path.Combine(ModuleDir, "logo.png");
                if (File.Exists(dest)) File.Delete(dest);
                File.Move(tmp, dest);

                string hfile = Path.Combine(ModuleDir, "logo-height.txt");
                if (_autoHeight.Checked) { if (File.Exists(hfile)) File.Delete(hfile); }
                else File.WriteAllText(hfile, ((int)_height.Value).ToString());

                _status.Text = "Logo applied.";
                if (_restart.Checked || wasRunning) StartAronium();
                else MessageBox.Show(this, "Logo applied. It will show the next time Aronium starts.", Text);
            }
            catch (OperationCanceledException) { }
            catch (UnauthorizedAccessException) { Error("Access denied. Run this program as administrator."); }
            catch (Exception ex) { Error("Failed: " + ex.Message); }
        }

        void Restore()
        {
            if (!CheckAronium()) return;
            if (!Directory.Exists(ModuleDir)) { _status.Text = "Original logo is already in use."; return; }
            try
            {
                bool wasRunning = StopAronium();
                Directory.Delete(ModuleDir, true);
                _imagePath = null;
                ShowOriginalPreview();
                _status.Text = "Original logo restored.";
                if (_restart.Checked || wasRunning) StartAronium();
            }
            catch (OperationCanceledException) { }
            catch (UnauthorizedAccessException) { Error("Access denied. Run this program as administrator."); }
            catch (Exception ex) { Error("Failed: " + ex.Message); }
        }

        void Error(string msg)
        {
            _status.Text = msg;
            MessageBox.Show(this, msg, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
