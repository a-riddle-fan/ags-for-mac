using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace AGS.Editor
{
    /// <summary>
    /// The most recently opened Game.agf files, newest first, kept in a small JSON file so the
    /// File → Open Recent menu survives restarts.
    /// </summary>
    public class RecentProjects
    {
        public const int MaxEntries = 10;

        private readonly string _file;
        private readonly List<string> _paths = new List<string>();

        public RecentProjects(string file)
        {
            _file = file;
            Load();
        }

        /// <summary>Where the editor keeps its list.</summary>
        public static string DefaultFile => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "AGS Editor", "recent.json");

        /// <summary>The remembered project files, newest first, without those that no longer exist.</summary>
        public IReadOnlyList<string> Paths => _paths.Where(File.Exists).ToList();

        /// <summary>Moves (or adds) a project file to the top of the list and saves it.</summary>
        public void Add(string gameFile)
        {
            string full = Path.GetFullPath(gameFile);
            _paths.RemoveAll(p => string.Equals(p, full, StringComparison.Ordinal));
            _paths.Insert(0, full);
            if (_paths.Count > MaxEntries)
                _paths.RemoveRange(MaxEntries, _paths.Count - MaxEntries);
            Save();
        }

        public void Clear()
        {
            _paths.Clear();
            Save();
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(_file)) return;
                string[] stored = JsonSerializer.Deserialize<string[]>(File.ReadAllText(_file));
                if (stored != null)
                    _paths.AddRange(stored.Where(p => !string.IsNullOrEmpty(p)).Distinct().Take(MaxEntries));
            }
            catch (Exception)
            {
                // an unreadable list is not worth failing for: start empty
            }
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_file));
                File.WriteAllText(_file, JsonSerializer.Serialize(_paths));
            }
            catch (Exception)
            {
                // the list is a convenience; a read-only home must not break opening a project
            }
        }
    }
}
