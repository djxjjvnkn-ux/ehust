using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace EHustV2Desktop
{
    static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();
    }

    static class Program
    {
        private const int PORT = 47262;
        private static HttpListener _listener;
        private static volatile bool _running = true;
        private static Dictionary<string, byte[]> _assets = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        private static string _dataDir;
        private static string _stateFile;
        private static string _profileDir;
        private static readonly object _stateLock = new object();
        private static NotifyIcon _tray;

        [STAThread]
        static void Main(string[] args)
        {
            try { NativeMethods.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\eHUST_v2_20262_SingleInstance", out createdNew))
            {
                string localUrl = "http://127.0.0.1:" + PORT + "/";
                if (!createdNew)
                {
                    LaunchAppWindow(localUrl);
                    return;
                }

                _dataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "eHUST_v2_20262"
                );
                _stateFile = Path.Combine(_dataDir, "user_state.json");
                _profileDir = Path.Combine(_dataDir, "edge_profile");
                Directory.CreateDirectory(_dataDir);
                Directory.CreateDirectory(_profileDir);

                LoadEmbeddedAssets();
                if (!StartServer(localUrl))
                {
                    MessageBox.Show(
                        "Khong the mo cong " + PORT + ". Hay dong cac tien trinh eHUST_v2.exe dang chay va thu lai.",
                        "eHUST v2",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                    return;
                }

                SetupTray(localUrl);
                LaunchAppWindow(localUrl);
                Application.Run();
                Shutdown();
            }
        }

        private static void LoadEmbeddedAssets()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string resName = null;
            string[] names = asm.GetManifestResourceNames();
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i].EndsWith("web_bundle.zip", StringComparison.OrdinalIgnoreCase))
                {
                    resName = names[i];
                    break;
                }
            }
            if (resName == null)
            {
                throw new InvalidOperationException("Missing embedded resource web_bundle.zip");
            }
            using (Stream s = asm.GetManifestResourceStream(resName))
            using (ZipArchive zip = new ZipArchive(s, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string key = "/" + entry.FullName.Replace("\\", "/").TrimStart('/');
                    using (Stream es = entry.Open())
                    using (MemoryStream ms = new MemoryStream())
                    {
                        es.CopyTo(ms);
                        _assets[key] = ms.ToArray();
                    }
                }
            }
        }

        private static bool StartServer(string localUrl)
        {
            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add(localUrl);
                _listener.Start();
                Thread t = new Thread(ListenLoop);
                t.IsBackground = true;
                t.Start();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void ListenLoop()
        {
            while (_running && _listener != null && _listener.IsListening)
            {
                try
                {
                    HttpListenerContext ctx = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem(HandleRequest, ctx);
                }
                catch
                {
                    if (!_running) break;
                }
            }
        }

        private static void HandleRequest(object stateObj)
        {
            HttpListenerContext ctx = (HttpListenerContext)stateObj;
            try
            {
                string path = ctx.Request.Url.AbsolutePath;
                if (string.IsNullOrEmpty(path) || path == "/") path = "/index.html";

                if (path.Equals("/api/state", StringComparison.OrdinalIgnoreCase))
                {
                    HandleStateApi(ctx);
                    return;
                }
                if (path.Equals("/api/lan-info", StringComparison.OrdinalIgnoreCase))
                {
                    string ip = GetLocalIpv4();
                    string json = "{\"localUrl\":\"http://127.0.0.1:" + PORT + "/\",\"lanUrl\":" +
                        (string.IsNullOrEmpty(ip) ? "null" : ("\"http://" + ip + ":" + PORT + "/\"")) + "}";
                    WriteBytes(ctx.Response, Encoding.UTF8.GetBytes(json), "application/json; charset=utf-8");
                    return;
                }

                byte[] payload;
                if (_assets.TryGetValue(path, out payload))
                {
                    WriteBytes(ctx.Response, payload, GetMimeType(path));
                    return;
                }

                ctx.Response.StatusCode = 404;
                WriteBytes(ctx.Response, Encoding.UTF8.GetBytes("Not Found"), "text/plain; charset=utf-8");
            }
            catch
            {
                try { ctx.Response.StatusCode = 500; ctx.Response.Close(); } catch { }
            }
        }

        private static void HandleStateApi(HttpListenerContext ctx)
        {
            if (ctx.Request.HttpMethod.Equals("POST", StringComparison.OrdinalIgnoreCase))
            {
                using (StreamReader sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                {
                    string body = sr.ReadToEnd();
                    lock (_stateLock)
                    {
                        string tmp = _stateFile + ".tmp";
                        File.WriteAllText(tmp, body, Encoding.UTF8);
                        if (File.Exists(_stateFile)) File.Delete(_stateFile);
                        File.Move(tmp, _stateFile);
                    }
                }
                WriteBytes(ctx.Response, Encoding.UTF8.GetBytes("{\"ok\":true}"), "application/json; charset=utf-8");
                return;
            }

            string existing = "{}";
            lock (_stateLock)
            {
                if (File.Exists(_stateFile))
                {
                    existing = File.ReadAllText(_stateFile, Encoding.UTF8);
                }
            }
            WriteBytes(ctx.Response, Encoding.UTF8.GetBytes(existing), "application/json; charset=utf-8");
        }

        private static void WriteBytes(HttpListenerResponse resp, byte[] data, string contentType)
        {
            resp.ContentType = contentType;
            resp.ContentLength64 = data.Length;
            resp.Headers["Cache-Control"] = "no-store";
            resp.OutputStream.Write(data, 0, data.Length);
            resp.OutputStream.Close();
        }

        private static string GetMimeType(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".html") return "text/html; charset=utf-8";
            if (ext == ".js") return "application/javascript; charset=utf-8";
            if (ext == ".json" || ext == ".webmanifest") return "application/json; charset=utf-8";
            if (ext == ".png") return "image/png";
            if (ext == ".svg") return "image/svg+xml";
            if (ext == ".ico") return "image/x-icon";
            if (ext == ".css") return "text/css; charset=utf-8";
            return "application/octet-stream";
        }

        private static string FindBrowserExe()
        {
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] candidates = new string[]
            {
                Path.Combine(pf86, "Microsoft\\Edge\\Application\\msedge.exe"),
                Path.Combine(pf, "Microsoft\\Edge\\Application\\msedge.exe"),
                Path.Combine(pf, "Google\\Chrome\\Application\\chrome.exe"),
                Path.Combine(pf86, "Google\\Chrome\\Application\\chrome.exe"),
                Path.Combine(localApp, "Google\\Chrome\\Application\\chrome.exe")
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i])) return candidates[i];
            }
            return null;
        }

        private static void LaunchAppWindow(string url)
        {
            string browser = FindBrowserExe();
            if (browser != null)
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = browser;
                psi.Arguments = string.Format(
                    "--app=\"{0}\" --user-data-dir=\"{1}\" --window-size=1180,820 --no-first-run --disable-extensions",
                    url, _profileDir
                );
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            else
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }

        private static string GetLocalIpv4()
        {
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    if (nics[i].OperationalStatus != OperationalStatus.Up) continue;
                    if (nics[i].NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPInterfaceProperties props = nics[i].GetIPProperties();
                    foreach (UnicastIPAddressInformation addr in props.UnicastAddresses)
                    {
                        if (addr.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            string s = addr.Address.ToString();
                            if (s.StartsWith("192.168.") || s.StartsWith("10.") || s.StartsWith("172."))
                            {
                                return s;
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static void SetupTray(string localUrl)
        {
            _tray = new NotifyIcon();
            try
            {
                _tray.Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            }
            catch
            {
                _tray.Icon = SystemIcons.Application;
            }
            _tray.Text = "eHUST v2 — HK 2026.2";
            _tray.Visible = true;

            ContextMenu menu = new ContextMenu();
            menu.MenuItems.Add("Mo cua so eHUST v2", delegate { LaunchAppWindow(localUrl); });
            menu.MenuItems.Add("Mo thu muc du lieu (%LOCALAPPDATA%)", delegate {
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + _dataDir + "\"") { UseShellExecute = true });
            });
            menu.MenuItems.Add("-");
            menu.MenuItems.Add("Thoat eHUST v2", delegate {
                _tray.Visible = false;
                Application.Exit();
            });
            _tray.ContextMenu = menu;
            _tray.DoubleClick += delegate { LaunchAppWindow(localUrl); };
        }

        private static void Shutdown()
        {
            _running = false;
            try
            {
                if (_tray != null)
                {
                    _tray.Visible = false;
                    _tray.Dispose();
                }
            }
            catch { }
            try
            {
                if (_listener != null)
                {
                    _listener.Stop();
                    _listener.Close();
                }
            }
            catch { }
        }
    }
}
