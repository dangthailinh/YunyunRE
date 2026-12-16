using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace YunyunRE
{
    internal sealed class Setup
    {
        internal const string Executable = "Yunyun_Syndrome.exe";
        internal static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
        private static readonly string Root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YunyunRE");
        internal static readonly string Game = Path.Combine(Root, "Game");
        internal static readonly string Target = Path.Combine(Game, Executable);
        private static readonly string DesktopLink = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "YunyunRE.lnk");
        private const string Marker = ".yunyunre-version";
        private const string WrongGame = "Cần bản Steam gốc, build 27023341. Hãy kiểm tra lại tệp ";
        private readonly Action<int, string> progress;

        private sealed class Entry
        {
            public string Name;
            public byte[] Original;
            public byte[] Expected;
            public byte Mode;
            public byte[] Data;
        }

        private readonly List<Entry> files = new List<Entry>();

        internal Setup(Action<int, string> report)
        {
            progress = report;
            using (var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("patch.gz"))
            using (var gzip = new GZipStream(resource, CompressionMode.Decompress))
            using (var reader = new BinaryReader(gzip))
            {
                int count = reader.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    var item = new Entry();
                    item.Name = Encoding.UTF8.GetString(Patch.Blob(reader));
                    if (Path.IsPathRooted(item.Name) || item.Name.Split('\\', '/').Contains(".."))
                        throw new InvalidDataException();
                    item.Original = Patch.Read(reader, 32);
                    item.Mode = reader.ReadByte();
                    item.Expected = item.Mode == 0 ? item.Original : Patch.Read(reader, 32);
                    if (item.Mode != 0)
                        item.Data = Patch.Blob(reader);
                    files.Add(item);
                }
                files.Add(new Entry
                {
                    Name = @"Yunyun_Syndrome_Data\Managed\Denpa.dll",
                    Expected = Patch.Read(reader, 32),
                    Data = Patch.Blob(reader)
                });
                var appId = Encoding.ASCII.GetBytes("2914150");
                using (var sha = new SHA256CryptoServiceProvider())
                    files.Add(new Entry { Name = "steam_appid.txt", Expected = sha.ComputeHash(appId), Data = appId });
            }
        }

        internal static string FindSteamGame()
        {
            const string key = @"HKEY_CURRENT_USER\Software\Valve\Steam";
            var libraries = new List<string>
            {
                Registry.GetValue(key, "SteamPath", null) as string,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam")
            };
            foreach (string steam in libraries.ToArray())
            {
                if (String.IsNullOrEmpty(steam))
                    continue;
                string config = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                try
                {
                    if (!File.Exists(config))
                        continue;
                    foreach (string line in File.ReadLines(config))
                    {
                        var match = Regex.Match(line, "^\\s*\"path\"\\s+\"([^\"]+)\"");
                        if (match.Success)
                            libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            foreach (string library in libraries.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (String.IsNullOrEmpty(library))
                    continue;
                string path = Path.Combine(library, @"steamapps\common\Yunyun_Syndrome");
                if (File.Exists(Path.Combine(path, Executable)))
                    return Path.GetFullPath(path);
            }
            return "";
        }

        private static void CheckDirectory(string path)
        {
            if (Directory.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Thư mục cài đặt là liên kết. Vui lòng kiểm tra " + path);
        }

        internal static bool Installed
        {
            get
            {
                CheckDirectory(Root);
                CheckDirectory(Game);
                string marker = Path.Combine(Game, Marker);
                return File.Exists(marker) && File.ReadAllText(marker) == Version;
            }
        }

        private static void RequireClosed()
        {
            if (Process.GetProcessesByName("Yunyun_Syndrome").Length != 0)
                throw new IOException("Hãy đóng Yunyun Syndrome rồi thử lại.");
        }

        private static bool Matches(Stream stream, byte[] expected)
        {
            using (var sha = new SHA256CryptoServiceProvider())
                return sha.ComputeHash(stream).SequenceEqual(expected);
        }

        private static void Verify(string path, Entry item)
        {
            using (var file = File.OpenRead(path))
                if (!Matches(file, item.Expected))
                    throw new InvalidDataException(item.Original == item.Expected
                        ? WrongGame + item.Name
                        : "Kiểm tra bản vá thất bại ở tệp " + item.Name);
        }

        private void WriteFile(string sourcePath, string destination, Entry item)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write))
            {
                if (item.Original == null)
                {
                    output.Write(item.Data, 0, item.Data.Length);
                    return;
                }
                using (var input = File.OpenRead(Path.Combine(sourcePath, item.Name)))
                {
                    if (item.Mode == 0)
                    {
                        input.CopyTo(output, 1024 * 1024);
                        return;
                    }
                    if (!Matches(input, item.Original))
                        throw new InvalidDataException(WrongGame + item.Name);
                    input.Position = 0;
                    using (var reader = new BinaryReader(input))
                    {
                        if (item.Mode == 2)
                            Patch.ApplyBundle(reader, item.Data, output,
                                (n, total) => progress(5 + 35 * n / total, "Đang cài lời thoại tiếng Việt…"));
                        else
                            Patch.Apply(Patch.Read(reader, checked((int)input.Length)), item.Data, output);
                    }
                }
            }
        }

        internal string Install(string source)
        {
            RequireClosed();
            if (Installed)
            {
                for (int i = 0; i < files.Count; i++)
                {
                    Verify(Path.Combine(Game, files[i].Name), files[i]);
                    progress(100 * (i + 1) / files.Count, "Đang kiểm tra bản đã cài…");
                }
                return CreateShortcut();
            }
            if (Directory.Exists(Game) || File.Exists(Game))
                throw new IOException("Thư mục đích đã có dữ liệu. Hãy chuyển thư mục này sang nơi khác rồi thử lại.\n" + Game);
            if (String.IsNullOrWhiteSpace(source) || !File.Exists(Path.Combine(source, Executable)))
                throw new IOException("Hãy chọn thư mục game Steam chứa " + Executable);
            if (new DriveInfo(Path.GetPathRoot(Root)).AvailableFreeSpace < 4L * 1024 * 1024 * 1024)
                throw new IOException("Cần 4 GB trống trên ổ " + Path.GetPathRoot(Root));
            progress(2, "Đang kiểm tra bộ tệp Steam…");
            foreach (var item in files)
                if (item.Original != null && !File.Exists(Path.Combine(source, item.Name)))
                    throw new FileNotFoundException(WrongGame + item.Name);

            string stage = Path.Combine(Root, "install-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            try
            {
                // Check all patch inputs first, then copy only the stock files on the manifest.
                var ordered = files.OrderByDescending(item => item.Mode).ToArray();
                for (int i = 0; i < ordered.Length; i++)
                {
                    Entry item = ordered[i];
                    string destination = Path.Combine(stage, item.Name);
                    if (item.Mode != 2)
                        progress(41 + 57 * i / files.Count, item.Mode == 1
                            ? "Đang cài DENPA.EXE và các bảng dịch…"
                            : "Đang sao chép và kiểm tra dữ liệu game…");
                    WriteFile(source, destination, item);
                    Verify(destination, item);
                }
                File.WriteAllText(Path.Combine(stage, Marker), Version);
                Directory.Move(stage, Game);
            }
            finally
            {
                if (Directory.Exists(stage))
                    Directory.Delete(stage, true);
            }
            progress(100, "Đã cài xong.");
            return CreateShortcut();
        }

        private static bool Shortcut(bool remove)
        {
            bool exists = File.Exists(DesktopLink);
            if (remove && !exists)
                return true;
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            dynamic link = shell.CreateShortcut(DesktopLink);
            if (exists)
            {
                if (!String.Equals(link.TargetPath, Target, StringComparison.OrdinalIgnoreCase)
                    || !String.IsNullOrEmpty(link.Arguments))
                    return false;
                if (remove)
                    File.Delete(DesktopLink);
            }
            else
            {
                link.TargetPath = Target;
                link.WorkingDirectory = Game;
                link.Description = "YunyunRE · Việt hóa và DENPA.EXE";
                link.Save();
            }
            return true;
        }

        private static string CreateShortcut()
        {
            try
            {
                if (Shortcut(false))
                    return "Đã cài xong. Mở YunyunRE trên Desktop để chơi.";
            }
            catch (Exception) { /* A managed desktop may disallow shortcut creation. */ }
            return "Đã cài xong. Mở game tại " + Target;
        }

        private static void DeleteIfEmpty(string directory)
        {
            if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
                Directory.Delete(directory);
        }

        internal string Uninstall()
        {
            RequireClosed();
            if (!Installed)
                throw new IOException("Chưa tìm thấy bản cài YunyunRE " + Version + ".");
            var directories = new HashSet<string>();
            foreach (var item in files)
            {
                string parent = Path.GetDirectoryName(Path.Combine(Game, item.Name));
                while (parent != Game && directories.Add(parent))
                    parent = Path.GetDirectoryName(parent);
            }
            foreach (string directory in directories.OrderBy(d => d.Length))
                CheckDirectory(directory);

            for (int i = 0; i < files.Count; i++)
            {
                var item = files[i];
                string path = Path.Combine(Game, item.Name);
                progress(100 * i / files.Count, "Đang gỡ các tệp đã cài…");
                if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    continue;
                bool owned;
                using (var stream = File.OpenRead(path))
                    owned = Matches(stream, item.Expected);
                if (owned)
                    File.Delete(path);
            }
            foreach (string directory in directories.OrderByDescending(d => d.Length))
                DeleteIfEmpty(directory);
            try { Shortcut(true); }
            catch (Exception) { /* A shortcut can also be removed manually. */ }
            File.Delete(Path.Combine(Game, Marker));
            DeleteIfEmpty(Game);
            DeleteIfEmpty(Root);
            return Directory.Exists(Game)
                ? "Đã gỡ mod. Các tệp bổ sung hoặc đã chỉnh sửa còn ở " + Game
                : "Đã gỡ YunyunRE. Tiến trình chơi đã được giữ lại.";
        }
    }
}
