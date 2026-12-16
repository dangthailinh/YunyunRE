using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("YunyunRE Setup")]
[assembly: AssemblyProduct("YunyunRE")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace YunyunRE
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool owner;
            using (var guard = new Mutex(true, @"Local\YunyunRE-Setup", out owner))
            {
                try
                {
                    if (!owner)
                        throw new IOException("Bộ cài YunyunRE đang chạy.");
                    if (args.Length == 0)
                    {
                        Application.EnableVisualStyles();
                        Application.SetCompatibleTextRenderingDefault(false);
                        Application.Run(new SetupWindow());
                        return 0;
                    }

                    var setup = new Setup((percent, label) => { });
                    string message;
                    if (args[0] == "/install" && args.Length <= 2)
                        message = setup.Install(args.Length == 2 ? args[1] : Setup.FindSteamGame());
                    else if (args.Length == 1 && args[0] == "/uninstall")
                        message = setup.Uninstall();
                    else
                        throw new ArgumentException("YunyunRE-Setup.exe /install [SteamGameDir] | /uninstall");
                    WriteLine(Console.OpenStandardOutput(), message);
                    return 0;
                }
                catch (Exception error)
                {
                    if (args.Length == 0)
                        MessageBox.Show(error.Message, "YunyunRE", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    else
                        WriteLine(Console.OpenStandardError(), error.Message);
                    return 1;
                }
            }
        }

        private static void WriteLine(Stream stream, string message)
        {
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                writer.WriteLine(message);
        }
    }

    internal sealed class SetupWindow : Form
    {
        private static readonly Color Ink = Color.FromArgb(34, 27, 53);
        private static readonly Color PanelColor = Color.FromArgb(57, 46, 81);
        private static readonly Color Mint = Color.FromArgb(133, 247, 220);
        private static readonly Color Pink = Color.FromArgb(255, 166, 213);
        private static readonly Color Muted = Color.FromArgb(210, 198, 232);

        private readonly Label location;
        private readonly TextBox path;
        private readonly Label status;
        private readonly Panel bar;
        private readonly Button primary;
        private readonly Button secondary;
        private string source;
        private bool busy;
        private bool installed;

        internal SetupWindow()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            Text = "YunyunRE  ·  v" + Setup.Version;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            BackColor = Ink;
            ClientSize = new Size(570, 354);

            Caption("YunyunRE", 26, 16, 244, 51, 25, Pink, FontStyle.Bold);
            var platform = Caption("Steam   /   Windows x64", 280, 27, 260, 30, 10, Muted);
            platform.TextAlign = ContentAlignment.MiddleRight;
            Caption("Việt hóa  +  DENPA.EXE", 29, 68, 500, 32, 14, Color.White, FontStyle.Bold);
            location = Caption("", 30, 119, 510, 24, 10, Muted);
            var box = new Panel { Bounds = new Rectangle(30, 146, 510, 38), BackColor = PanelColor };
            path = new TextBox
            {
                Bounds = new Rectangle(11, 8, 488, 24), BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10), ForeColor = Color.White, BackColor = PanelColor,
                ReadOnly = true, TabStop = false
            };
            box.Controls.Add(path);
            Controls.Add(box);
            status = Caption("", 30, 193, 510, 58, 10, Muted);
            var track = new Panel { Bounds = new Rectangle(30, 257, 510, 4), BackColor = PanelColor };
            bar = new Panel { Height = 4, Width = 0, BackColor = Mint, Dock = DockStyle.Left };
            track.Controls.Add(bar);
            Controls.Add(track);

            secondary = MakeButton(30, 206, PanelColor, Color.White);
            primary = MakeButton(250, 290, Mint, Ink);
            primary.Click += PrimaryClick;
            secondary.Click += SecondaryClick;
            AcceptButton = primary;
            FormClosing += (sender, e) => { if (busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
            source = Setup.FindSteamGame();
            RefreshView(null);
            ResumeLayout(false);
        }

        private Label Caption(string text, int x, int y, int width, int height, float size,
                              Color color, FontStyle style = FontStyle.Regular)
        {
            var label = new Label
            {
                Text = text, Bounds = new Rectangle(x, y, width, height), Font = new Font("Segoe UI", size, style),
                ForeColor = color, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true
            };
            Controls.Add(label);
            return label;
        }

        private Button MakeButton(int x, int width, Color background, Color foreground)
        {
            var button = new Button
            {
                Bounds = new Rectangle(x, 283, width, 46), FlatStyle = FlatStyle.Flat,
                BackColor = background, ForeColor = foreground, Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 11, FontStyle.Bold), UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            Controls.Add(button);
            return button;
        }

        private void Report(int percent, string message)
        {
            status.Text = message;
            bar.Width = bar.Parent.ClientSize.Width * percent / 100;
        }

        private void RefreshView(string message)
        {
            installed = Setup.Installed;
            location.Text = installed ? "Thư mục bản mod" : "Thư mục game Steam  ·  Build 27023341";
            path.Text = installed ? Setup.Game : source;
            path.Select(path.TextLength, 0);
            path.ScrollToCaret();
            primary.Text = installed ? "Chơi ngay" : "Cài đặt";
            secondary.Text = installed ? "Gỡ mod" : "Chọn thư mục…";
            string hint = "Cần 4 GB trống. Bộ cài tạo bản chơi riêng và lối tắt trên Desktop.";
            if (String.IsNullOrEmpty(source))
                hint = "Hãy chọn thư mục Steam chứa " + Setup.Executable;
            if (installed)
                hint = "Mở Steam trước khi chơi. Chọn Tiếng Việt trong game rồi bấm DENPA.EXE hoặc F8 ở menu chính.";
            Report(installed ? 100 : 0, message ?? hint);
        }

        private async void PrimaryClick(object sender, EventArgs e)
        {
            if (!installed)
            {
                if (String.IsNullOrEmpty(source) && !ChooseSource())
                    return;
                await ChangeInstallation(false);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(Setup.Target)
                {
                    WorkingDirectory = Setup.Game, UseShellExecute = false
                });
                Close();
            }
            catch (Exception error) { ShowError(error); }
        }

        private bool ChooseSource()
        {
            using (var picker = new FolderBrowserDialog())
            {
                picker.Description = "Chọn thư mục chứa " + Setup.Executable;
                picker.SelectedPath = source;
                picker.ShowNewFolderButton = false;
                if (picker.ShowDialog(this) != DialogResult.OK)
                    return false;
                source = picker.SelectedPath;
                RefreshView(null);
                return true;
            }
        }

        private async void SecondaryClick(object sender, EventArgs e)
        {
            if (!installed)
            {
                ChooseSource();
                return;
            }
            if (MessageBox.Show(this, "Gỡ bản mod và lối tắt trên Desktop? Tiến trình chơi sẽ được giữ lại.",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                await ChangeInstallation(true);
        }

        private void ShowError(Exception error)
        {
            MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private async Task ChangeInstallation(bool remove)
        {
            busy = true;
            primary.Enabled = secondary.Enabled = false;
            primary.Text = remove ? "Đang gỡ…" : "Đang cài…";
            try
            {
                string result = await Task.Run(() =>
                {
                    var setup = new Setup((value, message) => BeginInvoke(new Action<int, string>(Report), value, message));
                    return remove ? setup.Uninstall() : setup.Install(source);
                });
                RefreshView(result);
            }
            catch (Exception error)
            {
                ShowError(error);
                RefreshView(null);
            }
            finally
            {
                busy = false;
                primary.Enabled = secondary.Enabled = true;
            }
        }
    }
}
