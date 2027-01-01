using System.Text;

namespace Lumino.Core;

public static class LuminoLogger
{
    private const long MaxLogBytes = 512 * 1024;
    private static readonly object Sync = new();

    public static void Log(string message)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(AppPaths.DataDir);
                RotateIfNeeded();
                string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}";
                using var fs = new FileStream(
                    AppPaths.LogPath,
                    FileMode.Append,
                    FileAccess.Write,
                    FileShare.ReadWrite | FileShare.Delete);
                using var writer = new StreamWriter(fs, Encoding.UTF8);
                writer.Write(line);
            }
        }
        catch
        {
            // Logging must never crash the application or keepalive worker
        }
    }

    private static void RotateIfNeeded()
    {
        try
        {
            var fi = new FileInfo(AppPaths.LogPath);
            if (!fi.Exists || fi.Length < MaxLogBytes)
                return;

            string backup = AppPaths.LogPath + ".1";
            File.Move(AppPaths.LogPath, backup, overwrite: true);
        }
        catch
        {
            // Ignore rotation failure (e.g. another process momentarily reading)
        }
    }

    public static string ReadTail(int maxLines = 120)
    {
        try
        {
            if (!File.Exists(AppPaths.LogPath))
                return "Aucun journal enregistré.";

            maxLines = Math.Max(1, maxLines);
            var queue = new Queue<string>(maxLines);
            using var fs = new FileStream(
                AppPaths.LogPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(fs, Encoding.UTF8);

            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                if (queue.Count == maxLines)
                    queue.Dequeue();
                queue.Enqueue(line);
            }

            return queue.Count == 0
                ? "Aucun journal enregistré."
                : string.Join(Environment.NewLine, queue);
        }
        catch (Exception ex)
        {
            return $"Lecture du journal impossible : {ex.Message}";
        }
    }

    public static void Clear()
    {
        try
        {
            lock (Sync)
            {
                if (File.Exists(AppPaths.LogPath))
                {
                    using var fs = new FileStream(
                        AppPaths.LogPath,
                        FileMode.Truncate,
                        FileAccess.Write,
                        FileShare.ReadWrite | FileShare.Delete);
                }
            }
        }
        catch
        {
            // Ignore
        }
    }
}
