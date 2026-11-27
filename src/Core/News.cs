using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    public static class News
    {
        public const int Market = 0, Company = 1, Own = 2, Staff = 3, Tax = 4, Funding = 5, Subs = 6, Catalog = 7, Pass = 8;

        /// <summary>Neue Meldung im Mod-Nachrichtenarchiv; optional auch im Nachrichtenticker des Spiels.</summary>
        public static void Add(string text, int kind, int companyId = -1, bool ticker = false)
        {
            var s = State.S; if (s == null) return;
            s.News.Add(new NewsItem { Week = G.Now, Text = text, Kind = kind, CompanyId = companyId });
            if (s.News.Count > 400) s.News.RemoveRange(0, s.News.Count - 400);
            if (ticker) G.Ticker(text);
        }

        public static IEnumerable<NewsItem> Latest(int count, int kind = -1, int companyId = -1)
        {
            var s = State.S; if (s == null) return Enumerable.Empty<NewsItem>();
            return s.News.Where(n => (kind < 0 || n.Kind == kind) && (companyId < 0 || n.CompanyId == companyId)).Reverse().Take(count);
        }
    }

    /// <summary>Ereignisse mit Entscheidungen. Handler werden per Typ-Schlüssel registriert.</summary>
    public static class Decisions
    {
        static readonly Dictionary<string, Action<Decision, int>> Handlers = new Dictionary<string, Action<Decision, int>>();
        static int _nextId = 1;

        public static void Register(string type, Action<Decision, int> handler) { Handlers[type] = handler; }

        public static Decision Push(string type, string title, string text, params string[] options)
        {
            var s = State.S; if (s == null) return null;
            var d = new Decision { Id = _nextId++, Type = type, Title = title, Text = text, CreatedWeek = G.Now };
            d.Options.AddRange(options);
            s.Decisions.Add(d);
            return d;
        }

        public static void Resolve(Decision d, int option)
        {
            var s = State.S; if (s == null || d == null) return;
            s.Decisions.Remove(d);
            if (Handlers.TryGetValue(d.Type, out var h))
            {
                try { h(d, option); } catch (Exception e) { Plugin.Err("Decision " + d.Type, e); }
            }
        }

        public static Decision Next()
        {
            var s = State.S; if (s == null || s.Decisions.Count == 0) return null;
            // abgelaufene Entscheidungen mit Standardoption (letzte) auflösen
            foreach (var d in s.Decisions.ToList())
                if (d.ExpireWeek >= 0 && G.Now > d.ExpireWeek) Resolve(d, d.Options.Count - 1);
            return s.Decisions.FirstOrDefault();
        }
    }
}
