// Phrozen Arco x Bambu Studio compatibility package - standalone installer.

//

//   presets  -> %APPDATA%\BambuStudio\system\Phrozen*        (no admin, survives updates)

//   artwork  -> <Bambu Studio>\resources\profiles\Phrozen\  (3 files, needs admin once)

//

// Bambu only resolves bed_model / bed_texture / <model>_cover.png relative to its

// own resources\profiles\<vendor>\ folder, so the pictures have to go there even

// though the presets are happily read from the user data folder.

using System;

using System.Collections.Generic;

using System.Diagnostics;

using System.Drawing;

using System.IO;

using System.IO.Compression;

using System.Net;
using System.Runtime.InteropServices;

using System.Reflection;

using System.Security.Cryptography;

using System.Text;

using System.Web.Script.Serialization;

using System.Windows.Forms;

using Microsoft.Win32;



[assembly: AssemblyTitle("Phrozen Arco for Bambu Studio")]

[assembly: AssemblyProduct("PhrozenArco-BambuStudio-Compat")]

[assembly: AssemblyVersion("2.1.5.0")]

[assembly: AssemblyFileVersion("2.1.5.0")]



namespace PhrozenArcoSetup

{

    internal static class Program

    {

        public const string Vendor = "Phrozen";

        public const string Machine = "Phrozen Arco 0.4 nozzle";

        public const string Process = "0.20mm Standard @Phrozen Arco 0.4 nozzle";

        public const string Filament = "Phrozen PLA @Arco";

        public const string Version = "2.1.5";
        public const string TutorialUrl = "http://192.168.31.1:8808";

        /// <summary>"music" = keep the STAR sound triggers, "standard" = no STAR.</summary>
        public const string DefaultVariant = "music";

        /// <summary>Open the printer web UI as a standalone Edge window (modern engine, unlike the legacy WebBrowser control).</summary>
        public static bool OpenFluiddWindow(string url)
        {
            try
            {
                string edge = FindEdge();
                if (edge != null)
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = edge,
                        Arguments = "--app=" + url + " --window-size=1280,860 --disable-features=TranslateUI",
                        UseShellExecute = false
                    };
                    System.Diagnostics.Process.Start(psi);
                    return true;
                }
            }
            catch { }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo { FileName = url, UseShellExecute = true };
                System.Diagnostics.Process.Start(psi);
                return true;
            }
            catch { return false; }
        }

        private static string FindEdge()
        {
            string[] roots = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Microsoft\Edge\Application\msedge.exe")
            };
            foreach (string p in roots)
                if (File.Exists(p)) return p;
            return null;
        }

        public static void OpenInBrowser(string url)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch { }
        }

        [STAThread]

        private static int Main(string[] args)

        {

            bool silent = false, uninstall = false, assetsOnly = false;

            string ip = null, key = null, dirArg = null, variant = null;
            bool pushCfg = false, restartFlag = true;
            bool openFluidd = false;

            for (int i = 0; i < args.Length; i++)

            {

                string s = args[i].TrimStart('-', '/').ToLowerInvariant();

                if (s == "s" || s == "silent" || s == "install") silent = true;

                if (s == "u" || s == "uninstall") { silent = true; uninstall = true; }

                if (s == "assets") { assetsOnly = true; silent = true; }

                if (s == "ip" && i + 1 < args.Length) ip = args[++i];

                if ((s == "key" || s == "apikey") && i + 1 < args.Length) key = args[++i];

                if ((s == "dir" || s == "path" || s == "bambudir") && i + 1 < args.Length) dirArg = args[++i];
                if (s == "fluidd") openFluidd = true;
                if ((s == "variant" || s == "v") && i + 1 < args.Length) variant = args[++i];
                if (s == "cfg" || s == "printercfg") pushCfg = true;

            }



            if (assetsOnly)

            {

                // elevated helper: copy/remove just the artwork, then exit

                try

                {

                    string text = Installer.AssetsOnly(uninstall, dirArg);

                    File.WriteAllText(Path.Combine(Path.GetTempPath(), "PhrozenArco-Assets.log"), text, new UTF8Encoding(false));

                    return 0;

                }

                catch (Exception ex)

                {

                    try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "PhrozenArco-Assets.log"), ex.ToString()); } catch { }

                    return 1;

                }

            }



            if (silent)

            {

                try

                {

                    string log = Path.Combine(Path.GetTempPath(), "PhrozenArco-Setup.log");

                    using (StreamWriter w = new StreamWriter(log, false, new UTF8Encoding(false)))

                    {

                        w.WriteLine("Phrozen Arco setup " + Version + " (silent)");

                        Installer.Run(uninstall, true, true, w, ip, key, dirArg, variant, pushCfg, restartFlag);

                    }

                    return 0;

                }

                catch (Exception ex)

                {

                    try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "PhrozenArco-Setup.log"), ex.ToString()); }

                    catch { }

                    return 1;

                }

            }



            Application.EnableVisualStyles();

            Application.SetCompatibleTextRenderingDefault(false);

            try { WebView2Bootstrap.Init(); }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "PhrozenArco-WebView2.log"), "bootstrap threw: " + ex); }
                catch { }
            }

            try
            {
                SetupForm form = new SetupForm();
                if (openFluidd) form.Shown += delegate { form.OpenFluiddTab(); };
                Application.Run(form);
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "PhrozenArco-Crash.log"), ex.ToString()); } catch { }
                MessageBox.Show(ex.ToString(), "Phrozen Arco 启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return 0;

        }

    }



    internal static class AppIcon

    {

        // The window icon is taken from the embedded .ico so the title bar and

        // taskbar match the exe icon even on themes that ignore the exe resource.

        private static Icon _icon;



        public static Icon Load()

        {

            try

            {

                if (_icon == null)

                {

                    Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("setup.ico");

                    if (stream != null) { using (stream) _icon = new Icon(stream); }

                }

            }

            catch { }

            return _icon;

        }

    }



    internal sealed class SetupForm : Form
    {
        private readonly TextBox _log;
        private readonly CheckBox _bind;
        private readonly Button _install;
        private readonly Button _uninstall;
        // Kept as placeholders for older layout code paths; the real inputs are the
        // per-printer combo box above.
#pragma warning disable 0169
        private readonly TextBox _ip;
        private readonly TextBox _key;
#pragma warning restore 0169
        private readonly ComboBox _printerBox;
        private readonly Label _printerInfo;
        private int _suppressSelect;
        private readonly TextBox _bambuDir;
        private readonly TabControl _tabs;

        private FluiddTab _fluidd;
        private FileTransferTab _files;
        private bool autoLoad = true;
        private RadioButton _rbMusic;
        private RadioButton _rbStandard;
        private CheckBox _restartAfter;

        public SetupForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "Phrozen Arco × Bambu Studio 兼容包 v" + Program.Version;
            ClientSize = new Size(720, 600);
            MinimumSize = new Size(740, 620);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9f);
            Icon appIcon = AppIcon.Load();
            if (appIcon != null) Icon = appIcon;

            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.Padding = new Point(3, 3);
            Controls.Add(_tabs);

            TabPage setupPage = new TabPage("安装");
            setupPage.UseVisualStyleBackColor = true;
            setupPage.AutoScroll = false;
            _tabs.TabPages.Add(setupPage);

            const int labelW = 150;
            const int fieldX = 160;
            const int rightEdge = 684;     // setupPage usable width minus margin

            Label title = new Label();
            title.Text = "Phrozen Arco 预设 + 热床图 + 局域网直连 → Bambu Studio";
            Label variantCaption = new Label();
            variantCaption.Text = "安装版本：";
            variantCaption.SetBounds(14, 64, 90, 20);
            setupPage.Controls.Add(variantCaption);

            _rbMusic = new RadioButton();
            _rbMusic.Text = "带启动音乐安装";
            _rbMusic.SetBounds(108, 62, 150, 22);
            _rbMusic.Checked = true;
            setupPage.Controls.Add(_rbMusic);

            _rbStandard = new RadioButton();
            _rbStandard.Text = "标准安装";
            _rbStandard.SetBounds(264, 62, 110, 22);
            setupPage.Controls.Add(_rbStandard);

            Label variantHint = new Label();
            variantHint.Text = "音乐版含 STAR 音效，标准版不含";
            variantHint.ForeColor = Color.DimGray;
            variantHint.AutoSize = false;
            variantHint.SetBounds(380, 64, 300, 20);
            setupPage.Controls.Add(variantHint);
            title.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
            title.SetBounds(14, 12, 780, 26);
            setupPage.Controls.Add(title);

            Label sub = new Label();
            sub.Text = "预设写入用户目录（升级不丢）；热床图/封面需写入 Bambu 安装目录（弹一次 UAC）。";
            sub.ForeColor = Color.DimGray;
            sub.SetBounds(14, 40, 780, 20);
            setupPage.Controls.Add(sub);

            AddLabel(setupPage, "Bambu Studio 安装目录：", 14, 88, labelW);
            _bambuDir = new TextBox();
            _bambuDir.SetBounds(fieldX, 85, rightEdge - fieldX - 210, 24);
            _bambuDir.Text = Installer.LoadSavedDir();
            if (_bambuDir.Text.Length == 0)
            {
                List<string> found = Installer.FindBambuDirs();
                if (found.Count > 0) _bambuDir.Text = found[0];
            }
            setupPage.Controls.Add(_bambuDir);

            Button browse = new Button();
            browse.Text = "浏览…";
            browse.SetBounds(rightEdge - 198, 83, 84, 28);
            browse.Click += delegate
            {
                using (FolderBrowserDialog dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "选择 Bambu Studio 安装目录（里面有 resources\\profiles）";
                    dlg.ShowNewFolderButton = false;
                    if (_bambuDir.Text.Length > 0 && Directory.Exists(_bambuDir.Text)) dlg.SelectedPath = _bambuDir.Text;
                    if (dlg.ShowDialog() == DialogResult.OK) _bambuDir.Text = dlg.SelectedPath;
                }
            };
            setupPage.Controls.Add(browse);

            Button detect = new Button();
            detect.Text = "自动检测";
            detect.SetBounds(rightEdge - 106, 83, 92, 28);
            detect.Click += delegate
            {
                List<string> found = Installer.FindBambuDirs();
                if (found.Count == 0) { MessageBox.Show("没检测到 Bambu Studio，请点“浏览…”手动选择安装目录。", "自动检测", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                _bambuDir.Text = found[0];
            };
            setupPage.Controls.Add(detect);

            AddLabel(setupPage, "打印机：", 14, 126, labelW);
            _printerBox = new ComboBox();
            _printerBox.SetBounds(fieldX, 123, 210, 24);
            _printerBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _printerBox.SelectedIndexChanged += delegate { OnPrinterSelected(); };
            setupPage.Controls.Add(_printerBox);

            Button addPrinter = new Button();
            addPrinter.Text = "添加…";
            addPrinter.SetBounds(fieldX + 214, 121, 70, 28);
            addPrinter.Click += delegate { AddPrinter(); };
            setupPage.Controls.Add(addPrinter);

            Button editPrinter = new Button();
            editPrinter.Text = "编辑";
            editPrinter.SetBounds(fieldX + 288, 121, 60, 28);
            editPrinter.Click += delegate { EditPrinter(); };
            setupPage.Controls.Add(editPrinter);

            Button delPrinter = new Button();
            delPrinter.Text = "删除";
            delPrinter.SetBounds(fieldX + 352, 121, 60, 28);
            delPrinter.Click += delegate { DeletePrinter(); };
            setupPage.Controls.Add(delPrinter);

            Button test = new Button();
            test.Text = "测试连接";
            test.SetBounds(rightEdge - 96, 121, 92, 28);
            test.Click += delegate { TestPrinter(); };
            setupPage.Controls.Add(test);

            _printerInfo = new Label();
            _printerInfo.ForeColor = Color.DimGray;
            _printerInfo.SetBounds(fieldX, 148, 500, 18);
            _printerInfo.Text = "";
            setupPage.Controls.Add(_printerInfo);

            Label hint = new Label();
            hint.Text = "使用教程 ip:8808 如 (192.168.31.1:8808)";
            hint.ForeColor = Color.FromArgb(150, 90, 0);
            hint.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            hint.Cursor = Cursors.Hand;
            hint.SetBounds(14, 160, 480, 22);
            hint.Click += delegate { Program.OpenInBrowser(Program.TutorialUrl); Append("打开教程：" + Program.TutorialUrl); };
            setupPage.Controls.Add(hint);

            Button pushCfgBtn = new Button();
            pushCfgBtn.Text = "上传配置文件";
            pushCfgBtn.SetBounds(14, 190, 120, 30);
            pushCfgBtn.Click += delegate { PushPrinterConfig(); };
            setupPage.Controls.Add(pushCfgBtn);

            Button pushAllBtn = new Button();
            pushAllBtn.Text = "全部打印机";
            pushAllBtn.SetBounds(140, 190, 100, 30);
            pushAllBtn.Click += delegate { PushAllPrinters(); };
            setupPage.Controls.Add(pushAllBtn);

            Button ztiltBtn = new Button();
            ztiltBtn.Text = "左右 Z 自动调平";
            ztiltBtn.SetBounds(248, 190, 140, 30);
            ztiltBtn.Click += delegate { RunZTilt(); };
            setupPage.Controls.Add(ztiltBtn);

            Button statusBtn = new Button();
            statusBtn.Text = "查询状态";
            statusBtn.SetBounds(394, 190, 84, 30);
            statusBtn.Click += delegate { QueryPrinterStatus(); };
            setupPage.Controls.Add(statusBtn);

            Button lightBtn = new Button();
            lightBtn.Text = "灯光开关";
            lightBtn.SetBounds(484, 190, 84, 30);
            lightBtn.Click += delegate { SendGcode("TOGGLE_LIGHT", "灯光切换"); };
            setupPage.Controls.Add(lightBtn);

            Button homeBtn = new Button();
            homeBtn.Text = "回零 G28";
            homeBtn.SetBounds(574, 190, 84, 30);
            homeBtn.Click += delegate { SendGcode("G28", "全轴回零", true); };
            setupPage.Controls.Add(homeBtn);

            _restartAfter = new CheckBox();
            _restartAfter.Text = "上传后自动重启 Klipper（FIRMWARE_RESTART）";
            _restartAfter.Checked = true;
            _restartAfter.SetBounds(14, 248, 400, 22);
            setupPage.Controls.Add(_restartAfter);

            Label cfgHint = new Label();
            cfgHint.Text = "蜂鸣器 beep.cfg（STAR 放小星星）+ 左右 Z 调平 addon.cfg，传前自动备份 printer.cfg";
            cfgHint.ForeColor = Color.DimGray;
            cfgHint.SetBounds(14, 268, 660, 18);
            setupPage.Controls.Add(cfgHint);

            _bind = new CheckBox();
            _bind.Text = "同时把默认机型设为 Phrozen Arco（备份配置，可撤销）";
            _bind.Checked = true;
            _bind.SetBounds(14, 246, 600, 24);
            setupPage.Controls.Add(_bind);

            _install = new Button();
            _install.Text = "安装";
            _install.SetBounds(14, 282, 130, 34);
            _install.Click += delegate { Execute(false); };
            setupPage.Controls.Add(_install);

            _uninstall = new Button();
            _uninstall.Text = "卸载";
            _uninstall.SetBounds(154, 282, 130, 34);
            _uninstall.Click += delegate { Execute(true); };
            setupPage.Controls.Add(_uninstall);

            Button close = new Button();
            close.Text = "关闭";
            close.SetBounds(rightEdge - 130, 282, 130, 34);
            close.Click += delegate { Close(); };
            setupPage.Controls.Add(close);

            _log = new TextBox();
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.Font = new Font("Consolas", 9f);
            _log.BackColor = Color.White;
            _log.SetBounds(14, 324, rightEdge - 14, 184);
            setupPage.Controls.Add(_log);

            // ---- Fluidd tab
            TabPage fluiddPage = new TabPage("Fluidd（打印机网页）");
            fluiddPage.UseVisualStyleBackColor = true;
            _tabs.TabPages.Add(fluiddPage);
            _fluidd = new FluiddTab(this);
            fluiddPage.Controls.Add(_fluidd);

            // ---- Files tab
            TabPage filesPage = new TabPage("文件传输（上传/下载）");
            filesPage.UseVisualStyleBackColor = true;
            _tabs.TabPages.Add(filesPage);
            _files = new FileTransferTab(this);
            filesPage.Controls.Add(_files);

            LoadPrinters();

            _tabs.SelectedIndexChanged += delegate
            {
                if (_tabs.SelectedTab == fluiddPage && autoLoad)
                {
                    autoLoad = false;
                    try { _fluidd.Navigate(); } catch { }
                }
                if (_tabs.SelectedTab == filesPage) { try { _files.RefreshFiles(PrinterHost); } catch { } }
            };

        }

        private static void AddLabel(Control parent, string text, int x, int y, int width)
        {
            Label l = new Label();
            l.Text = text;
            l.SetBounds(x, y + 4, width, 20);
            parent.Controls.Add(l);
        }

        // ----- persisted printer UI addresses (shared by the Fluidd and Files tabs)
        private static string UrlFile() { return Installer.SavedDirFileFor("printer-urls.txt"); }

        public static string LoadFluiddUrl()
        {
            try
            {
                string f = UrlFile();
                if (!File.Exists(f)) return "";
                foreach (string line in File.ReadAllLines(f))
                    if (line.StartsWith("fluidd=", StringComparison.OrdinalIgnoreCase)) return line.Substring(7).Trim();
            }
            catch { }
            return "";
        }

        public static string LoadMoonrakerUrl()
        {
            try
            {
                string f = UrlFile();
                if (!File.Exists(f)) return "";
                foreach (string line in File.ReadAllLines(f))
                    if (line.StartsWith("moonraker=", StringComparison.OrdinalIgnoreCase)) return line.Substring(10).Trim();
            }
            catch { }
            return "";
        }

        public static void SaveFluiddUrl(string url) { SaveUrl("fluidd", url); }

        public static string LoadFluiddConfigUrl()
        {
            try
            {
                string f = UrlFile();
                if (File.Exists(f))
                    foreach (string line in File.ReadAllLines(f))
                        if (line.StartsWith("fluiddconfig=", StringComparison.OrdinalIgnoreCase)) return line.Substring(13).Trim();
            }
            catch { }
            return "";
        }

        public static void SaveFluiddConfigUrl(string url) { SaveUrl("fluiddconfig", url); }
        public static void SaveMoonrakerUrl(string url) { SaveUrl("moonraker", url); }

        private static void SaveUrl(string key, string url)
        {
            try
            {
                string f = UrlFile();
                Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(f))
                    foreach (string line in File.ReadAllLines(f))
                    {
                        int idx = line.IndexOf('=');
                        if (idx > 0) map[line.Substring(0, idx).Trim()] = line.Substring(idx + 1).Trim();
                    }
                map[key] = Conn.NormalizeWebUrl(url, "").Trim();
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                List<string> lines = new List<string>();
                foreach (KeyValuePair<string, string> kv in map) lines.Add(kv.Key + "=" + kv.Value);
                File.WriteAllLines(f, lines.ToArray(), new UTF8Encoding(false));
            }
            catch { }
        }

        public string SelectedVariant
        {
            get { return (_rbStandard != null && _rbStandard.Checked) ? "standard" : "music"; }
        }

        // ------------------------------------------------------------- printers
        private List<PrinterEntry> _printers = new List<PrinterEntry>();

        public PrinterEntry CurrentPrinter
        {
            get
            {
                int i = _printerBox == null ? -1 : _printerBox.SelectedIndex;
                return (i >= 0 && i < _printers.Count) ? _printers[i] : null;
            }
        }

        public string PrinterHost { get { PrinterEntry p = CurrentPrinter; return p == null ? "" : Installer.NormalizeHost(p.Host); } }
        public string ApiKey { get { PrinterEntry p = CurrentPrinter; return p == null ? "" : (p.ApiKey ?? "").Trim(); } }

        private void LoadPrinters()
        {
            _printers = PrinterStore.Load();
            RefreshPrinterCombo(PrinterStore.LastName);
        }

        private void RefreshPrinterCombo(string selectName)
        {
            if (_printerBox == null) return;
            _suppressSelect++;
            try
            {
                _printerBox.Items.Clear();
                foreach (PrinterEntry p in _printers) _printerBox.Items.Add(p.DisplayName);
                int idx = 0;
                if (!string.IsNullOrEmpty(selectName))
                    for (int i = 0; i < _printers.Count; i++) if (_printers[i].Name == selectName) { idx = i; break; }
                if (_printers.Count > 0) _printerBox.SelectedIndex = idx;
            }
            finally { _suppressSelect--; }
            OnPrinterSelected();
        }

        private void OnPrinterSelected()
        {
            if (_suppressSelect > 0) return;
            PrinterEntry p = CurrentPrinter;
            if (p == null)
            {
                if (_printerInfo != null) { _printerInfo.Text = "还没有添加打印机"; _printerInfo.ForeColor = Color.Firebrick; }
                return;
            }
            PrinterStore.LastName = p.Name;
            if (_printerInfo != null)
            {
                _printerInfo.ForeColor = Color.DimGray;
                _printerInfo.Text = p.Host + (string.IsNullOrEmpty(p.ApiKey) ? "（无访问码）" : "（已保存访问码）");
            }
        }

        private void AddPrinter()
        {
            PrinterEntry created = PrinterDialog.Show(this, null);
            if (created == null) return;
            _printers.Add(created);
            PrinterStore.Save(_printers);
            RefreshPrinterCombo(created.Name);
            Append("已添加打印机：" + created.DisplayName);
        }

        private void EditPrinter()
        {
            PrinterEntry cur = CurrentPrinter;
            if (cur == null) { MessageBox.Show("先在下拉框里选一台打印机。", "编辑", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string oldName = cur.Name;
            PrinterEntry updated = PrinterDialog.Show(this, cur);
            if (updated == null) return;
            PrinterStore.Save(_printers);
            RefreshPrinterCombo(updated.Name);
            Append("已更新打印机：" + oldName + (oldName == updated.Name ? "" : " → " + updated.Name));
        }

        private void DeletePrinter()
        {
            PrinterEntry cur = CurrentPrinter;
            if (cur == null) return;
            if (MessageBox.Show("确定删除打印机「" + cur.Name + "」？\r\n（只删除本机保存的记录，不影响打印机本身）",
                    "删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            _printers.Remove(cur);
            PrinterStore.Save(_printers);
            RefreshPrinterCombo(null);
            Append("已删除打印机：" + cur.Name);
        }

        public void Append(string line)
        {
            _log.AppendText(line + Environment.NewLine);
        }

        public void OpenFluidd()
        {
            _tabs.SelectedTab = (TabPage)_fluidd.Parent;
            _fluidd.LoadPrinter(PrinterHost, ApiKey);
        }

        public void OpenFluiddTab()
        {
            try
            {
                if (_fluidd == null) return;
                _tabs.SelectedTab = (TabPage)_fluidd.Parent;
                _fluidd.Navigate();
            }
            catch { }
        }

        public void OpenFiles()
        {
            _tabs.SelectedTab = (TabPage)_files.Parent;
            _files.RefreshFiles(PrinterHost);
        }

        private void TestPrinter()
        {
            string host = PrinterHost;
            if (host.Length == 0) { MessageBox.Show("先填打印机 IP。", "测试连接", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            Append("== 测试 " + host + " ==");
            foreach (string line in Conn.Probe(host, ApiKey))
                Append(line);
        }

        // ---------------------------------------------------------------- printer actions
        public void RunZTilt()
        {
            SendGcode("Z_TILT_ADJUST", "左右 Z 自动调平", false, true);
        }

        public void SendGcode(string script, string label, bool needsIdle = true, bool confirm = false)
        {
            string host = PrinterHost;
            if (host.Length == 0)
            {
                MessageBox.Show("先在「打印机」下拉框里选择或添加一台打印机。", label, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string apiKey = ApiKey;

            // refuse to move the machine mid-print
            if (needsIdle)
            {
                string state = Installer.GetPrintState(host, apiKey);
                if (state == "printing" || state == "paused")
                {
                    MessageBox.Show("打印机正在" + (state == "printing" ? "打印" : "暂停") +
                                    "，不能执行 " + script + "。请先结束或取消本次打印。",
                        label, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _log.AppendText("拒绝执行 " + script + "（当前状态：" + state + "）" + Environment.NewLine);
                    return;
                }
            }

            if (confirm)
            {
                if (MessageBox.Show("将向打印机发送 " + script + "，喷头会开始移动。\r\n确认附近没有异物，继续吗？",
                        label, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            }

            Cursor = Cursors.WaitCursor;
            try
            {
                string text = Installer.SendGcodePublic(host, apiKey, script, label);
                _log.AppendText(text + Environment.NewLine);
                Append("已发送 " + script + "（" + label + "）");
            }
            catch (Exception ex)
            {
                Append("！" + label + " 失败：" + ex.Message);
                MessageBox.Show(ex.Message, label + " 失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { Cursor = Cursors.Default; }
        }

        public void QueryPrinterStatus()
        {
            string host = PrinterHost;
            if (host.Length == 0)
            {
                MessageBox.Show("先在「打印机」下拉框里选一台。", "查询状态", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Cursor = Cursors.WaitCursor;
            try { _log.AppendText(Installer.QueryStatusPublic(host, ApiKey) + Environment.NewLine); }
            catch (Exception ex) { Append("！查询失败：" + ex.Message); }
            finally { Cursor = Cursors.Default; }
        }

        private void PushAllPrinters()
        {
            if (_printers.Count == 0) { MessageBox.Show("还没有添加任何打印机。", "全部打印机", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (MessageBox.Show("将依次向 " + _printers.Count + " 台打印机上传配置并重启 Klipper。\r\n\r\n" +
                    "请确认这些机器都没有在打印！\r\n继续吗？", "全部打印机", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            StringBuilder report = new StringBuilder();
            Cursor = Cursors.WaitCursor;
            try
            {
                foreach (PrinterEntry pe in _printers)
                {
                    report.AppendLine("========= " + pe.DisplayName + " =========");
                    try
                    {
                        report.AppendLine(Installer.PushPrinterConfigPublic(Installer.NormalizeHost(pe.Host), pe.ApiKey ?? "", _restartAfter == null || _restartAfter.Checked));
                    }
                    catch (Exception ex) { report.AppendLine("  ！失败：" + ex.Message); }
                    report.AppendLine();
                }
            }
            finally { Cursor = Cursors.Default; }
            _log.Text = report.ToString();
            MessageBox.Show("已完成 " + _printers.Count + " 台打印机的操作，详见日志。", "全部打印机", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void PushPrinterConfig()
        {
            string host = PrinterHost;
            if (host.Length == 0) { MessageBox.Show("先在「打印机」下拉框里选一台打印机，再点这个按钮。", "上传打印机配置", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            bool restart = _restartAfter == null || _restartAfter.Checked;
            Cursor = Cursors.WaitCursor;
            try
            {
                string text = Installer.PushPrinterConfigPublic(host, ApiKey, restart);
                _log.Text = text;
                MessageBox.Show("已完成。详见下方日志。", "上传打印机配置", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _log.Text = ex.ToString();
                MessageBox.Show(ex.Message, "上传打印机配置失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { Cursor = Cursors.Default; }
        }

        private void Execute(bool uninstall)
        {
            _install.Enabled = false;
            _uninstall.Enabled = false;
            try
            {
                string text = Installer.Run(uninstall, _bind.Checked, true, null, PrinterHost, ApiKey, _bambuDir.Text, SelectedVariant, false, true);
                _log.Text = text;
                MessageBox.Show(uninstall ? "已卸载。" : "安装完成。打开 Bambu Studio：机型 Phrozen Arco，热床是 Phrozen 原厂板。",
                    "Phrozen Arco", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _log.Text = ex.Message;
                MessageBox.Show(ex.Message, "出错了", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _install.Enabled = true;
                _uninstall.Enabled = true;
            }
        }
    }

    internal static class Installer

    {

        public static List<string> Targets()

        {

            List<string> list = new List<string>();

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            foreach (string name in new string[] { "BambuStudio", "BambuStudioBeta" })

            {

                string dir = Path.Combine(appData, name);

                if (Directory.Exists(dir)) list.Add(dir);

            }

            if (list.Count == 0) list.Add(Path.Combine(appData, "BambuStudio"));

            return list;

        }



        public static List<string> FindBambuDirs()

        {

            List<string> dirs = new List<string>();

            Action<string> add = delegate(string p)

            {

                if (string.IsNullOrEmpty(p)) return;

                p = p.TrimEnd('\\', '/');

                if (!Directory.Exists(Path.Combine(p, "resources", "profiles"))) return;

                if (!dirs.Contains(p)) dirs.Add(p);

            };

            try

            {

                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

                string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

                add(Path.Combine(pf, "Bambu Studio"));

                add(Path.Combine(pf86, "Bambu Studio"));

            }

            catch { }

            foreach (string hive in new string[] { "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall", "SOFTWARE\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall" })

            {

                try

                {

                    foreach (string root in new string[] { Registry.LocalMachine.Name, Registry.CurrentUser.Name })

                    {

                        using (RegistryKey key = RegistryKey.OpenBaseKey(root == Registry.LocalMachine.Name ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Registry64).OpenSubKey(hive))

                        {

                            if (key == null) continue;

                            foreach (string sub in key.GetSubKeyNames())

                            {

                                using (RegistryKey sk = key.OpenSubKey(sub))

                                {

                                    if (sk == null) continue;

                                    if (Convert.ToString(sk.GetValue("DisplayName")) != "Bambu Studio") continue;

                                    string un = Convert.ToString(sk.GetValue("UninstallString"));

                                    if (!string.IsNullOrEmpty(un)) add(Path.GetDirectoryName(un.Trim('"')));

                                }

                            }

                        }

                    }

                }

                catch { }

            }

            return dirs;

        }



        public static string Run(bool uninstall, bool bind, bool withAssets, TextWriter log, string ip, string key, string bambuDir, string variant, bool pushPrinterCfg, bool restartKlipper)

        {

            StringBuilder sb = new StringBuilder();

            Action<string> say = delegate(string s)

            {

                sb.AppendLine(s);

                if (log != null) log.WriteLine(s);

            };



            KillBambu(say);



            if (uninstall)

            {

                foreach (string dir in Targets())

                {

                    say("清理预设 " + dir);

                    RemoveVendor(dir, say);

                    string bak = Path.Combine(dir, "BambuStudio.conf.bak-arco");

                    string conf = Path.Combine(dir, "BambuStudio.conf");

                    if (File.Exists(bak) && File.Exists(conf))

                    {

                        File.Copy(bak, conf, true);

                        File.Delete(bak);

                        say("  已还原安装前的 BambuStudio.conf");

                    }

                }

                if (withAssets) RemoveAssets(bambuDir, say);

                say("卸载完成。");

                return sb.ToString();

            }



            string temp = Path.Combine(Path.GetTempPath(), "PhrozenArcoSetup-" + Guid.NewGuid().ToString("N").Substring(0, 8));

            try

            {

                ExtractPayload(temp);

                foreach (string dir in Targets())

                {

                    say("安装预设 → " + dir);

                    string systemDir = Path.Combine(dir, "system");

                    Directory.CreateDirectory(systemDir);

                    RemoveVendor(dir, say);

                    File.Copy(Path.Combine(temp, Program.Vendor + ".json"), Path.Combine(systemDir, Program.Vendor + ".json"), true);

                    CopyDir(Path.Combine(temp, Program.Vendor), Path.Combine(systemDir, Program.Vendor));

                    // each saved printer becomes its own selectable machine model
                    List<PrinterEntry> savedPrinters = PrinterStore.Load();
                    if (savedPrinters.Count > 0)
                        BuildPrinterModels(savedPrinters, Path.Combine(systemDir, Program.Vendor),
                            Path.Combine(systemDir, Program.Vendor + ".json"), say);
                    ApplyGcodeVariant(Path.Combine(systemDir, Program.Vendor, "machine"), temp, variant, say);

                    int files = Directory.GetFiles(Path.Combine(systemDir, Program.Vendor), "*", SearchOption.AllDirectories).Length;

                    say("  已写入 " + (files + 1) + " 个预设文件");

                    PatchNetworkSkipOwnHost(Path.Combine(systemDir, Program.Vendor, "machine"), ip, key, say);

                    if (bind)

                    {

                        string conf = Path.Combine(dir, "BambuStudio.conf");

                        if (File.Exists(conf))

                        {

                            try { BindDefault(conf); say("  默认机型已设为 Phrozen Arco（备份 BambuStudio.conf.bak-arco）"); }

                            catch (Exception ex) { say("  ! 默认机型未设置：" + ex.Message); }

                        }

                        else say("  - 没有 BambuStudio.conf（先启动一次 Bambu Studio 再勾选此项）");

                    }

                }



                if (withAssets) InstallAssets(temp, bambuDir, say);

                if (!string.IsNullOrWhiteSpace(bambuDir)) SaveDir(bambuDir);

                if (pushPrinterCfg)
                {
                    say("");
                    if (string.IsNullOrWhiteSpace(ip)) say("！没有填打印机 IP，跳过 beep.cfg / addon.cfg 上传");
                    else PushPrinterConfig(temp, NormalizeHostStatic(ip), key, restartKlipper, say);
                }

                say("");

                say("安装完成。打开 Bambu Studio：机型 Phrozen Arco，热床是 Phrozen 原厂板，打印机列表里显示 Arco 封面。");

                return sb.ToString();

            }

            finally

            {

                try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }

            }

        }



        // ---------------------------------------------------------------- artwork / network

        public static string NormalizeHost(string input)

        {

            if (string.IsNullOrWhiteSpace(input)) return "";

            string h = input.Trim();

            if (h.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) h = h.Substring(7);

            if (h.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) h = h.Substring(8);

            h = h.Replace(" ", "").TrimEnd('/');

            return h;

        }



        // ---------------------------------------------------------------- gcode actions
        public static string SendGcodePublic(string host, string apiKey, string script, string label)
        {
            StringBuilder sb = new StringBuilder();
            string baseUrl = Conn.FindMoonrakerBase(host, apiKey);
            sb.AppendLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + label + " → " + script);
            try
            {
                string url = baseUrl + "/printer/gcode/script?script=" + Uri.EscapeDataString(script);
                string resp = Conn.Request("POST", url, apiKey, new byte[0]);
                sb.AppendLine("  发送结果：" + (resp ?? "").Trim());
                // give Klipper a moment, then report the resulting state
                System.Threading.Thread.Sleep(1500);
                string state = GetPrintStateFrom(baseUrl, apiKey);
                sb.AppendLine("  当前状态：" + state);
            }
            catch (Exception ex)
            {
                sb.AppendLine("  ！" + ex.Message);
            }
            return sb.ToString().TrimEnd();
        }

        public static string GetPrintState(string host, string apiKey)
        {
            try
            {
                string baseUrl = Conn.FindMoonrakerBase(host, apiKey);
                return GetPrintStateFrom(baseUrl, apiKey);
            }
            catch { return "unknown"; }
        }

        private static string GetPrintStateFrom(string baseUrl, string apiKey)
        {
            try
            {
                string json = Conn.Get(baseUrl + "/printer/objects/query?print_stats", apiKey);
                if (json != null && json.Contains("\"state\""))
                {
                    int i = json.IndexOf("\"state\"");
                    int q1 = json.IndexOf('"', i + 8);
                    int q2 = json.IndexOf('"', q1 + 1);
                    if (q1 > 0 && q2 > q1) return json.Substring(q1 + 1, q2 - q1 - 1);
                }
            }
            catch { }
            return "unknown";
        }

        public static string QueryStatusPublic(string host, string apiKey)
        {
            StringBuilder sb = new StringBuilder();
            string baseUrl = Conn.FindMoonrakerBase(host, apiKey);
            string json = Conn.Get(baseUrl + "/printer/objects/query?print_stats&toolhead&z_tilt&heater_bed&extruder&display_status", apiKey);
            Func<string, string, string> pick = delegate(string src, string key)
            {
                if (src == null) return "?";
                int i = src.IndexOf("\"" + key + "\"");
                if (i < 0) return "?";
                int c = src.IndexOf(':', i);
                if (c < 0) return "?";
                int start = c + 1;
                while (start < src.Length && char.IsWhiteSpace(src[start])) start++;
                if (start >= src.Length) return "?";
                if (src[start] == '"')
                {
                    int end = src.IndexOf('"', start + 1);
                    return end > start ? src.Substring(start + 1, end - start - 1) : "?";
                }
                int stop = start;
                while (stop < src.Length && "},".IndexOf(src[stop]) < 0) stop++;
                return src.Substring(start, stop - start).Trim();
            };

            sb.AppendLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] 打印机状态 " + host);
            sb.AppendLine("  打印状态   : " + pick(json, "state"));
            sb.AppendLine("  已归零轴   : " + pick(json, "homed_axes"));
            sb.AppendLine("  床温/目标  : " + pick(json, "temperature") + " / " + pick(json, "target"));
            sb.AppendLine("  Z 调平     : applied=" + pick(json, "applied"));
            return sb.ToString().TrimEnd();
        }

        // ---------------------------------------------------------------- per-printer machine presets
        /// <summary>
        /// Turns every saved printer into its own machine model inside the vendor bundle
        /// ("Phrozen Arco-左机" etc.) with that printer's print_host baked in, so the
        /// slicer's machine picker IS the printer picker.
        /// </summary>
        public static void BuildPrinterModels(List<PrinterEntry> printers, string vendorDir, string vendorJson, Action<string> say)
        {
            if (printers == null || printers.Count == 0) return;
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;

            string baseModelPath = Path.Combine(vendorDir, "machine", "Phrozen Arco.json");
            if (!File.Exists(baseModelPath)) { say("  ！缺少基座机型文件，跳过多打印机配置"); return; }
            Dictionary<string, object> baseModel = (Dictionary<string, object>)ser.DeserializeObject(File.ReadAllText(baseModelPath, Encoding.UTF8));
            string baseModelName = Convert.ToString(baseModel["name"]);

            Dictionary<string, Dictionary<string, object>> baseNozzles = new Dictionary<string, Dictionary<string, object>>();
            string[] sizes = new string[] { "0.2", "0.4", "0.6" };
            foreach (string n in sizes)
            {
                string p = Path.Combine(vendorDir, "machine", "Phrozen Arco " + n + " nozzle.json");
                if (File.Exists(p))
                    baseNozzles[n] = (Dictionary<string, object>)ser.DeserializeObject(File.ReadAllText(p, Encoding.UTF8));
            }

            Dictionary<string, object> vj = (Dictionary<string, object>)ser.DeserializeObject(File.ReadAllText(vendorJson, Encoding.UTF8));
            List<object> modelList = new List<object>();
            List<object> machineList = new List<object>();
            object tmp;

            // Keep the base model entry ONLY when the user saved no printers: the base
            // preset stays in machine_list (it is the inheritance parent), but with saved
            // printers the picker should show just "Phrozen_Arco-1号机" etc.
            bool keepBaseModel = printers.Count == 0;
            if (vj.TryGetValue("machine_model_list", out tmp) && tmp is object[])
                foreach (object o in (object[])tmp)
                {
                    Dictionary<string, object> m = (Dictionary<string, object>)o;
                    if (Convert.ToString(m["name"]) == baseModelName && keepBaseModel) modelList.Add(o);
                }
            if (vj.TryGetValue("machine_list", out tmp) && tmp is object[])
                foreach (object o in (object[])tmp)
                {
                    Dictionary<string, object> m = (Dictionary<string, object>)o;
                    string n = Convert.ToString(m["name"]);
                    if (n.StartsWith(baseModelName + "-")) continue;      // generated ones, re-added below
                    // with saved printers hide the plain "Phrozen Arco 0.x nozzle" entries too,
                    // but keep the internal parent (same name) in the list: Bambu resolves
                    // inherits inside the vendor, so it must stay present but need not be listed.
                    if (!keepBaseModel && n.StartsWith(baseModelName + " ")) continue;
                    machineList.Add(o);
                }
            // fdm_machine_common stays in the list because it is the inheritance parent

            foreach (PrinterEntry pr in printers)
            {
                string host = (pr.Host ?? "").Trim();
                string key = (pr.ApiKey ?? "").Trim();
                List<string> wanted = (pr.Nozzles != null && pr.Nozzles.Count > 0)
                    ? new List<string>(pr.Nozzles) : new List<string>(new string[] { "0.4" });

                // One machine MODEL per (printer, nozzle): "1号机-0.2", "1号机-0.4"...
                // so the slicer shows a separate entry whose profiles are that nozzle's own.
                foreach (string nz in wanted)
                {
                    if (!baseNozzles.ContainsKey(nz)) continue;
                    string label = pr.ModelLabelFor(nz);
                    string modelName = baseModelName.Replace(" ", "_") + "-" + label;
                    string token = RegexSafe(modelName);

                    Dictionary<string, object> model = new Dictionary<string, object>(baseModel);
                    model["name"] = modelName;
                    model["model_id"] = "Phrozen-Arco-P" + (printers.IndexOf(pr) + 1) + "-" + nz.Replace(".", "");
                    model["nozzle_diameter"] = nz;       // ONLY this size -> no other nozzle offered
                    File.WriteAllText(Path.Combine(vendorDir, "machine", modelName + ".json"),
                                      ser.Serialize(model), new UTF8Encoding(false));
                    Dictionary<string, object> modelEntry = new Dictionary<string, object>();
                    modelEntry["name"] = modelName;
                    modelEntry["sub_path"] = "machine/" + modelName + ".json";
                    modelList.Add(modelEntry);

                    Dictionary<string, object> preset = new Dictionary<string, object>();
                    foreach (KeyValuePair<string, object> kv in baseNozzles[nz])
                        if (kv.Key != "inherits" && kv.Key != "name" && kv.Key != "setting_id") preset[kv.Key] = kv.Value;
                    string presetName = modelName + " " + nz + " nozzle";
                    preset["name"] = presetName;
                    preset["printer_model"] = modelName;
                    preset["printer_variant"] = nz;
                    preset["nozzle_diameter"] = new object[] { nz };
                    preset["inherits"] = "fdm_machine_common";
                    preset["setting_id"] = "GM_PHROZEN_" + token + "_" + nz.Replace(".", "");

                    // default process/filament for THIS nozzle
                    string baseProc = baseModelName + " ";
                    preset["default_print_profile"] = Convert.ToString(baseNozzles[nz]["default_print_profile"]);
                    preset["default_filament_profile"] = new object[] { "Phrozen PLA @Arco" };

                    if (host.Length > 0)
                    {
                        string url = MoonrakerUrlFor(host);
                        preset["print_host"] = url;
                        preset["print_host_webui"] = url;
                        preset["host_type"] = "octoprint";
                        if (key.Length > 0) preset["printhost_apikey"] = key;
                    }
                    File.WriteAllText(Path.Combine(vendorDir, "machine", presetName + ".json"),
                                      ser.Serialize(preset), new UTF8Encoding(false));
                    Dictionary<string, object> me = new Dictionary<string, object>();
                    me["name"] = presetName;
                    me["sub_path"] = "machine/" + presetName + ".json";
                    machineList.Add(me);
                    say("  机型 " + modelName + "（" + nz + " 喷嘴" + (host.Length == 0 ? "，未设 IP" : "，" + host) + "）");
                }
            }

            vj["machine_model_list"] = modelList.ToArray();
            vj["machine_list"] = machineList.ToArray();
            File.WriteAllText(vendorJson, ser.Serialize(vj), new UTF8Encoding(false));

            // Remove the bare "Phrozen Arco 0.x nozzle" presets and the base model file from
            // disk. They are not in machine_list any more, but leaving the files behind lets
            // PatchNetwork* stamp them with an IP, and Bambu can still surface them.
            if (printers.Count > 0)
            {
                int removed = 0;
                foreach (string n in sizes)
                {
                    string p = Path.Combine(vendorDir, "machine", "Phrozen Arco " + n + " nozzle.json");
                    if (File.Exists(p)) { File.Delete(p); removed++; }
                }
                string baseFile = Path.Combine(vendorDir, "machine", "Phrozen Arco.json");
                if (File.Exists(baseFile)) { File.Delete(baseFile); removed++; }
                if (removed > 0) say("  已清理 " + removed + " 个未使用的基础机型预设");
            }

            // Every process/filament preset lists its compatible machines. Without this the
            // per-printer models show an EMPTY filament + process list in the slicer.
            RegisterCompatiblePrinters(vendorDir, printers, baseModelName, say);
        }

        /// <summary>
        /// Turns the user's "ip" / "ip:port" / "http://ip:port" into the URL written into
        /// print_host. The port is used EXACTLY as typed -- no rewriting (an earlier version
        /// silently moved 8808 to 7125, which surprised people whose Fluidd port also serves
        /// the Moonraker API).
        /// </summary>
        public static string MoonrakerUrlFor(string hostInput)
        {
            string h = (hostInput ?? "").Trim().TrimEnd('/');
            if (h.Length == 0) return "";
            if (!h.StartsWith("http", StringComparison.OrdinalIgnoreCase)) h = "http://" + h;
            Uri u;
            if (Uri.TryCreate(h, UriKind.Absolute, out u))
            {
                // keep an explicitly given port; default to 8808 when none was typed
                if (u.IsDefaultPort)
                    return "http://" + u.Host + ":8808";
                return "http://" + u.Host + ":" + u.Port;
            }
            return h;
        }

        /// <summary>
        /// Adds the per-printer nozzle presets to compatible_printers of every process and
        /// filament preset in the vendor bundle (idempotent).
        /// </summary>
        /// <summary>
        /// Extends compatible_printers of every process/filament preset, matching the
        /// nozzle size exactly: a "0.2 nozzle" profile may only list 0.2-nozzle machines.
        /// </summary>
        private static void RegisterCompatiblePrinters(string vendorDir, List<PrinterEntry> printers,
            string baseModelName, Action<string> say)
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;

            // nozzle size -> generated machine preset names of that size
            Dictionary<string, List<string>> byNozzle = new Dictionary<string, List<string>>();
            foreach (string n in new string[] { "0.2", "0.4", "0.6" }) byNozzle[n] = new List<string>();

            foreach (PrinterEntry pr in printers)
            {
                List<string> wanted = (pr.Nozzles != null && pr.Nozzles.Count > 0)
                    ? pr.Nozzles : new List<string>(new string[] { "0.4" });
                foreach (string nz in wanted)
                {
                    if (!byNozzle.ContainsKey(nz)) continue;
                    string label = pr.ModelLabelFor(nz);
                    byNozzle[nz].Add(baseModelName.Replace(" ", "_") + "-" + label + " " + nz + " nozzle");
                }
            }

            int touched = 0, fixedStale = 0;
            foreach (string sub in new string[] { "process", "filament" })
            {
                string dir = Path.Combine(vendorDir, sub);
                if (!Directory.Exists(dir)) continue;
                foreach (string file in Directory.GetFiles(dir, "*.json"))
                {
                    Dictionary<string, object> d;
                    try { d = (Dictionary<string, object>)ser.DeserializeObject(File.ReadAllText(file, Encoding.UTF8)); }
                    catch { continue; }

                    List<object> original = new List<object>();
                    object cur;
                    if (d.TryGetValue("compatible_printers", out cur) && cur is object[])
                        foreach (object o in (object[])cur) original.Add(o);

                    // Which nozzle does THIS preset target?
                    //  - process presets carry "N nozzle" in their name
                    //  - filament presets do NOT, so they apply to every nozzle size
                    string targetNozzle = null;
                    if (sub == "process")
                    {
                        System.Text.RegularExpressions.Match mm =
                            System.Text.RegularExpressions.Regex.Match(Convert.ToString(d["name"]), @"(\d+\.\d+)\s*nozzle");
                        if (mm.Success) targetNozzle = mm.Groups[1].Value;
                    }

                    List<object> compat = new List<object>();
                    foreach (object o in original)
                    {
                        string name = Convert.ToString(o);
                        // drop stale generated entries (they get re-added below, correctly matched)
                        if (name.Contains("号机")) { fixedStale++; continue; }
                        compat.Add(o);
                    }

                    if (targetNozzle != null && byNozzle.ContainsKey(targetNozzle))
                    {
                        foreach (string add in byNozzle[targetNozzle])
                            if (!compat.Contains(add)) compat.Add(add);
                    }
                    else if (targetNozzle == null && sub == "filament")
                    {
                        // a filament applies to every nozzle size of every printer
                        foreach (KeyValuePair<string, List<string>> kv in byNozzle)
                            foreach (string add in kv.Value)
                                if (!compat.Contains(add)) compat.Add(add);
                    }

                    bool same = compat.Count == original.Count;
                    if (same)
                        for (int i = 0; i < compat.Count; i++)
                            if (Convert.ToString(compat[i]) != Convert.ToString(original[i])) { same = false; break; }

                    if (!same)
                    {
                        d["compatible_printers"] = compat.ToArray();
                        File.WriteAllText(file, ser.Serialize(d), new UTF8Encoding(false));
                        touched++;
                    }
                }
            }
            say("  已更新 " + touched + " 个工艺/耗材预设（按喷嘴精确匹配，清理旧条目 " + fixedStale + " 个）");
        }

        private static string RegexSafe(string name)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in name)
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.Length > 0 ? sb.ToString() : "printer";
        }

        // ---------------------------------------------------------------- printer config files
        public static string PushPrinterConfigPublic(string host, string apiKey, bool restart)
        {
            StringBuilder sb = new StringBuilder();
            Action<string> say = delegate(string line) { sb.AppendLine(line); };
            try
            {
                PushPrinterConfig(null, host, apiKey, restart, say);
            }
            catch (Exception ex)
            {
                say("！失败：" + ex.Message);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Uploads the embedded beep.cfg / addon.cfg into the printer's config root,
        /// backs up printer.cfg and adds the missing [include ...] lines, then
        /// optionally restarts Klipper.
        /// </summary>
        private static void PushPrinterConfig(string payloadDir, string host, string apiKey, bool restart, Action<string> say)
        {
            if (string.IsNullOrWhiteSpace(host)) { say("  没有打印机 IP，跳过"); return; }
            string baseUrl = Conn.FindMoonrakerBase(host, apiKey);
            if (string.IsNullOrEmpty(baseUrl)) { say("！连不上 Moonraker：" + host); return; }
            say("打印机配置 → " + baseUrl);

            // ---- 1. the cfg files (embedded). printer_gcode_macro.cfg REPLACES the
            //         machine's existing one, so the old copy is backed up first.
            string[] files = new string[] { "beep.cfg", "addon.cfg", "printer_gcode_macro.cfg" };
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            foreach (string name in files)
            {
                byte[] content = LoadEmbeddedCfg(name, payloadDir);
                if (content == null) { say("  ！找不到 " + name); continue; }

                // back up whatever is already on the printer under the same name
                byte[] existing = null;
                try { existing = Conn.GetBytes(baseUrl + "/server/files/config/" + Uri.EscapeDataString(name), apiKey); }
                catch { }
                if (existing != null && existing.Length > 0)
                {
                    string bak = Path.GetFileNameWithoutExtension(name) + "-" + stamp + Path.GetExtension(name) + ".bak";
                    try
                    {
                        string bb = "----PhrozenArco" + DateTime.Now.Ticks.ToString("x");
                        byte[] bodyBak = Multipart.BuildForRoot(bb, existing, bak, "config");
                        Conn.Request("POST", baseUrl + "/server/files/upload", apiKey, bodyBak,
                            "multipart/form-data; boundary=" + bb);
                        say("  已备份旧版 " + name + " → " + bak + "（" + existing.Length + " 字节）");
                    }
                    catch (Exception ex) { say("  ！备份 " + name + " 失败（仍继续覆盖）：" + ex.Message); }
                }

                try
                {
                    string boundary = "----PhrozenArco" + DateTime.Now.Ticks.ToString("x");
                    byte[] body = Multipart.BuildForRoot(boundary, content, name, "config");
                    Conn.Request("POST", baseUrl + "/server/files/upload", apiKey, body,
                        "multipart/form-data; boundary=" + boundary);
                    say("  已上传 " + name + "（" + content.Length + " 字节" +
                        (existing != null && existing.Length > 0 ? "，覆盖原文件" : "，原文件不存在") + "）");
                }
                catch (Exception ex)
                {
                    say("  ！上传 " + name + " 失败：" + ex.Message);
                }
            }

            // ---- 2. printer.cfg: back up, then add missing includes
            string printerCfg = null;
            try { printerCfg = Conn.Get(baseUrl + "/server/files/config/printer.cfg", apiKey); }
            catch (Exception ex) { say("  ！读取 printer.cfg 失败：" + ex.Message); return; }
            if (printerCfg == null) { say("  ！printer.cfg 为空"); return; }

            string backupName = "printer-" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".cfg.bak";
            try
            {
                string boundary = "----PhrozenArco" + DateTime.Now.Ticks.ToString("x");
                byte[] body = Multipart.BuildForRoot(boundary, Encoding.UTF8.GetBytes(printerCfg), backupName, "config");
                Conn.Request("POST", baseUrl + "/server/files/upload", apiKey, body,
                    "multipart/form-data; boundary=" + boundary);
                say("  已备份 printer.cfg → " + backupName);
            }
            catch (Exception ex) { say("  ！备份失败（继续）：" + ex.Message); }

            string nl = printerCfg.Contains("\r\n") ? "\r\n" : "\n";
            List<string> lines = new List<string>(printerCfg.Replace("\r\n", "\n").Split('\n'));
            bool changed = false;
            int updatedLines = 0;
            foreach (string name in new string[] { "beep.cfg", "addon.cfg" })
            {
                bool present = false;
                foreach (string line in lines)
                {
                    string t = line.Trim().ToLowerInvariant();
                    if (t.StartsWith("[include") && t.Contains(name.ToLowerInvariant()))
                    { present = true; break; }
                }
                if (present) { say("  printer.cfg 已包含 " + name + "（无需修改）"); continue; }

                // Insert directly AFTER the last existing [include ...] line so the
                // Klipper load order stays identical to the vendor's original file.
                int lastInclude = -1;
                for (int i = 0; i < lines.Count; i++)
                    if (lines[i].TrimStart().StartsWith("[include", StringComparison.OrdinalIgnoreCase)) lastInclude = i;

                int at = lastInclude >= 0 ? lastInclude + 1 : 0;
                lines.Insert(at, "[include " + name + "]");
                changed = true;
                updatedLines++;
                say("  已在 printer.cfg 第 " + (at + 1) + " 行插入 [include " + name + "]（紧跟现有 include，保持加载顺序）");
            }

            if (changed)
            {
                string updated = string.Join(nl, lines.ToArray());
                // sanity guard: never shrink the file dramatically
                if (updated.Length < printerCfg.Length * 0.5)
                {
                    say("  ！更新后文件明显变小（" + printerCfg.Length + " → " + updated.Length + "），已放弃写入");
                    return;
                }
                try
                {
                    string boundary = "----PhrozenArco" + DateTime.Now.Ticks.ToString("x");
                    byte[] body = Multipart.BuildForRoot(boundary, Encoding.UTF8.GetBytes(updated), "printer.cfg", "config");
                    Conn.Request("POST", baseUrl + "/server/files/upload", apiKey, body,
                        "multipart/form-data; boundary=" + boundary);
                    say("  printer.cfg 已更新（" + printerCfg.Length + " → " + updated.Length + " 字节）");
                }
                catch (Exception ex) { say("  ！写 printer.cfg 失败：" + ex.Message); return; }
            }

            // ---- 3. restart Klipper so the macros load
            if (restart)
            {
                try
                {
                    Conn.Request("POST", baseUrl + "/printer/gcode/script?script=FIRMWARE_RESTART", apiKey, new byte[0]);
                    say("  已发送 FIRMWARE_RESTART，正在等待 Klipper 就绪…");
                    string state = "unknown";
                    for (int i = 0; i < 30; i++)
                    {
                        System.Threading.Thread.Sleep(1500);
                        try
                        {
                            string json = Conn.Get(baseUrl + "/server/info", apiKey);
                            if (json != null)
                            {
                                int k = json.IndexOf("klippy_state");
                                if (k > 0)
                                {
                                    int q1 = json.IndexOf('"', k + 13);
                                    int q2 = json.IndexOf('"', q1 + 1);
                                    state = json.Substring(q1 + 1, q2 - q1 - 1);
                                }
                            }
                        }
                        catch { }
                        if (state == "ready" || state == "error") break;
                    }
                    if (state == "ready") say("  Klipper 已就绪（ready），宏已生效");
                    else if (state == "error")
                    {
                        say("  ！Klipper 启动失败（error）——请在 Fluidd 的 KLIPPY.LOG 查看原因，");
                        say("     并用 config 目录里的 printer-*.cfg.bak 还原 printer.cfg 后点「重启 Klipper」");
                    }
                    else say("  Klipper 状态：" + state + "（可能仍在启动，稍等后到 Fluidd 查看）");
                }
                catch (Exception ex) { say("  ！重启失败（可在 Fluidd 里手动重启）：" + ex.Message); }
            }
            else
            {
                say("  未自动重启：请在 Fluidd 点「重启」或执行 FIRMWARE_RESTART");
            }

            say("");
            say("完成后可以在 Fluidd 控制台输入 STAR 测试蜂鸣器；"
                + "左右 Z 调平执行 Z_TILT_ADJUST。");
        }

        private static string NormalizeHostStatic(string ip) { return Conn.NormalizeWebUrl(ip, "").Replace("http://", "").Replace("https://", "").TrimEnd('/'); }

        private static byte[] LoadEmbeddedCfg(string name, string payloadDir)
        {
            // 1) on-disk copy (normal install flow: payload already extracted)
            if (!string.IsNullOrEmpty(payloadDir))
            {
                string p = Path.Combine(payloadDir, "cfg", name);
                if (File.Exists(p)) return File.ReadAllBytes(p);
                // also accept a flat layout
                string p2 = Path.Combine(payloadDir, name);
                if (File.Exists(p2)) return File.ReadAllBytes(p2);
            }

            // 2) embedded resource. The resource name keeps the folder separator the
            //    compiler saw (Windows builds produce "cfg\beep.cfg", not "cfg.beep.cfg"),
            //    so match on the suffix instead of guessing the exact string.
            Assembly asm = Assembly.GetExecutingAssembly();
            string[] candidates = asm.GetManifestResourceNames();
            System.Collections.Generic.List<string> tried = new System.Collections.Generic.List<string>();
            foreach (string key in new string[] { "cfg." + name, "cfg\\" + name, "cfg/" + name })
            {
                tried.Add(key);
                Stream found = asm.GetManifestResourceStream(key);
                if (found != null) using (found) { return ReadAll(found); }
            }
            // suffix match: any resource ending with the file name
            foreach (string res in candidates)
            {
                if (res.EndsWith(name, StringComparison.OrdinalIgnoreCase))
                {
                    using (Stream found = asm.GetManifestResourceStream(res)) { return ReadAll(found); }
                }
            }

            // 3) last resort: pull it out of the embedded payload.zip.
            //    NOTE: read the entry fully into memory BEFORE deleting the temp zip,
            //    otherwise the open stream points at a deleted file and the read fails.
            using (Stream st = asm.GetManifestResourceStream("payload.zip"))
            {
                if (st == null) return null;
                byte[] zipBytes;
                using (MemoryStream ms = new MemoryStream())
                {
                    st.CopyTo(ms);
                    zipBytes = ms.ToArray();
                }
                using (ZipArchive za = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry e in za.Entries)
                    {
                        string entry = e.FullName.Replace('\\', '/');
                        if (entry.Equals("cfg/" + name, StringComparison.OrdinalIgnoreCase)
                            || entry.EndsWith("/cfg/" + name, StringComparison.OrdinalIgnoreCase)
                            || entry.Equals(name, StringComparison.OrdinalIgnoreCase))
                        {
                            using (Stream es = e.Open())
                            {
                                return ReadAll(es);
                            }
                        }
                    }
                }
            }
            return null;
        }

        private static byte[] ReadAll(Stream s)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                s.CopyTo(ms);
                return ms.ToArray();
            }
        }

        /// <summary>
        /// Both start/end G-code flavours are embedded (start_gcode_music.txt,
        /// start_gcode_standard.txt, end_gcode_music.txt, end_gcode_standard.txt), so the
        /// same installer can produce either edition at install time.
        /// </summary>
        private static void ApplyGcodeVariant(string machineDir, string payloadDir, string variant, Action<string> say)
        {
            string v = (variant ?? Program.DefaultVariant).Trim().ToLowerInvariant();
            if (v != "standard" && v != "music") v = Program.DefaultVariant;

            string startPath = Path.Combine(payloadDir, "gcode", "start_gcode_" + v + ".txt");
            string endPath = Path.Combine(payloadDir, "gcode", "end_gcode_" + v + ".txt");
            if (!File.Exists(startPath) || !File.Exists(endPath))
            {
                say("  ! 找不到 " + v + " 版 G-code（" + payloadDir + "\\gcode），保持预设原样");
                return;
            }
            string start = File.ReadAllText(startPath, Encoding.UTF8).Replace("\r\n", "\n").TrimEnd('\n');
            string end = File.ReadAllText(endPath, Encoding.UTF8).Replace("\r\n", "\n").TrimEnd('\n');

            int count = 0;
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            foreach (string file in Directory.GetFiles(machineDir, "* nozzle.json"))
            {
                Dictionary<string, object> d = (Dictionary<string, object>)ser.DeserializeObject(File.ReadAllText(file, Encoding.UTF8));
                d["machine_start_gcode"] = start;
                d["machine_end_gcode"] = end;
                File.WriteAllText(file, ser.Serialize(d), new UTF8Encoding(false));
                count++;
            }
            bool hasStar = start.Contains("STAR") || end.Contains("STAR");
            say("  G-code 版本：" + (v == "music" ? "带启动音乐（含 STAR）" : "标准（无 STAR）")
                + "，已写入 " + count + " 个喷嘴预设" + (hasStar ? "" : "，确认无 STAR"));
        }

        private static void PatchNetwork(string machineDir, string ip, string key, Action<string> say)

        {

            string host = NormalizeHost(ip);

            if (host.Length == 0) return;

            string url = "http://" + host;

            int count = 0;

            if (Directory.Exists(machineDir))

            {

                foreach (string file in Directory.GetFiles(machineDir, "* nozzle.json"))

                {

                    JavaScriptSerializer ser = new JavaScriptSerializer();

                    ser.MaxJsonLength = int.MaxValue;

                    Dictionary<string, object> d = (Dictionary<string, object>)ser.DeserializeObject(File.ReadAllText(file, Encoding.UTF8));

                    d["print_host"] = url;

                    d["print_host_webui"] = url;

                    d["host_type"] = "octoprint";

                    if (!string.IsNullOrWhiteSpace(key)) d["printhost_apikey"] = key.Trim();

                    File.WriteAllText(file, ser.Serialize(d), new UTF8Encoding(false));

                    count++;

                }

            }

            say("  局域网直连 → " + url + (string.IsNullOrWhiteSpace(key) ? "（未填访问码）" : "（含访问码）") + "，已写入 " + count + " 个喷嘴预设");

        }

        /// <summary>
        /// Like PatchNetwork but only touches presets that do NOT already carry their own
        /// print_host. Per-printer models (Phrozen Arco-1 etc.) set their own host and must
        /// never be overwritten by the CLI ip value.
        /// </summary>
        private static void PatchNetworkSkipOwnHost(string machineDir, string ip, string key, Action<string> say)
        {
            string host = NormalizeHost(ip);
            if (host.Length == 0) return;
            string url = MoonrakerUrlFor(host);
            int patched = 0, skipped = 0;
            if (Directory.Exists(machineDir))
            {
                foreach (string file in Directory.GetFiles(machineDir, "* nozzle.json"))
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = int.MaxValue;
                    Dictionary<string, object> d = (Dictionary<string, object>)ser.DeserializeObject(File.ReadAllText(file, Encoding.UTF8));
                    object oh;
                    string own = d.TryGetValue("print_host", out oh) ? Convert.ToString(oh) : "";
                    // the bare vendor preset (no "号机" / custom suffix) belongs to no printer
                    string nm = Convert.ToString(d.ContainsKey("name") ? d["name"] : "");
                    if (!nm.Contains("-")) { skipped++; continue; }
                    if (!string.IsNullOrEmpty(own)) { skipped++; continue; }
                    d["print_host"] = url;
                    d["print_host_webui"] = url;
                    d["host_type"] = "octoprint";
                    if (!string.IsNullOrWhiteSpace(key)) d["printhost_apikey"] = key.Trim();
                    File.WriteAllText(file, ser.Serialize(d), new UTF8Encoding(false));
                    patched++;
                }
            }
            say("  基础机型直连 → " + url + "，写入 " + patched + " 个；保留各自 IP 的多打印机机型 " + skipped + " 个");
        }



        private static void InstallAssets(string payloadDir, string chosenDir, Action<string> say)

        {

            List<string> dirs = new List<string>();

            string chosen = (chosenDir ?? "").Trim();

            if (chosen.Length > 0)

            {

                if (!ValidateBambuDir(chosen)) throw new InvalidOperationException("所选目录不是 Bambu Studio 安装目录：\r\n" + chosen + "\r\n\r\n该目录下应能看到 resources\\profiles（也就是 bambu-studio.exe 所在目录）。");

                dirs.Add(chosen.TrimEnd('\\', '/'));

            }

            else

            {

                dirs.AddRange(FindBambuDirs());

                if (dirs.Count == 0) { say("！未自动检测到 Bambu Studio 安装目录，跳过床板/封面图（预设已装好，图会是默认灰板）。请在上方手动选择目录后重试。"); return; }

            }

            List<string> files = new List<string>();

            foreach (string name in new string[] { "Phrozen Arco_buildplate_model.stl", "Phrozen Arco_buildplate_texture.png", "Phrozen Arco_cover.png" })

                files.Add(Path.Combine(payloadDir, Program.Vendor, name));



            bool needElevation = false;

            foreach (string bambu in dirs)

            {

                string dest = Path.Combine(bambu, "resources", "profiles", Program.Vendor);

                bool upToDate = true;

                foreach (string f in files)

                {

                    string target = Path.Combine(dest, Path.GetFileName(f));

                    if (!File.Exists(target) || new FileInfo(target).Length != new FileInfo(f).Length) { upToDate = false; break; }

                }

                if (upToDate) { say("图片已是最新，跳过 " + dest); continue; }

                try

                {

                    Directory.CreateDirectory(dest);

                    foreach (string f in files) File.Copy(f, Path.Combine(dest, Path.GetFileName(f)), true);

                    TestWrite(dest);

                    say("安装图片 → " + dest + "（床板模型 / 床板贴图 / 封面）");

                }

                catch (UnauthorizedAccessException) { needElevation = true; }

                catch (IOException) { needElevation = true; }

            }

            if (needElevation) RunElevatedAssets(false, chosenDir, say);

        }



        private static void RemoveAssets(string chosenDir, Action<string> say)

        {

            bool needElevation = false;

            List<string> dirs = new List<string>();

            string chosen = (chosenDir ?? "").Trim();

            if (chosen.Length > 0 && ValidateBambuDir(chosen)) dirs.Add(chosen.TrimEnd('\\', '/'));

            else dirs.AddRange(FindBambuDirs());

            foreach (string bambu in dirs)

            {

                string dest = Path.Combine(bambu, "resources", "profiles", Program.Vendor);

                if (!Directory.Exists(dest)) continue;

                try { Directory.Delete(dest, true); say("移除图片 " + dest); }

                catch { needElevation = true; }

            }

            if (needElevation) RunElevatedAssets(true, chosenDir, say);

        }



        private static void RunElevatedAssets(bool uninstall, string chosenDir, Action<string> say)

        {

            say("需要管理员权限写入 Bambu 安装目录，正在请求 UAC ...");

            ProcessStartInfo psi = new ProcessStartInfo();

            psi.FileName = Application.ExecutablePath;

            string dirArg = string.IsNullOrEmpty(chosenDir) ? "" : " \"" + chosenDir + "\"";

            psi.Arguments = (uninstall ? "/assets /u" : "/assets") + dirArg;

            psi.UseShellExecute = true;

            psi.Verb = "runas";

            try

            {

                using (Process p = Process.Start(psi)) { p.WaitForExit(120000); }

                string logFile = Path.Combine(Path.GetTempPath(), "PhrozenArco-Assets.log");

                if (File.Exists(logFile))

                {

                    foreach (string line in File.ReadAllLines(logFile)) if (line.Trim().Length > 0) say("  " + line);

                }

                say("  图片步骤完成（若 UAC 被拒绝，床板/封面会是默认样式，预设不受影响）");

            }

            catch (Exception ex) { say("  ! 提权取消/失败：" + ex.Message + "（预设已装好，图是默认样式）"); }

        }



        private static void TestWrite(string dir)

        {

            string probe = Path.Combine(dir, ".write-test");

            File.WriteAllText(probe, "x");

            File.Delete(probe);

        }



        public static string AssetsOnly(bool uninstall, string chosenDir)

        {

            StringBuilder sb = new StringBuilder();

            string temp = null;

            try

            {

                if (!uninstall) { temp = Path.Combine(Path.GetTempPath(), "PhrozenArcoAssets-" + Guid.NewGuid().ToString("N").Substring(0, 8)); ExtractPayload(temp); }

                List<string> dirs = new List<string>();

                string chosen = (chosenDir ?? "").Trim();

                if (chosen.Length > 0)

                {

                    if (!ValidateBambuDir(chosen)) throw new InvalidOperationException("not a Bambu Studio folder: " + chosen);

                    dirs.Add(chosen.TrimEnd('\\', '/'));

                }

                else

                {

                    dirs.AddRange(FindBambuDirs());

                    if (dirs.Count == 0) throw new InvalidOperationException("Bambu Studio not found");

                }

                foreach (string bambu in dirs)

                {

                    string dest = Path.Combine(bambu, "resources", "profiles", Program.Vendor);

                    if (uninstall)

                    {

                        if (Directory.Exists(dest)) { Directory.Delete(dest, true); sb.AppendLine("removed " + dest); }

                    }

                    else

                    {

                        Directory.CreateDirectory(dest);

                        foreach (string name in new string[] { "Phrozen Arco_buildplate_model.stl", "Phrozen Arco_buildplate_texture.png", "Phrozen Arco_cover.png" })

                            File.Copy(Path.Combine(temp, Program.Vendor, name), Path.Combine(dest, name), true);

                        sb.AppendLine("copied artwork -> " + dest);

                    }

                }

                return sb.ToString();

            }

            finally { try { if (temp != null && Directory.Exists(temp)) Directory.Delete(temp, true); } catch { } }

        }



        public static bool ValidateBambuDir(string dir)

        {

            try

            {

                if (string.IsNullOrWhiteSpace(dir)) return false;

                string d = dir.Trim().Trim('"').TrimEnd('\\', '/');

                if (!Directory.Exists(d)) return false;

                if (!Directory.Exists(Path.Combine(d, "resources", "profiles"))) return false;

                if (!File.Exists(Path.Combine(d, "bambu-studio.exe"))) return false;

                return true;

            }

            catch { return false; }

        }



        public static string SavedDirFileFor(string name)
        {
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PhrozenArcoCompat");
            return Path.Combine(root, name);
        }

        private static string SavedDirFile()

        {

            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PhrozenArcoCompat");

            return Path.Combine(root, "bambu-dir.txt");

        }



        public static string LoadSavedDir()

        {

            try

            {

                string f = SavedDirFile();

                if (!File.Exists(f)) return "";

                string s = File.ReadAllText(f).Trim();

                return ValidateBambuDir(s) ? s : "";

            }

            catch { return ""; }

        }



        public static void SaveDir(string dir)

        {

            try

            {

                if (!ValidateBambuDir(dir)) return;

                string f = SavedDirFile();

                Directory.CreateDirectory(Path.GetDirectoryName(f));

                File.WriteAllText(f, dir.Trim(), new UTF8Encoding(false));

            }

            catch { }

        }



        // ---------------------------------------------------------------- helpers

        private static void KillBambu(Action<string> say)

        {

            Process[] procs = Process.GetProcessesByName("bambu-studio");

            if (procs.Length == 0) return;

            say("检测到 Bambu Studio 正在运行，先关闭...");

            foreach (Process p in procs) { try { p.CloseMainWindow(); } catch { } }

            System.Threading.Thread.Sleep(2500);

            foreach (Process p in Process.GetProcessesByName("bambu-studio")) { try { p.Kill(); } catch { } }

            System.Threading.Thread.Sleep(1500);

        }



        private static void RemoveVendor(string dir, Action<string> say)

        {

            string systemDir = Path.Combine(dir, "system");

            string vendorDir = Path.Combine(systemDir, Program.Vendor);

            string vendorJson = Path.Combine(systemDir, Program.Vendor + ".json");

            if (Directory.Exists(vendorDir)) { Directory.Delete(vendorDir, true); say("  移除旧预设 " + vendorDir); }

            if (File.Exists(vendorJson)) { File.Delete(vendorJson); say("  移除旧预设 " + vendorJson); }

        }



        private static void CopyDir(string from, string to)

        {

            Directory.CreateDirectory(to);

            foreach (string file in Directory.GetFiles(from))

                File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);

            foreach (string dir in Directory.GetDirectories(from))

                CopyDir(dir, Path.Combine(to, Path.GetFileName(dir)));

        }



        private static void ExtractPayload(string target)

        {

            Assembly asm = Assembly.GetExecutingAssembly();

            using (Stream stream = asm.GetManifestResourceStream("payload.zip"))

            {

                if (stream == null) throw new InvalidOperationException("安装包损坏：找不到内置预设数据。");

                string zip = Path.Combine(Path.GetTempPath(), "PhrozenArcoSetup-" + Guid.NewGuid().ToString("N") + ".zip");

                using (FileStream fs = File.Create(zip)) stream.CopyTo(fs);

                Directory.CreateDirectory(target);

                ZipFile.ExtractToDirectory(zip, target);

                File.Delete(zip);

            }

        }



        private static void BindDefault(string confPath)

        {

            string raw = File.ReadAllText(confPath, Encoding.UTF8);

            const string marker = "# MD5 checksum";

            int idx = raw.IndexOf(marker, StringComparison.Ordinal);

            string body = idx >= 0 ? raw.Substring(0, idx) : raw;



            JavaScriptSerializer ser = new JavaScriptSerializer();

            ser.MaxJsonLength = int.MaxValue;

            Dictionary<string, object> root = (Dictionary<string, object>)ser.DeserializeObject(body);



            Dictionary<string, object> presets;

            if (root.ContainsKey("presets") && root["presets"] is Dictionary<string, object>)

                presets = (Dictionary<string, object>)root["presets"];

            else { presets = new Dictionary<string, object>(); root["presets"] = presets; }

            presets["machine"] = Program.Machine;

            presets["process"] = Program.Process;

            presets["filaments"] = new object[] { Program.Filament };

            presets["filament_colors"] = "#00AE42";

            presets["filament_multi_colors"] = "#00AE42";

            presets["filament_color_types"] = "0";

            presets["filament_is_mixed"] = "0";

            presets["filament_mixed_components"] = "";

            presets["filament_mixed_gradient"] = "0";

            presets["filament_mixed_gradient_curve"] = "\"\"";

            presets["filament_mixed_gradient_per_part"] = "0";

            presets["filament_mixed_gradient_range"] = "";

            presets["filament_mixed_sublayer_ratios"] = "";



            List<object> models = new List<object>();

            models.Add(new Dictionary<string, object> { { "model", "Phrozen Arco" }, { "nozzle_diameter", "0.2;0.4;0.6" }, { "vendor", Program.Vendor } });

            // every saved printer gets one entry per selected nozzle, matching the
            // models generated in BuildPrinterModels ("1号机-0.4", "1号机-0.6", ...)
            try
            {
                foreach (PrinterEntry pe in PrinterStore.Load())
                {
                    List<string> nos = (pe.Nozzles != null && pe.Nozzles.Count > 0)
                        ? pe.Nozzles : new List<string>(new string[] { "0.4" });
                    foreach (string nz in nos)
                    {
                        string modelName = "Phrozen_Arco-" + pe.ModelLabelFor(nz);
                        models.Add(new Dictionary<string, object>
                        {
                            { "model", modelName },
                            { "nozzle_diameter", nz },
                            { "vendor", Program.Vendor }
                        });
                    }
                }
            }
            catch { }

            object existing;

            if (root.TryGetValue("models", out existing) && existing is object[])

            {

                foreach (object m in (object[])existing)

                {

                    Dictionary<string, object> d = m as Dictionary<string, object>;

                    if (d != null && d.ContainsKey("model"))
                    {
                        string mm = Convert.ToString(d["model"]);
                        if (mm == "Phrozen Arco" || mm.StartsWith("Phrozen_Arco-", StringComparison.Ordinal)) continue;
                    }

                    models.Add(m);

                }

            }

            root["models"] = models.ToArray();



            if (root.ContainsKey("nozzle_volume_types") && root["nozzle_volume_types"] is Dictionary<string, object>)

            {

                Dictionary<string, object> nvt = (Dictionary<string, object>)root["nozzle_volume_types"];

                foreach (string nozzle in new string[] { "0.2", "0.4", "0.6" })

                    nvt["Phrozen Arco " + nozzle + " nozzle"] = "Standard";

            }



            string text = ser.Serialize(root);

            byte[] bytes = new UTF8Encoding(false).GetBytes(text);

            string md5;

            using (MD5 algo = MD5.Create()) md5 = BitConverter.ToString(algo.ComputeHash(bytes)).Replace("-", "");



            string bak = confPath + ".bak-arco";

            if (!File.Exists(bak)) File.Copy(confPath, bak, true);

            File.WriteAllText(confPath, text + "\n" + marker + " " + md5 + "\n", new UTF8Encoding(false));

        }

    }

    // =====================================================================
    //  Printer connection helpers (Moonraker / OctoPrint compatible)
    // =====================================================================
    internal static class Conn
    {
        public const int TimeoutMs = 5000;

        public static string NormalizeWebUrl(string input, string fallback)
        {
            string v = (input ?? "").Trim();
            if (v.Length == 0) return fallback;
            if (!v.Contains("://")) v = "http://" + v;
            return v.TrimEnd('/');
        }

        /// <summary>http://host[:port] — appends :8808 only when host carries no port.</summary>
        public static string FluiddUrlFor(string host)
        {
            string h = (host ?? "").Trim().TrimEnd('/');
            if (h.Length == 0) return "";
            if (!h.Contains("://")) h = "http://" + h;
            string withoutScheme = h.Substring(h.IndexOf("://", StringComparison.Ordinal) + 3);
            int slash = withoutScheme.IndexOf('/');
            string authority = slash >= 0 ? withoutScheme.Substring(0, slash) : withoutScheme;
            bool hasPort = authority.Contains(":");
            return h + (hasPort ? "/" : ":8808/");
        }

        /// <summary>Fluidd config editor page (#/configure) — what the file tab links to.</summary>
        public static string FluiddConfigUrlFor(string host)
        {
            string baseUrl = FluiddUrlFor(host);
            if (baseUrl.Length == 0) return "";
            return baseUrl.TrimEnd('/') + "/#/configure";
        }

        /// <summary>
        /// Base URL for Moonraker. Tries the port the user actually configured first, then
        /// the usual suspects (8808 / 7125 / bare host) so a printer reachable on any of them
        /// still works.
        /// </summary>
        public static string FindMoonrakerBase(string host, string apiKey)
        {
            if (string.IsNullOrWhiteSpace(host)) return "";

            List<string> candidates = new List<string>();
            // if a port was given, that one wins
            string h = host.Trim().TrimEnd('/');
            if (h.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                candidates.Add(h);
                h = h.Substring(h.IndexOf("//") + 2);
            }
            int colon = h.LastIndexOf(':');
            if (colon > 0 && colon < h.Length - 1)
            {
                candidates.Add("http://" + h);
                candidates.Add("http://" + h.Substring(0, colon) + ":8808");
                candidates.Add("http://" + h.Substring(0, colon) + ":7125");
                candidates.Add("http://" + h.Substring(0, colon));
            }
            else
            {
                candidates.Add("http://" + h + ":8808");
                candidates.Add("http://" + h + ":7125");
                candidates.Add("http://" + h);
            }

            foreach (string baseUrl in candidates)
            {
                try
                {
                    string body = Get(baseUrl + "/server/info", apiKey);
                    if (body != null && body.Contains("klippy_state")) return baseUrl;
                }
                catch { }
            }
            // fall back to the plain host so callers still get a URL to show
            return candidates.Count > 0 ? candidates[0] : "http://" + host;
        }

        public static byte[] GetBytes(string url, string apiKey)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = TimeoutMs;
            req.ReadWriteTimeout = TimeoutMs;
            req.Proxy = null;
            if (!string.IsNullOrEmpty(apiKey))
            {
                req.Headers["X-Api-Key"] = apiKey;
                req.Headers["Authorization"] = "Bearer " + apiKey;
            }
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream s = resp.GetResponseStream())
            using (MemoryStream ms = new MemoryStream())
            {
                if (s != null) s.CopyTo(ms);
                return ms.ToArray();
            }
        }

        public static string Get(string url, string apiKey)
        {
            return Request("GET", url, apiKey, null);
        }

        public static string Request(string method, string url, string apiKey, byte[] body, string contentType = null)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Timeout = TimeoutMs;
            req.ReadWriteTimeout = TimeoutMs;
            req.Proxy = null;
            req.AllowAutoRedirect = true;
            if (!string.IsNullOrEmpty(apiKey))
            {
                req.Headers["X-Api-Key"] = apiKey;
                req.Headers["Authorization"] = "Bearer " + apiKey;
            }
            if (body != null)
            {
                req.ContentType = contentType ?? "application/octet-stream";
                req.ContentLength = body.Length;
                using (Stream s = req.GetRequestStream()) s.Write(body, 0, body.Length);
            }
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                return sr.ReadToEnd();
        }

        public static List<string> Probe(string host, string apiKey)
        {
            List<string> lines = new List<string>();
            string[] urls = new string[]
            {
                "http://" + host + "/api/version",
                "http://" + host + ":8808/server/info",
                "http://" + host + "/server/info",
                "http://" + host + "/server/files/list?root=gcodes"
            };
            bool any = false;
            foreach (string url in urls)
            {
                try
                {
                    string body = Get(url, apiKey);
                    if (body == null) body = "";
                    if (body.Length > 200) body = body.Substring(0, 200);
                    lines.Add("  OK   " + url);
                    lines.Add("       " + body.Replace("\r", " ").Replace("\n", " "));
                    if (url.EndsWith("server/info") || url.Contains(":8808") || url.Contains(":7125")) any = true;
                }
                catch (Exception ex)
                {
                    lines.Add("  --   " + url + "  (" + ex.Message + ")");
                }
            }
            lines.Add(any
                ? "→ Moonraker 可用：可以「打开 Fluidd」和「上传/下载文件」。"
                : "→ 都不通：确认打印机开了局域网模式、IP 正确、电脑和打印机同网段。");
            return lines;
        }
    }

    // =====================================================================
    //  Fluidd tab: embedded WebBrowser pointing at the printer's own web UI
    // =====================================================================
    internal sealed class FluiddTab : UserControl
    {
        private readonly SetupForm _owner;
        private readonly TextBox _url;
        private readonly Label _status;
        private readonly Panel _host;

        private Microsoft.Web.WebView2.WinForms.WebView2 _web;

        public FluiddTab(SetupForm owner)
        {
            _owner = owner;
            Dock = DockStyle.Fill;
            Padding = new Padding(8);

            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 40;
            Controls.Add(bar);

            Label l = new Label();
            l.Text = "Fluidd 地址：";
            l.AutoSize = true;
            l.Location = new Point(6, 12);
            bar.Controls.Add(l);

            _url = new TextBox();
            _url.Location = new Point(96, 9);
            _url.Width = 360;
            bar.Controls.Add(_url);

            Button go = new Button();
            go.Text = "打开 / 刷新";
            go.SetBounds(464, 7, 100, 28);
            go.Click += delegate { Navigate(); };
            bar.Controls.Add(go);

            Button fromIp = new Button();
            fromIp.Text = "用上面的 IP";
            fromIp.SetBounds(572, 7, 104, 28);
            fromIp.Click += delegate
            {
                string host = _owner.PrinterHost;
                if (host.Length == 0) { _status.Text = "先在「安装」页填打印机 IP。"; return; }
                _url.Text = Conn.FluiddUrlFor(host);
                SetupForm.SaveFluiddUrl(_url.Text);
                Navigate();
            };
            bar.Controls.Add(fromIp);

            Button save = new Button();
            save.Text = "保存地址";
            save.SetBounds(684, 7, 96, 28);
            save.Click += delegate
            {
                SetupForm.SaveFluiddUrl(_url.Text);
                _status.Text = "已保存，下次打开自动带出。";
            };
            bar.Controls.Add(save);

            _host = new Panel();
            _host.Dock = DockStyle.Fill;
            _host.BackColor = Color.White;
            Controls.Add(_host);

            _status = new Label();
            _status.Dock = DockStyle.Bottom;
            _status.Height = 24;
            _status.ForeColor = Color.DimGray;
            Controls.Add(_status);

            _url.Text = SetupForm.LoadFluiddUrl();
        }

        public void LoadPrinter(string host, string apiKey)
        {
            if (!string.IsNullOrWhiteSpace(host) && string.IsNullOrWhiteSpace(_url.Text))
                _url.Text = Conn.FluiddUrlFor(host);
            if (string.IsNullOrWhiteSpace(host)) { _status.Text = "先在「安装」页填打印机 IP。"; return; }
            Navigate();
        }

        /// <summary>A WebView2 added to a hidden tab page starts with a 0x0 size; force it to fill the host.</summary>
        private void LayoutWeb()
        {
            if (_web == null) return;
            try
            {
                _web.Bounds = new Rectangle(0, 0, Math.Max(1, _host.ClientSize.Width), Math.Max(1, _host.ClientSize.Height));
                _web.Visible = true;
                _host.PerformLayout();
            }
            catch { }
        }

        private void EnsureView()
        {
            if (_web != null) return;
            _web = new Microsoft.Web.WebView2.WinForms.WebView2();
            _web.Dock = DockStyle.Fill;
            _host.Controls.Add(_web);
            _host.SizeChanged += delegate { LayoutWeb(); };
        }

        private string _pendingUrl;

        public void Navigate()
        {
            string url = Conn.NormalizeWebUrl(_url.Text, "");
            if (url.Length == 0) { _status.Text = "地址为空。"; return; }
            SetupForm.SaveFluiddUrl(url);
            _pendingUrl = url;
            try
            {
                EnsureView();
                if (_web.CoreWebView2 != null)
                {
                    _web.CoreWebView2.Navigate(url);
                    _status.Text = "正在加载：" + url;
                    return;
                }
                _status.Text = "正在初始化内嵌浏览器...";
                _owner.Append("Fluidd 初始化中：" + url);
                EnsureCoreAsync(url);
            }
            catch (Exception ex)
            {
                _status.Text = "内嵌渲染失败：" + ex.Message;
                _owner.Append("WebView2 失败：" + ex.GetType().Name + " " + ex.Message);
                ShowFallback(url);
            }
        }

        private async void EnsureCoreAsync(string url)
        {
            try
            {
                var env = PhrozenArcoSetup.WebView2Bootstrap.Env as Microsoft.Web.WebView2.Core.CoreWebView2Environment;
                await _web.EnsureCoreWebView2Async(env);
                LayoutWeb();
                _web.CoreWebView2.Navigate(url);
                _status.Text = "已加载：" + url;
                _owner.Append("Fluidd 已加载：" + url);
            }
            catch (Exception ex)
            {
                _status.Text = "内嵌浏览器初始化失败：" + ex.Message;
                _owner.Append("WebView2 失败：" + ex.GetType().Name + " " + ex.Message);
                ShowFallback(url);
            }
        }

        private void ShowFallback(string url)
        {
            _host.Controls.Clear();
            Label lab = new Label();
            lab.Dock = DockStyle.Fill;
            lab.TextAlign = ContentAlignment.MiddleCenter;
            lab.ForeColor = Color.DimGray;
            lab.Text = "无法在窗口内嵌显示 Fluidd。\r\n\r\n" +
                       "需要 Microsoft Edge WebView2 Runtime（Win10/11 一般自带）：\r\n" +
                       "https://go.microsoft.com/fwlink/p/?LinkId=2124703\r\n\r\n" +
                       "点下面的按钮可以先用系统浏览器打开。";
            _host.Controls.Add(lab);
            Button open = new Button();
            open.Text = "用系统浏览器打开";
            open.SetBounds(10, 10, 170, 30);
            open.Click += delegate { Program.OpenFluiddWindow(url); };
            _host.Controls.Add(open);
            _status.Text = "内嵌失败，已提供外部打开入口。";
        }
    }

    /// <summary>
    /// WebView2 SDK ships as two managed DLLs plus a native loader. To keep the
    /// installer a single .exe, they are embedded as resources and unpacked next to
    /// the running executable on first use (AssemblyResolve handles the managed ones,
    /// LoadLibrary the native loader).
    /// </summary>
    internal static class WebView2Bootstrap
    {
        private static string _dir;

        public static object Env;   // CoreWebView2Environment, stored as object so JIT never resolves it early

        private static bool _hooked;

        public static void Init()
        {
            // Step 1: install the resolver + unpack the DLLs. This method must not
            // reference WebView2 types, otherwise the JIT resolves them too early.
            HookResolver();
            string logFile = Path.Combine(Path.GetTempPath(), "PhrozenArco-WebView2.log");
            try
            {
                File.AppendAllText(logFile, "bootstrap start " + DateTime.Now + "\r\n");
                File.AppendAllText(logFile, "resolver hooked, dir=" + _dir + "\r\n");
            }
            catch { }
            // Step 2: create the environment through reflection so no WebView2 type
            // appears in this method body.
            try
            {
                Env = CreateEnvReflectively();
                File.AppendAllText(logFile, "env OK\r\n");
            }
            catch (Exception ex)
            {
                _lastError = ex.ToString();
                try { File.AppendAllText(logFile, "FAILED: " + ex + "\r\n"); } catch { }
            }
        }

        private static object CreateEnvReflectively()
        {
            Assembly core = Assembly.LoadFrom(Path.Combine(_dir, "Microsoft.Web.WebView2.Core.dll"));
            Type envType = core.GetType("Microsoft.Web.WebView2.Core.CoreWebView2Environment");
            MethodInfo create = envType.GetMethod("CreateAsync", new Type[]
            {
                typeof(string), typeof(string),
                core.GetType("Microsoft.Web.WebView2.Core.CoreWebView2EnvironmentOptions")
            });
            object task = create.Invoke(null, new object[] { null, UserDataFolder(), null });
            object result = task.GetType().GetProperty("Result").GetValue(task, null);
            return result;
        }

        /// <summary>Installs the assembly resolver and unpacks the SDK. No WebView2 types here.</summary>
        private static void HookResolver()
        {
            if (_hooked) return;
            _hooked = true;
            _dir = Path.Combine(Path.GetTempPath(), "PhrozenArcoCompat.WebView2");
            Directory.CreateDirectory(_dir);

            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            try
            {
                Extract("Microsoft.Web.WebView2.Core.dll");
                Extract("Microsoft.Web.WebView2.WinForms.dll");
                Extract("WebView2Loader.dll");
                string loader = Path.Combine(_dir, "WebView2Loader.dll");
                if (File.Exists(loader)) LoadLibrary(loader);
            }
            catch (Exception ex)
            {
                _lastError = ex.ToString();
                try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "PhrozenArco-WebView2.log"), "hook FAILED: " + ex + "\r\n"); } catch { }
            }
        }

        private static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            try
            {
                string name = new AssemblyName(args.Name).Name;
                string path = Path.Combine(_dir, name + ".dll");
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            catch { }
            return null;
        }

        public static string UserDataFolder()
        {
            string ud = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                     "PhrozenArcoCompat", "WebView2Data");
            Directory.CreateDirectory(ud);
            return ud;
        }

        private static string _lastError;
        public static string LastError { get { return _lastError; } }

        private static void Extract(string fileName)
        {
            string dest = Path.Combine(_dir, fileName);
            if (File.Exists(dest) && new FileInfo(dest).Length > 0) return;
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(fileName))
            {
                if (s == null) throw new FileNotFoundException("内嵌资源缺失：" + fileName);
                using (FileStream f = File.Create(dest)) s.CopyTo(f);
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string path);
    }

    // =====================================================================
    //  File transfer tab: Moonraker /server/files (upload, download, delete)
    // =====================================================================
    internal sealed class FileTransferTab : UserControl
    {
        private readonly SetupForm _owner;
        private readonly ListView _list;
        private readonly Label _status;
        private readonly TextBox _remoteName;
        private readonly ProgressBar _bar;
        private readonly TextBox _fluiddUrl;
        private readonly TextBox _moonraker;

        public FileTransferTab(SetupForm owner)
        {
            _owner = owner;
            Dock = DockStyle.Fill;
            Padding = new Padding(6);

            Panel fluiddBar = new Panel();
            fluiddBar.Dock = DockStyle.Top;
            fluiddBar.Height = 38;
            Controls.Add(fluiddBar);

            Label fl = new Label();
            fl.Text = "Fluidd 配置页：";
            fl.AutoSize = true;
            fl.Location = new Point(6, 11);
            fluiddBar.Controls.Add(fl);

            _fluiddUrl = new TextBox();
            _fluiddUrl.Location = new Point(96, 8);
            _fluiddUrl.Width = 380;
            _fluiddUrl.Text = SetupForm.LoadFluiddConfigUrl();
            fluiddBar.Controls.Add(_fluiddUrl);

            Button openFluidd = new Button();
            openFluidd.Text = "打开配置页";
            openFluidd.SetBounds(484, 6, 104, 28);
            openFluidd.Click += delegate
            {
                string url = Conn.NormalizeWebUrl(_fluiddUrl.Text, "");
                if (url.Length == 0) { _status.Text = "先填 Fluidd 地址。"; return; }
                SetupForm.SaveFluiddUrl(url);
                Program.OpenFluiddWindow(url);
                _owner.Append("打开 Fluidd：" + url);
            };
            fluiddBar.Controls.Add(openFluidd);

            Button autoFluidd = new Button();
            autoFluidd.Text = "用上面的 IP";
            autoFluidd.SetBounds(594, 6, 104, 28);
            autoFluidd.Click += delegate
            {
                string host = _owner.PrinterHost;
                if (host.Length == 0) { _status.Text = "先在「安装」页填打印机 IP。"; return; }
                _fluiddUrl.Text = Conn.FluiddConfigUrlFor(host);
                SetupForm.SaveFluiddConfigUrl(_fluiddUrl.Text);
            };
            fluiddBar.Controls.Add(autoFluidd);

            Label moonLabel = new Label();
            moonLabel.Text = "Moonraker：";
            moonLabel.AutoSize = true;
            moonLabel.Location = new Point(706, 11);
            fluiddBar.Controls.Add(moonLabel);

            _moonraker = new TextBox();
            _moonraker.Location = new Point(790, 8);
            _moonraker.Width = 250;
            _moonraker.Text = SetupForm.LoadMoonrakerUrl();
            fluiddBar.Controls.Add(_moonraker);

            Button saveUrls = new Button();
            saveUrls.Text = "保存";
            saveUrls.SetBounds(1046, 6, 70, 28);
            saveUrls.Click += delegate
            {
                SetupForm.SaveFluiddConfigUrl(_fluiddUrl.Text);
                SetupForm.SaveMoonrakerUrl(_moonraker.Text);
                _status.Text = "Fluidd / Moonraker 地址已保存（留空 Moonraker = 自动探测）。";
            };
            fluiddBar.Controls.Add(saveUrls);

            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 40;
            Controls.Add(bar);

            Button up = new Button();
            up.Text = "上传文件…";
            up.SetBounds(4, 7, 100, 28);
            up.Click += delegate { UploadFile(); };
            bar.Controls.Add(up);

            Label l = new Label();
            l.Text = "目标文件名：";
            l.AutoSize = true;
            l.Location = new Point(112, 12);
            bar.Controls.Add(l);

            _remoteName = new TextBox();
            _remoteName.Location = new Point(192, 9);
            _remoteName.Width = 260;
            _remoteName.Text = "model.gcode";
            bar.Controls.Add(_remoteName);

            Button down = new Button();
            down.Text = "下载选中";
            down.SetBounds(462, 7, 100, 28);
            down.Click += delegate { DownloadSelected(); };
            bar.Controls.Add(down);

            Button del = new Button();
            del.Text = "删除选中";
            del.SetBounds(570, 7, 100, 28);
            del.Click += delegate { DeleteSelected(); };
            bar.Controls.Add(del);

            Button refresh = new Button();
            refresh.Text = "刷新列表";
            refresh.SetBounds(678, 7, 100, 28);
            refresh.Click += delegate { RefreshFiles(_owner.PrinterHost); };
            bar.Controls.Add(refresh);

            _bar = new ProgressBar();
            _bar.SetBounds(786, 9, 160, 24);
            _bar.Style = ProgressBarStyle.Continuous;
            bar.Controls.Add(_bar);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            _list.View = View.Details;
            _list.FullRowSelect = true;
            _list.GridLines = true;
            _list.MultiSelect = false;
            _list.Columns.Add("文件名", 360);
            _list.Columns.Add("大小", 110, HorizontalAlignment.Right);
            _list.Columns.Add("修改时间", 170);
            Controls.Add(_list);

            _status = new Label();
            _status.Dock = DockStyle.Bottom;
            _status.Height = 44;
            _status.ForeColor = Color.DimGray;
            _status.Text = "在「安装」页填好打印机 IP / 访问码后点「刷新列表」。列表来自 Moonraker 的 gcodes。";
            Controls.Add(_status);
        }

        public void RefreshFiles(string host)
        {
            if (string.IsNullOrWhiteSpace(host)) { _status.Text = "先在「安装」页填打印机 IP。"; return; }
            try
            {
                string apiKey = _owner.ApiKey;
                string baseUrl = MoonrakerBase(host);
                string json = Conn.Get(baseUrl + "/server/files/list?root=gcodes", apiKey);
                List<PrintableFile> files = PrintableFile.ParseList(json);
                _list.BeginUpdate();
                _list.Items.Clear();
                foreach (PrintableFile f in files)
                {
                    ListViewItem item = new ListViewItem(f.Name);
                    item.SubItems.Add(FormatSize(f.Size));
                    item.SubItems.Add(f.Modified ?? "");
                    _list.Items.Add(item);
                }
                _list.EndUpdate();
                _status.Text = "已列出 " + files.Count + " 个文件（" + baseUrl + "）。";
                _owner.Append("文件列表：" + files.Count + " 个，来自 " + baseUrl);
            }
            catch (Exception ex)
            {
                _status.Text = "刷新失败：" + ex.Message + "（需要 Moonraker 的 /server/files 接口）";
            }
        }

        private void UploadFile()
        {
            string host = _owner.PrinterHost;
            if (string.IsNullOrWhiteSpace(host)) { MessageBox.Show("先在「安装」页填打印机 IP。", "上传", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "选择要上传到打印机的文件（.gcode / .3mf 等）";
                dlg.Filter = "G-code / 3MF|*.gcode;*.gco;*.g;*.3mf|所有文件|*.*";
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    byte[] data = File.ReadAllBytes(dlg.FileName);
                    string name = _remoteName.Text.Trim();
                    if (name.Length == 0 || name.IndexOf('.') < 0) name = Path.GetFileName(dlg.FileName);
                    string apiKey = _owner.ApiKey;
                    string baseUrl = MoonrakerBase(host);
                    _bar.Value = 30;
                    string boundary = "----PhrozenArco" + DateTime.Now.Ticks.ToString("x");
                    byte[] body = Multipart.Build(boundary, data, Path.GetFileName(dlg.FileName), name);
                    _bar.Value = 60;
                    string resp = Conn.Request("POST", baseUrl + "/server/files/upload", apiKey, body,
                        "multipart/form-data; boundary=" + boundary);
                    _bar.Value = 100;
                    _status.Text = "已上传 " + name + " → " + baseUrl;
                    _owner.Append("上传成功：" + name + " (" + FormatSize(data.Length) + ")");
                    RefreshFiles(host);
                }
                catch (Exception ex)
                {
                    _bar.Value = 0;
                    _status.Text = "上传失败：" + ex.Message;
                }
            }
        }

        private PrintableFile Selected()
        {
            if (_list.SelectedItems.Count == 0) return null;
            return new PrintableFile(_list.SelectedItems[0].Text, 0, null);
        }

        private void DownloadSelected()
        {
            PrintableFile sel = Selected();
            if (sel == null) { MessageBox.Show("先在列表里选一个文件。", "下载", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.FileName = sel.Name;
                dlg.Filter = "所有文件|*.*";
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    string host = _owner.PrinterHost;
                    string apiKey = _owner.ApiKey;
                    string baseUrl = MoonrakerBase(host);
                    string url = baseUrl + "/server/files/gcodes/" + Uri.EscapeDataString(sel.Name);
                    _bar.Value = 40;
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                    req.Timeout = 15000;
                    req.Proxy = null;
                    if (apiKey.Length > 0) { req.Headers["X-Api-Key"] = apiKey; req.Headers["Authorization"] = "Bearer " + apiKey; }
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream s = resp.GetResponseStream())
                    using (FileStream fs = File.Create(dlg.FileName))
                        s.CopyTo(fs);
                    _bar.Value = 100;
                    _status.Text = "已下载到 " + dlg.FileName;
                    _owner.Append("下载成功：" + sel.Name + " → " + dlg.FileName);
                }
                catch (Exception ex)
                {
                    _bar.Value = 0;
                    _status.Text = "下载失败：" + ex.Message;
                }
            }
        }

        private void DeleteSelected()
        {
            PrintableFile sel = Selected();
            if (sel == null) { MessageBox.Show("先在列表里选一个文件。", "删除", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (MessageBox.Show("确定删除打印机上的 " + sel.Name + " ?", "删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                string host = _owner.PrinterHost;
                string apiKey = _owner.ApiKey;
                string baseUrl = MoonrakerBase(host);
                string url = baseUrl + "/server/files/gcodes/" + Uri.EscapeDataString(sel.Name);
                Conn.Request("DELETE", url, apiKey, null);
                _status.Text = "已删除 " + sel.Name;
                RefreshFiles(host);
            }
            catch (Exception ex)
            {
                _status.Text = "删除失败：" + ex.Message;
            }
        }

        private string MoonrakerBase(string host)
        {
            string explicitBase = Conn.NormalizeWebUrl(_moonraker == null ? "" : _moonraker.Text, "");
            if (explicitBase.Length > 0) return explicitBase;
            return Conn.FindMoonrakerBase(host, _owner.ApiKey);
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / 1024.0 / 1024.0).ToString("0.00") + " MB";
        }
    }

    internal sealed class PrintableFile
    {
        public string Name;
        public long Size;
        public string Modified;

        public PrintableFile(string name, long size, string modified)
        {
            Name = name; Size = size; Modified = modified;
        }

        /// <summary>Tiny JSON walker for Moonraker's result list (avoids a heavy serializer dependency).</summary>
        public static List<PrintableFile> ParseList(string json)
        {
            List<PrintableFile> list = new List<PrintableFile>();
            if (string.IsNullOrEmpty(json)) return list;
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            object parsed = ser.DeserializeObject(json);
            Dictionary<string, object> root = parsed as Dictionary<string, object>;
            if (root == null) return list;
            object resultObj;
            IEnumerable<object> items = null;
            if (root.TryGetValue("result", out resultObj))
            {
                items = resultObj as IEnumerable<object>;
            }
            if (items == null) return list;
            foreach (object o in items)
            {
                Dictionary<string, object> d = o as Dictionary<string, object>;
                if (d == null) continue;
                object pathObj, sizeObj, modObj;
                string path = d.TryGetValue("path", out pathObj) ? Convert.ToString(pathObj) : null;
                long size = d.TryGetValue("size", out sizeObj) ? Convert.ToInt64(sizeObj) : 0;
                string mod = d.TryGetValue("modified", out modObj) ? Convert.ToString(modObj) : "";
                if (string.IsNullOrEmpty(path) || path.EndsWith("/")) continue;
                list.Add(new PrintableFile(path, size, mod));
            }
            return list;
        }
    }

    internal static class Multipart
    {
        public static byte[] BuildForRoot(string boundary, byte[] fileData, string fileName, string root)
        {
            return BuildWithRoot(boundary, fileData, fileName, root);
        }

        public static byte[] Build(string boundary, byte[] fileData, string fileName, string remoteName)
        {
            return BuildWithRoot(boundary, fileData, remoteName, "gcodes");
        }

        public static byte[] BuildWithRoot(string boundary, byte[] fileData, string remoteName, string root)
        {
            MemoryStream ms = new MemoryStream();
            Action<string> write = delegate(string text)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                ms.Write(bytes, 0, bytes.Length);
            };
            string b = "--" + boundary + "\r\n";
            write(b);
            write("Content-Disposition: form-data; name=\"root\"\r\n\r\n");
            write(root + "\r\n");
            write(b);
            write("Content-Disposition: form-data; name=\"file\"; filename=\"" + remoteName + "\"\r\n");
            write("Content-Type: application/octet-stream\r\n\r\n");
            ms.Write(fileData, 0, fileData.Length);
            write("\r\n--" + boundary + "--\r\n");
            return ms.ToArray();
        }
    }


    // =====================================================================
    //  Multi-printer model
    // =====================================================================
    internal sealed class PrinterEntry
    {
        public string Name = "";
        public string Host = "";
        public string ApiKey = "";
        public string Note = "";
        /// <summary>Nozzle sizes this printer gets presets for, e.g. ["0.2","0.4"].</summary>
        public List<string> Nozzles = new List<string>();

        public PrinterEntry() { }

        public PrinterEntry(string name, string host, string apiKey, string note)
        {
            Name = name; Host = host; ApiKey = apiKey ?? ""; Note = note ?? "";
            Nozzles.AddRange(AllNozzles);
        }

        public static readonly string[] AllNozzles = new string[] { "0.2", "0.4", "0.6" };

        /// <summary>
        /// Label for one machine model this printer generates.
        /// The nozzle size is ALWAYS appended: "1号机-0.4", "1号机-0.6", "1号机-0.2".
        /// </summary>
        public string ModelLabelFor(string nozzle)
        {
            string d = (Name ?? "").Trim();
            if (d.Length == 0) d = Host;
            int n;
            if (int.TryParse(d, out n)) d = d + "号机";
            return d + "-" + nozzle;
        }

        public string DisplayName
        {
            get
            {
                string n = string.IsNullOrEmpty(Name) ? Host : Name;
                return string.IsNullOrEmpty(Note) ? n : n + "  (" + Note + ")";
            }
        }

        public Dictionary<string, object> ToDict()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["name"] = Name; d["host"] = Host; d["apikey"] = ApiKey; d["note"] = Note;
            d["nozzles"] = Nozzles.ToArray();
            return d;
        }

        public static PrinterEntry FromDict(Dictionary<string, object> d)
        {
            Func<Dictionary<string, object>, string, string> get = delegate(Dictionary<string, object> src, string key)
            {
                object v;
                return src.TryGetValue(key, out v) && v != null ? Convert.ToString(v) : "";
            };
            PrinterEntry e = new PrinterEntry(get(d, "name"), get(d, "host"), get(d, "apikey"), get(d, "note"));
            object nz;
            if (d.TryGetValue("nozzles", out nz) && nz is object[])
            {
                e.Nozzles.Clear();
                foreach (object o in (object[])nz)
                {
                    string v = Convert.ToString(o);
                    if (Array.IndexOf(AllNozzles, v) >= 0 && !e.Nozzles.Contains(v)) e.Nozzles.Add(v);
                }
                if (e.Nozzles.Count == 0) e.Nozzles.AddRange(AllNozzles);
            }
            return e;
        }
    }

    /// <summary>Printers are stored as JSON next to the other settings, so a reinstall keeps them.</summary>
    internal static class PrinterStore
    {
        public static string LastName = "";

        private static string FilePath()
        {
            return Installer.SavedDirFileFor("printers.json");
        }

        public static List<PrinterEntry> Load()
        {
            List<PrinterEntry> list = new List<PrinterEntry>();
            try
            {
                string f = FilePath();
                if (!File.Exists(f)) return list;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                Dictionary<string, object> root = (Dictionary<string, object>)ser.DeserializeObject(File.ReadAllText(f, Encoding.UTF8));
                object last;
                if (root.TryGetValue("last", out last)) LastName = Convert.ToString(last) ?? "";
                object arr;
                if (root.TryGetValue("printers", out arr) && arr is object[])
                {
                    foreach (object o in (object[])arr)
                    {
                        Dictionary<string, object> d = o as Dictionary<string, object>;
                        if (d != null)
                        {
                            PrinterEntry e = PrinterEntry.FromDict(d);
                            if (!string.IsNullOrEmpty(e.Host)) list.Add(e);
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        public static void Save(List<PrinterEntry> list)
        {
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                List<object> arr = new List<object>();
                foreach (PrinterEntry p in list) arr.Add(p.ToDict());
                Dictionary<string, object> root = new Dictionary<string, object>();
                root["last"] = LastName ?? "";
                root["printers"] = arr.ToArray();
                string f = FilePath();
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                File.WriteAllText(f, ser.Serialize(root), new UTF8Encoding(false));
            }
            catch { }
        }
    }

    /// <summary>Small modal dialog to add/edit one printer.</summary>
    internal sealed class PrinterDialog : Form
    {
        private readonly TextBox _name;
        private readonly TextBox _host;
        private readonly TextBox _key;
        private readonly TextBox _note;
        private readonly CheckBox _nz02;
        private readonly CheckBox _nz04;
        private readonly CheckBox _nz06;

        private PrinterDialog(PrinterEntry existing)
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = existing == null ? "添加打印机" : "编辑打印机";
            ClientSize = new Size(470, 216);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei UI", 9f);
            Icon appIcon = null;
            try { appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            if (appIcon != null) Icon = appIcon;

            AddRow("名称：", 16, out _name);
            AddRow("IP / 地址：", 52, out _host);
            AddRow("访问码：", 88, out _key);
            // nozzle row: a plain label + three real checkboxes (no dummy TextBox that
            // would sit on top of them and swallow the clicks)
            Label nzLabel = new Label();
            nzLabel.Text = "喷嘴：";
            nzLabel.SetBounds(16, 127, 72, 20);
            Controls.Add(nzLabel);
            _note = new TextBox();                       // unused, kept for the field
            _note.Visible = false;
            _nz02 = MakeNozzleCheck("0.2", 124, 0);
            _nz04 = MakeNozzleCheck("0.4", 124, 100);
            _nz06 = MakeNozzleCheck("0.6", 124, 200);
            Controls.Add(_nz02); Controls.Add(_nz04); Controls.Add(_nz06);

            Label noteLabel = new Label();
            noteLabel.Text = "备注：";
            noteLabel.SetBounds(16, 159, 72, 20);
            Controls.Add(noteLabel);
            TextBox noteBox = new TextBox();
            noteBox.SetBounds(92, 156, 360, 24);
            noteBox.Name = "noteBox";
            Controls.Add(noteBox);
            _noteBox = noteBox;

            if (existing != null)
            {
                _name.Text = existing.Name;
                _host.Text = existing.Host;
                _key.Text = existing.ApiKey;
                _noteBox.Text = existing.Note;
                _nz02.Checked = existing.Nozzles.Contains("0.2");
                _nz04.Checked = existing.Nozzles.Contains("0.4");
                _nz06.Checked = existing.Nozzles.Contains("0.6");
            }
            else
            {
                _name.Text = "";
                _host.Text = "";
                _nz02.Checked = false;
                _nz04.Checked = true;     // 0.4 is the common default
                _nz06.Checked = false;
            }

            Button ok = new Button();
            ok.Text = "确定";
            ok.SetBounds(240, 180, 100, 28);
            ok.DialogResult = DialogResult.OK;
            ok.Click += delegate { CheckInput(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.SetBounds(348, 180, 100, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private TextBox _noteBox;

        private CheckBox MakeNozzleCheck(string size, int y, int dx = 0)
        {
            CheckBox cb = new CheckBox();
            cb.Text = size + " 喷嘴";
            cb.AutoSize = false;
            cb.SetBounds(92 + dx, y, 96, 22);   // wide enough for "0.2 喷嘴"; no overlap
            return cb;
        }

        private void AddRow(string label, int y, out TextBox box)
        {
            Label l = new Label();
            l.Text = label;
            l.SetBounds(16, y + 3, 72, 20);
            Controls.Add(l);
            box = new TextBox();
            box.SetBounds(92, y, 360, 24);
            Controls.Add(box);
        }

        private void CheckInput()
        {
            if (string.IsNullOrWhiteSpace(_host.Text))
            {
                MessageBox.Show("IP / 地址不能为空。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }
            if (!_nz02.Checked && !_nz04.Checked && !_nz06.Checked)
            {
                MessageBox.Show("至少勾选一个喷嘴尺寸。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
            }
        }

        /// <summary>Returns a new/updated entry, or null when cancelled.</summary>
        public static PrinterEntry Show(IWin32Window owner, PrinterEntry existing)
        {
            using (PrinterDialog dlg = new PrinterDialog(existing))
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK) return null;
                string host = dlg._host.Text.Trim();
                string name = dlg._name.Text.Trim();
                if (name.Length == 0) name = host;
                PrinterEntry created = new PrinterEntry(name, host, dlg._key.Text.Trim(), dlg._noteBox.Text.Trim());
                created.Nozzles.Clear();
                if (dlg._nz02.Checked) created.Nozzles.Add("0.2");
                if (dlg._nz04.Checked) created.Nozzles.Add("0.4");
                if (dlg._nz06.Checked) created.Nozzles.Add("0.6");
                return created;
            }
        }
    }

}

