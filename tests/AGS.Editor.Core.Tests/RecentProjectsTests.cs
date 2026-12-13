using System;
using System.IO;
using System.Linq;

namespace AGS.Editor.Core.Tests
{
    public class RecentProjectsTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ags4mac-recent-" + Guid.NewGuid().ToString("N"));
        private string ListFile => Path.Combine(_dir, "state", "recent.json");

        public RecentProjectsTests() => Directory.CreateDirectory(_dir);

        public void Dispose()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private string MakeGame(string name)
        {
            string file = Path.Combine(_dir, name, "Game.agf");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, "<Game/>");
            return file;
        }

        [Fact]
        public void NewestFirstAndReopeningMovesToTheTopWithoutDuplicate()
        {
            string a = MakeGame("a"), b = MakeGame("b");
            var recent = new RecentProjects(ListFile);
            recent.Add(a);
            recent.Add(b);
            recent.Add(a);
            Assert.Equal(new[] { a, b }, recent.Paths.ToArray());
        }

        [Fact]
        public void ListSurvivesARestart()
        {
            string a = MakeGame("a"), b = MakeGame("b");
            var first = new RecentProjects(ListFile);
            first.Add(a);
            first.Add(b);
            Assert.Equal(new[] { b, a }, new RecentProjects(ListFile).Paths.ToArray());
        }

        [Fact]
        public void KeepsOnlyTheTenNewest()
        {
            var recent = new RecentProjects(ListFile);
            var games = Enumerable.Range(0, 12).Select(i => MakeGame("g" + i)).ToList();
            foreach (string g in games) recent.Add(g);
            Assert.Equal(RecentProjects.MaxEntries, recent.Paths.Count);
            Assert.Equal(games[11], recent.Paths[0]);
            Assert.DoesNotContain(games[0], recent.Paths);
        }

        [Fact]
        public void DeletedProjectsAreSkipped()
        {
            string a = MakeGame("a"), b = MakeGame("b");
            var recent = new RecentProjects(ListFile);
            recent.Add(a);
            recent.Add(b);
            File.Delete(b);
            Assert.Equal(new[] { a }, recent.Paths.ToArray());
        }

        [Fact]
        public void CorruptListFileStartsEmpty()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ListFile));
            File.WriteAllText(ListFile, "not json");
            Assert.Empty(new RecentProjects(ListFile).Paths);
        }
    }
}
