using System;
using System.IO;
using System.Collections.Generic;

namespace SquadDeathAudio
{
    internal static class Tracks
    {
        // Only enumerate local top-level files. Never use a config string as a path.
        private const long MaxBytes = 96L * 1024 * 1024;
        private static void CheckDirectory(string directory)
        {
            var uri = new Uri(Path.GetFullPath(directory));
            if (!uri.IsFile || uri.IsUnc || (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Audio must be a local directory, not a link.");
        }

        private static bool Eligible(FileInfo f)
        {
            if ((f.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0) return false;
            switch (f.Extension.ToLowerInvariant())
            {
                case ".ogg": case ".mp3": case ".wav": return f.Length > 0 && f.Length <= MaxBytes;
                default: return false;
            }
        }

        internal static string[] Scan(string directory)
        {
            Directory.CreateDirectory(directory);
            CheckDirectory(directory);
            List<string> tracks = new List<string>();
            foreach (FileInfo f in new DirectoryInfo(directory).EnumerateFiles())
            {
                try { if (Eligible(f)) tracks.Add(f.Name); }
                catch (IOException) { } // File removed during enumeration.
                catch (UnauthorizedAccessException) { }
            }
            tracks.Sort(StringComparer.OrdinalIgnoreCase);
            return tracks.ToArray();
        }

        internal static string LocalUri(string folder, string name)
        {
            CheckDirectory(folder);
            if (name != Path.GetFileName(name) || name.Contains(":")) throw new IOException("Invalid audio filename.");
            var info = new FileInfo(Path.Combine(folder, name));
            if (!info.Exists || !Eligible(info)) throw new IOException("Missing, linked or oversized audio.");
            return new Uri(info.FullName).AbsoluteUri;
        }

        internal static int Select(string[] files, string preferred)
        {
            if (files.Length == 0) return -1;
            int index = Array.FindIndex(files, f => string.Equals(f, preferred, StringComparison.OrdinalIgnoreCase));
            return Math.Max(index, 0);
        }
    }

    internal static class Trigger
    {
        internal static bool Matches(object playerSquad, object formerSquad, bool self, bool silent)
        {
            return !silent && !self && formerSquad != null && ReferenceEquals(formerSquad, playerSquad);
        }

        internal static bool Accept(bool overlap, int playing, int pending, int limit)
        {
            return playing + pending < (overlap ? limit : 1);
        }
    }
}
