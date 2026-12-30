using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

internal static class DirectTabHost
{
    private const string ExtensionOrigin = "chrome-extension://haoecoeckmblacecepahffagdjngeenn/";
    private const int MaxMessage = 256 * 1024;
    private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

    public static int Main(string[] args)
    {
        Stream input = Console.OpenStandardInput();
        Stream output = Console.OpenStandardOutput();
        try
        {
            if (args.Length == 0 || !String.Equals(args[0], ExtensionOrigin, StringComparison.Ordinal))
                throw new InvalidOperationException("Unauthorized extension origin.");
            byte[] header = ReadExactly(input, 4);
            int length = BitConverter.ToInt32(header, 0);
            if (length <= 0 || length > MaxMessage)
                throw new InvalidOperationException("Invalid message length.");
            var request = Json.Deserialize<Dictionary<string, object>>(
                new UTF8Encoding(false, true).GetString(ReadExactly(input, length)));
            if (request == null || !request.ContainsKey("action"))
                throw new InvalidOperationException("Missing action.");
            string action = request["action"] as string;
            string chrome = FindChrome();
            if (chrome == null)
                throw new FileNotFoundException("Google Chrome was not found. Install Google Chrome.");
            if (action == "status")
            {
                Write(output, new { ok = true });
                return 0;
            }
            if (action != "open" || !request.ContainsKey("url"))
                throw new InvalidOperationException("Unsupported action.");
            string raw = request["url"] as string;
            Uri url;
            if (String.IsNullOrEmpty(raw) || raw.Length > 24000 || raw.IndexOfAny(new[] {'\r', '\n', '\0'}) >= 0 ||
                !Uri.TryCreate(raw, UriKind.Absolute, out url) ||
                !(url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps) ||
                String.IsNullOrEmpty(url.Host))
                throw new InvalidOperationException("Only absolute HTTP and HTTPS URLs are accepted.");

            string directProfile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DirectTabChrome", "DirectProfile");
            Directory.CreateDirectory(directProfile);
            var flags = new[] {
                "--user-data-dir=" + directProfile,
                "--no-proxy-server",
                "--new-window",
                "--no-first-run",
                "--no-default-browser-check",
                "--disable-extensions",
                "--disable-background-mode",
                "--",
                url.AbsoluteUri
            };
            var arguments = new StringBuilder();
            foreach (string flag in flags)
            {
                if (arguments.Length > 0) arguments.Append(' ');
                arguments.Append(Quote(flag));
            }
            var process = Process.Start(new ProcessStartInfo {
                FileName = chrome,
                Arguments = arguments.ToString(),
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(chrome)
            });
            if (process != null) process.Dispose();
            Write(output, new { ok = true });
            return 0;
        }
        catch (Exception ex)
        {
            try { Write(output, new { ok = false, error = ex.Message }); } catch { }
            return 1;
        }
    }

    private static byte[] ReadExactly(Stream stream, int count)
    {
        byte[] buffer = new byte[count];
        int offset = 0;
        while (offset < count)
        {
            int read = stream.Read(buffer, offset, count - offset);
            if (read == 0) throw new EndOfStreamException("Incomplete native message.");
            offset += read;
        }
        return buffer;
    }

    private static void Write(Stream stream, object message)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(Json.Serialize(message));
        byte[] header = BitConverter.GetBytes(bytes.Length);
        stream.Write(header, 0, header.Length);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush();
    }

    // Quote every argument independently using Windows command-line escaping.
    private static string Quote(string value)
    {
        var sb = new StringBuilder("\"");
        int slashes = 0;
        foreach (char ch in value)
        {
            if (ch == '\\') { slashes++; continue; }
            if (ch == '"') { sb.Append('\\', slashes * 2 + 1); sb.Append('"'); }
            else { sb.Append('\\', slashes); sb.Append(ch); }
            slashes = 0;
        }
        sb.Append('\\', slashes * 2);
        sb.Append('"');
        return sb.ToString();
    }

    private static string FindChrome()
    {
        const string appPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe";
        foreach (RegistryHive hive in new[] {RegistryHive.CurrentUser, RegistryHive.LocalMachine})
        {
            foreach (RegistryView view in new[] {RegistryView.Registry64, RegistryView.Registry32})
            {
                try
                {
                    using (var root = RegistryKey.OpenBaseKey(hive, view))
                    using (var key = root.OpenSubKey(appPath))
                    {
                        if (key == null) continue;
                        string path = key.GetValue(null) as string;
                        if (!String.IsNullOrEmpty(path))
                        {
                            path = Environment.ExpandEnvironmentVariables(path).Trim('"');
                            if (File.Exists(path) && String.Equals(Path.GetFileName(path), "chrome.exe", StringComparison.OrdinalIgnoreCase))
                                return path;
                        }
                    }
                }
                catch { }
            }
        }
        foreach (string folder in new[] {
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
        })
        {
            if (String.IsNullOrEmpty(folder)) continue;
            string path = Path.Combine(folder, @"Google\Chrome\Application\chrome.exe");
            if (File.Exists(path)) return path;
        }
        return null;
    }
}
