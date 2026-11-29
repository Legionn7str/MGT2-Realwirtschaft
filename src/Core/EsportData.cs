using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Feste Daten für den E-Sport (seit 1.6): echte Organisationen und Veranstalter mit Gründungsjahr, historische
    /// Meilensteine und der Weltmarkt (Umsatz und Publikum, grob nach Branchenschätzungen). Die Stärkewerte der Teams
    /// sind Spielwerte und keine Wertung echter Leistungen.
    /// </summary>
    public static class EsportData
    {
        public class Org { public string Name, Country; public int From, To; public double Strength; }
        public class Organizer { public string Name, Country; public int From, To, MaxTier; public bool FightingOnly; }
        public class Milestone { public int Year, Month; public string De, En; }

        // Name | Land | gegründet | aufgelöst (0 = aktiv) | Spielstärke
        const string OrgData = @"
SK Gaming|DE|1997|0|78
Evil Geniuses|US|1999|0|76
Team Liquid|NL|2000|0|86
Ninjas in Pyjamas|SE|2000|0|74
mTw|DE|2000|2012|66
mousesports|DE|2002|0|78
Team3D|US|2002|2008|62
compLexity|US|2003|0|64
Dignitas|GB|2003|0|66
Virtus.pro|RU|2003|0|76
ALTERNATE aTTaX|DE|2003|2019|62
MIBR|BR|2003|0|70
Fnatic|GB|2004|0|85
T1|KR|2004|0|90
OpTic Gaming|US|2006|0|74
PENTA Sports|DE|2008|2017|60
Natus Vincere|UA|2009|0|85
TSM|US|2009|0|72
FaZe Clan|US|2010|0|80
Counter Logic Gaming|US|2010|2023|66
Invictus Gaming|CN|2011|0|76
Royal Never Give Up|CN|2012|0|78
Cloud9|US|2013|0|80
Team Vitality|FR|2013|0|84
Alliance|SE|2013|0|66
Unicorns of Love|DE|2013|0|64
EDward Gaming|CN|2013|0|80
G2 Esports|DE|2014|0|87
Team Secret|GB|2014|0|78
Excel|GB|2014|0|60
OG|FR|2015|0|80
NRG|US|2015|0|70
Sprout|DE|2015|0|60
Team Spirit|RU|2015|0|80
Astralis|DK|2016|0|82
Heroic|DK|2016|0|74
FC Schalke 04 Esports|DE|2016|2021|66
Sentinels|US|2016|0|76
Team Heretics|ES|2016|0|70
Rogue|US|2016|2023|64
100 Thieves|US|2017|0|74
Gen.G|KR|2017|0|86
BIG|DE|2017|0|72
Eintracht Spandau|DE|2017|0|60
FURIA|BR|2017|0|74
Team Falcons|SA|2017|0|80
JD Gaming|CN|2017|0|84
LOUD|BR|2019|0|74
Paper Rex|SG|2020|0|74
Karmine Corp|FR|2020|0|74
KOI|ES|2021|0|70
";

        // Name | Land | ab | bis (0 = aktiv) | höchste Stufe | nur Kampfspiele
        const string OrganizerData = @"
Twin Galaxies|US|1981|1999|1|0
Evolution Championship Series|US|1996|0|2|1
Cyberathlete Professional League|US|1997|2008|2|0
Deutsche Clanliga|DE|1997|1999|1|0
ESL|DE|2000|0|3|0
World Cyber Games|KR|2000|2013|3|0
DreamHack|SE|2002|0|2|0
Major League Gaming|US|2002|2015|2|0
Electronic Sports World Cup|FR|2003|2016|2|0
Intel Extreme Masters|DE|2006|0|3|0
GSL|KR|2010|0|2|0
PGL|RO|2012|0|3|0
Gfinity|GB|2012|2022|1|0
BLAST|DK|2017|0|3|0
Esports World Cup|SA|2024|0|3|0
";

        static List<Org> _orgs; static List<Organizer> _organizers;

        public static List<Org> Orgs
        {
            get
            {
                if (_orgs != null) return _orgs;
                _orgs = new List<Org>();
                foreach (var line in OrgData.Split('\n'))
                {
                    var p = line.Trim().Split('|'); if (p.Length < 5) continue;
                    _orgs.Add(new Org { Name = p[0], Country = p[1], From = int.Parse(p[2]), To = int.Parse(p[3]) == 0 ? 9999 : int.Parse(p[3]), Strength = double.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture) });
                }
                return _orgs;
            }
        }

        public static List<Organizer> Organizers
        {
            get
            {
                if (_organizers != null) return _organizers;
                _organizers = new List<Organizer>();
                foreach (var line in OrganizerData.Split('\n'))
                {
                    var p = line.Trim().Split('|'); if (p.Length < 6) continue;
                    _organizers.Add(new Organizer { Name = p[0], Country = p[1], From = int.Parse(p[2]), To = int.Parse(p[3]) == 0 ? 9999 : int.Parse(p[3]), MaxTier = int.Parse(p[4]), FightingOnly = p[5] == "1" });
                }
                return _organizers;
            }
        }

        /// <summary>Organisationen, die erst im Spiel entstehen (ab 2026, im Spielstand gespeichert).</summary>
        public static List<Org> Extra = new List<Org>();
        public static IEnumerable<Org> All => Orgs.Concat(Extra);
        public static IEnumerable<Org> ActiveOrgs(int year) => All.Where(o => year >= o.From && year <= o.To);
        public static IEnumerable<Organizer> ActiveOrganizers(int year) => Organizers.Where(o => year >= o.From && year <= o.To);

        public static readonly Milestone[] Milestones =
        {
            new Milestone { Year = 1980, Month = 10, De = "Atari richtet in den USA das erste landesweite Videospielturnier aus – rund 10.000 Teilnehmer.", En = "Atari holds the first nationwide video game tournament in the US – around 10,000 entrants." },
            new Milestone { Year = 1981, Month = 11, De = "Twin Galaxies beginnt, offizielle Highscores zu führen.", En = "Twin Galaxies starts keeping official high scores." },
            new Milestone { Year = 1982, Month = 9, De = "Mit „Starcade“ läuft im US-Fernsehen die erste Wettkampfshow für Videospiele.", En = "\"Starcade\" becomes the first video game competition show on US television." },
            new Milestone { Year = 1990, Month = 3, De = "Nintendo veranstaltet die Nintendo World Championships in 29 US-Städten.", En = "Nintendo holds the Nintendo World Championships in 29 US cities." },
            new Milestone { Year = 1997, Month = 6, De = "In den USA wird die Cyberathlete Professional League gegründet – der Beginn des Profi-E-Sports.", En = "The Cyberathlete Professional League is founded in the US – the start of professional esports." },
            new Milestone { Year = 1997, Month = 9, De = "In Deutschland startet die Deutsche Clanliga.", En = "The German Clan League starts in Germany." },
            new Milestone { Year = 2000, Month = 2, De = "Südkorea gründet mit KeSPA einen eigenen E-Sport-Verband.", En = "South Korea founds KeSPA, its own esports association." },
            new Milestone { Year = 2000, Month = 6, De = "Aus der Deutschen Clanliga wird die Electronic Sports League (ESL).", En = "The German Clan League becomes the Electronic Sports League (ESL)." },
            new Milestone { Year = 2000, Month = 10, De = "In Südkorea starten die World Cyber Games.", En = "The World Cyber Games launch in South Korea." },
            new Milestone { Year = 2002, Month = 9, De = "Major League Gaming wird in New York gegründet.", En = "Major League Gaming is founded in New York." },
            new Milestone { Year = 2003, Month = 7, De = "Der Electronic Sports World Cup feiert in Frankreich Premiere.", En = "The Electronic Sports World Cup premieres in France." },
            new Milestone { Year = 2006, Month = 11, De = "Die Intel Extreme Masters starten.", En = "The Intel Extreme Masters launch." },
            new Milestone { Year = 2011, Month = 6, De = "Twitch startet – Turniere werden zum Streaming-Ereignis.", En = "Twitch launches – tournaments become streaming events." },
            new Milestone { Year = 2013, Month = 7, De = "Die USA erkennen E-Sportler bei der Visavergabe als Profisportler an.", En = "The US recognises esports players as professional athletes for visas." },
            new Milestone { Year = 2014, Month = 8, De = "Amazon übernimmt Twitch für rund 970 Mio. $.", En = "Amazon acquires Twitch for about $970m." },
            new Milestone { Year = 2016, Month = 5, De = "Sportvereine steigen in den E-Sport ein – der FC Schalke 04 gründet eine E-Sport-Abteilung.", En = "Football clubs enter esports – FC Schalke 04 founds an esports division." },
            new Milestone { Year = 2017, Month = 10, De = "Das IOC erklärt, E-Sport könne als sportliche Aktivität gelten.", En = "The IOC states that esports could be considered a sporting activity." },
            new Milestone { Year = 2017, Month = 11, De = "In Deutschland wird der eSport-Bund Deutschland (ESBD) gegründet.", En = "The German esports federation ESBD is founded." },
            new Milestone { Year = 2018, Month = 1, De = "Franchise-Ligen mit festen Startplätzen und Städte-Teams kommen auf.", En = "Franchised leagues with fixed slots and city teams emerge." },
            new Milestone { Year = 2018, Month = 8, De = "Bei den Asienspielen ist E-Sport erstmals Demonstrationssportart.", En = "Esports is a demonstration sport at the Asian Games for the first time." },
            new Milestone { Year = 2020, Month = 4, De = "Pandemie: Fast alle großen Turniere finden online statt.", En = "Pandemic: nearly all major tournaments move online." },
            new Milestone { Year = 2023, Month = 6, De = "Das IOC veranstaltet in Singapur die erste Olympic Esports Week.", En = "The IOC holds the first Olympic Esports Week in Singapore." },
            new Milestone { Year = 2024, Month = 7, De = "Der Esports World Cup in Riad schüttet über 60 Mio. $ Preisgeld aus.", En = "The Esports World Cup in Riyadh pays out over $60m in prize money." },
            new Milestone { Year = 2024, Month = 7, De = "Das IOC kündigt eigene Olympische E-Sport-Spiele an.", En = "The IOC announces its own Olympic Esports Games." },
        };

        // Fiktive Spielernamen (Gamertags) – bewusst keine echten Profis.
        public static readonly string[] TagA = { "Zer", "Kry", "Vex", "Nox", "Fal", "Rho", "Kai", "Mav", "Jin", "Ast", "Bly", "Cor", "Dax", "Ely", "Fen", "Gry", "Hex", "Ivo", "Jax", "Kov", "Lux", "Myr", "Nyx", "Ori", "Pyr", "Quin", "Rex", "Syn", "Tor", "Ulf", "Vyn", "Wex", "Xan", "Yor", "Zed", "Bru", "Sko", "Mik", "Lev", "Tam" };
        public static readonly string[] TagB = { "ox", "ix", "en", "ra", "yn", "is", "ek", "ar", "os", "um", "al", "ty", "zo", "ka", "ro", "ii", "ath", "ius", "o", "e", "ze", "nt" };
        public static readonly string[] PlayerCountries = { "KR", "KR", "KR", "CN", "CN", "US", "US", "DE", "DE", "SE", "DK", "FR", "BR", "BR", "UA", "PL", "ES", "GB", "FI", "CA", "JP", "AU", "TR", "SA", "NL", "RU" };
        public static readonly string[] Cities = { "Köln", "Katowice", "Seoul", "Shanghai", "Los Angeles", "Berlin", "Stockholm", "Paris", "London", "Riad", "Kopenhagen", "Madrid", "São Paulo", "Tokio", "Hamburg", "Las Vegas", "Sydney", "Singapur" };
    }
}
