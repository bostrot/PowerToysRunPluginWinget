using System;
using System.Collections.Generic;
using System.Linq;

namespace Community.PowerToys.Run.Plugin.Winget.Core
{
    /// <summary>Puts the package the user most likely means at the top.</summary>
    public static class SearchRanking
    {
        public static IReadOnlyList<WingetPackage> Rank(string text, IEnumerable<WingetPackage> packages)
        {
            ArgumentNullException.ThrowIfNull(packages);
            string search = (text ?? string.Empty).Trim();

            // OrderBy is stable: for equal packages the order of winget stays.
            return packages
                .DistinctBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(p => Score(search, p))
                .ThenBy(p => p.Name.Length)
                .ThenBy(p => p.Id.Length)
                .ToList();
        }

        public static int Score(string search, WingetPackage package)
        {
            ArgumentNullException.ThrowIfNull(package);
            if (string.IsNullOrEmpty(search))
            {
                return 0;
            }

            if (Same(package.Id, search))
            {
                return 1000;
            }

            string[] idParts = package.Id.Split('.');
            int name = Math.Max(TextScore(package.Name, search), TextScore(WithoutPublisher(package.Name, idParts[0]), search));
            int id = TextScore(idParts[^1], search);
            int best = Math.Max(name, id);

            if (package.MonikerMatch)
            {
                // All translations of Firefox share the short name "firefox", so the name and the ID still count.
                best = Math.Max(best, 550) + 100;
            }

            if (best == 0)
            {
                best = package.Id.Contains(search, StringComparison.OrdinalIgnoreCase) ? 150
                    : HasAllWords(package, search) ? 120
                    : 0;
            }

            // Name and ID both fit: Mozilla.Firefox goes before Mozilla.Firefox.de.
            return best + (name >= 800 && id >= 800 ? 50 : 0);
        }

        private static int TextScore(string value, string search)
        {
            if (Same(value, search))
            {
                return 800;
            }

            int best = 0;
            for (int i = value.IndexOf(search, StringComparison.OrdinalIgnoreCase); i >= 0; i = value.IndexOf(search, i + 1, StringComparison.OrdinalIgnoreCase))
            {
                int end = i + search.Length;
                bool startsWord = i == 0 || !char.IsLetterOrDigit(value[i - 1]);
                bool endsWord = end == value.Length || !char.IsLetterOrDigit(value[end]);
                int score = (startsWord, endsWord) switch
                {
                    (true, true) => i == 0 ? 600 : 500,
                    (true, false) => i == 0 ? 400 : 300,
                    _ => 200,
                };
                best = Math.Max(best, score);
            }

            return best;
        }

        private static string WithoutPublisher(string name, string publisher)
        {
            return name.StartsWith(publisher + " ", StringComparison.OrdinalIgnoreCase) ? name[(publisher.Length + 1)..] : name;
        }

        private static bool HasAllWords(WingetPackage package, string search)
        {
            string all = package.Name + " " + package.Id;
            return search.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .All(word => all.Contains(word, StringComparison.OrdinalIgnoreCase));
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
