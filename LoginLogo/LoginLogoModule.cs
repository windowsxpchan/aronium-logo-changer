// Aronium plugin: replaces the Aronium logo on the login screen with logo.png
// placed next to this DLL. C# 5 syntax so it builds with the in-box csc.exe.
// Diagnostics go to %LOCALAPPDATA%\Aronium\Log\LoginLogo.log
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Aronium.Modularity;

namespace LoginLogo
{
    [Module(Name = "LoginLogo")]
    public class LoginLogoModule : IModule
    {
        private static ImageSource _logo;

        internal static void Log(string msg)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Aronium", "Log");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "LoginLogo.log"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + " " + msg + Environment.NewLine);
            }
            catch { }
        }

        public void Initialize()
        {
            Log("Initialize called");
            try
            {
                string dir = Path.GetDirectoryName(typeof(LoginLogoModule).Assembly.Location);
                string file = Path.Combine(dir, "logo.png");
                if (!File.Exists(file)) { Log("logo.png not found: " + file); return; }

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad; // don't lock the file
                bmp.UriSource = new Uri(file, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                _logo = bmp;

                Action hook = delegate
                {
                    EventManager.RegisterClassHandler(typeof(FrameworkElement),
                        FrameworkElement.LoadedEvent, new RoutedEventHandler(OnLoaded), true);
                    int count = Application.Current == null ? -1 : Application.Current.Windows.Count;
                    Log("Hooked. Open windows: " + count);
                    // Login may already be on screen when modules initialize.
                    if (Application.Current != null)
                        foreach (Window w in Application.Current.Windows) { Log("Window: " + w.GetType().FullName); Scan(w); }
                };

                if (Application.Current != null && !Application.Current.Dispatcher.CheckAccess())
                    Application.Current.Dispatcher.Invoke(hook);
                else
                    hook();
            }
            catch (Exception ex)
            {
                Log("Initialize failed: " + ex);
            }
        }

        private static void OnLoaded(object sender, RoutedEventArgs e)
        {
            var fe = sender as FrameworkElement;
            if (fe == null) return;
            string t = fe.GetType().FullName;
            if (t.IndexOf("Login", StringComparison.OrdinalIgnoreCase) >= 0) { Log("Loaded: " + t); Scan(fe); }
            if (fe.Name == "logoPanel") Replace(fe);
        }

        private static void Scan(DependencyObject node)
        {
            var fe = node as FrameworkElement;
            if (fe != null && fe.Name == "logoPanel") { Replace(fe); return; }
            int n = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < n; i++) Scan(VisualTreeHelper.GetChild(node, i));
        }

        private static void Replace(FrameworkElement panel)
        {
            Log("Found logoPanel: " + panel.GetType().FullName);
            if (panel.Tag as string == "LoginLogo.done") return;
            panel.Tag = "LoginLogo.done";

            // Height: logo-height.txt next to the DLL wins; else original logo's height; else 120px.
            double height = panel.ActualHeight;
            Log("Original logoPanel size: " + panel.ActualWidth + "x" + panel.ActualHeight);
            try
            {
                string cfg = Path.Combine(Path.GetDirectoryName(typeof(LoginLogoModule).Assembly.Location), "logo-height.txt");
                double h;
                if (File.Exists(cfg) && double.TryParse(File.ReadAllText(cfg).Trim(),
                        System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out h) && h > 0)
                    height = h;
            }
            catch { }
            if (double.IsNaN(height) || height <= 0 || height > 400) height = 120;
            Log("Using logo height: " + height);

            var img = new Image
            {
                Source = _logo,
                Stretch = Stretch.Uniform,
                Height = height,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var p = panel as Panel;
            if (p != null) { p.Children.Clear(); p.Children.Add(img); Log("Replaced (Panel)"); return; }
            var cc = panel as ContentControl;
            if (cc != null) { cc.Content = img; Log("Replaced (ContentControl)"); return; }
            var d = panel as Decorator;
            if (d != null) { d.Child = img; Log("Replaced (Decorator)"); return; }
            Log("Unsupported logoPanel type, not replaced");
        }
    }
}
