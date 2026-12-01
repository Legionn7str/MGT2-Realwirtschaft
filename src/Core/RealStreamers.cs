using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Echte Streamer und Let's Player (seit 1.6). Reichweiten sind gerundete Richtwerte (Follower bzw. Abonnenten der
    /// Hauptplattform, Stand etwa 2024/25), Startjahr = ab wann sie im Gaming-Bereich eine Rolle spielten, Spitzenjahr =
    /// grob, wann die Reichweite ihren Höhepunkt erreichte. Nach dem Höhepunkt geht sie im Spiel langsam zurück.
    /// Stil: 0 Variety, 1 Competitive, 2 Horror & Survival, 3 Story & Let's Play, 4 Gemütlich & Simulation (z. B. Minecraft),
    /// 5 Retro & Speedrun, 6 Strategie.
    /// </summary>
    public static class RealStreamers
    {
        public class Entry
        {
            public string Name, Country, Platform;
            public int Style, Debut, PeakYear;
            public double Peak;
            public bool German => Country == "DE" || Country == "AT" || Country == "CH";
            public bool YouTube => Platform == "YouTube";
        }

        // Name | Land | Stil | Start | Spitzenjahr | Reichweite in Tausend | Plattform
        const string Data = @"
Gronkh|DE|3|2010|2016|4900|YouTube
PietSmiet|DE|0|2011|2017|2400|YouTube
MontanaBlack88|DE|0|2016|2021|5300|Twitch
Papaplatte|DE|0|2017|2023|2700|Twitch
Trymacs|DE|0|2014|2021|2600|Twitch
HandOfBlood|DE|0|2011|2022|1900|Twitch
Knossi|DE|0|2017|2020|2900|Twitch
Rewinside|DE|4|2012|2016|3300|YouTube
Paluten|DE|4|2012|2018|4400|YouTube
GermanLetsPlay|DE|4|2010|2017|4100|YouTube
Dner|DE|0|2011|2015|3000|YouTube
ungespielt|DE|0|2010|2015|2000|YouTube
BastiGHG|DE|4|2013|2021|2600|YouTube
Reved|DE|0|2019|2023|1400|Twitch
NoWay4u|DE|1|2014|2020|1000|Twitch
Staiy|DE|1|2017|2022|1300|Twitch
Sterzik|DE|0|2018|2023|900|Twitch
Tanzverbot|DE|0|2018|2022|1100|Twitch
ELoTRiX|DE|1|2014|2020|1200|Twitch
Gnu|DE|0|2013|2019|800|Twitch
Pandorya|DE|3|2012|2017|800|YouTube
Rumathra|DE|1|2016|2021|600|Twitch
Dhalucard|DE|2|2012|2019|450|Twitch
Bonjwa|DE|0|2014|2020|400|Twitch
RocketBeansTV|DE|0|2015|2019|800|Twitch
Kayzahr|DE|3|2015|2021|500|Twitch
Zarbex|DE|4|2012|2016|2000|YouTube
Zombey|DE|2|2011|2016|2000|YouTube
Maudado|DE|0|2012|2017|1800|YouTube
LetsHugo|DE|3|2011|2015|900|YouTube
Domtendo|DE|5|2011|2017|800|YouTube
Mckytv|DE|0|2018|2022|800|Twitch
EliasN97|DE|1|2015|2023|2000|Twitch
Sidneyeweka|DE|1|2019|2022|700|Twitch
Shlorox|DE|0|2016|2021|600|Twitch
Inscope21|DE|0|2014|2017|2000|YouTube
Stegi|DE|4|2014|2021|500|Twitch
Clym|DE|4|2015|2021|350|Twitch
Varion|DE|0|2015|2022|600|Twitch
Mahluna|DE|4|2017|2022|300|Twitch
Sarazar|DE|3|2010|2015|1800|YouTube
Taddl|DE|0|2011|2014|1600|YouTube
Ardy|DE|0|2011|2015|1300|YouTube
ConCrafter|DE|4|2012|2016|2400|YouTube
Frodoapparat|DE|2|2011|2015|600|YouTube
Lethalfrag|DE|0|2012|2013|300|Twitch
Eligella|DE|0|2018|2022|600|Twitch
xRohat|DE|0|2017|2022|1000|Twitch
Gamerbrother|DE|1|2013|2018|1300|YouTube
LaraLoft|DE|1|2014|2020|350|Twitch
unsympathischTV|DE|0|2016|2021|500|Twitch
Chefstrobel|DE|2|2014|2020|300|Twitch
Wichtiger|DE|0|2013|2018|1000|YouTube
Ninja|US|1|2011|2019|19000|Twitch
shroud|CA|1|2014|2020|10900|Twitch
TimTheTatman|US|0|2012|2020|7400|Twitch
xQc|CA|0|2016|2022|12000|Twitch
Pokimane|CA|0|2013|2021|9300|Twitch
summit1g|US|1|2012|2020|6200|Twitch
LIRIK|US|0|2011|2018|3000|Twitch
sodapoppin|US|0|2011|2019|3100|Twitch
Asmongold|US|0|2014|2023|3500|Twitch
DrLupo|US|1|2014|2020|4700|Twitch
NICKMERCS|US|1|2014|2021|6700|Twitch
CohhCarnage|US|3|2012|2019|1600|Twitch
Myth|US|1|2017|2019|7300|Twitch
Tfue|US|1|2017|2020|11400|Twitch
Ludwig|US|0|2018|2021|3300|Twitch
KaiCenat|US|0|2021|2024|10000|Twitch
IShowSpeed|US|0|2020|2024|30000|YouTube
Jynxzi|US|1|2022|2024|7000|Twitch
tarik|US|1|2019|2023|2500|Twitch
Valkyrae|US|0|2019|2021|4000|YouTube
Sykkuno|US|4|2020|2021|3000|YouTube
Markiplier|US|2|2012|2020|37000|YouTube
jacksepticeye|IE|2|2012|2020|31000|YouTube
CoryxKenshin|US|2|2013|2023|20000|YouTube
DanTDM|GB|4|2012|2019|29000|YouTube
Dream|US|5|2019|2021|32000|YouTube
TommyInnit|GB|4|2019|2022|14000|YouTube
Grian|GB|4|2014|2023|9000|YouTube
MumboJumbo|GB|4|2014|2023|9000|YouTube
CaptainSparklez|US|4|2011|2015|11000|YouTube
VanossGaming|CA|0|2011|2017|26000|YouTube
Ali-A|GB|1|2011|2019|19000|YouTube
PewDiePie|SE|2|2011|2019|110000|YouTube
Sacriel|GB|2|2012|2018|1000|Twitch
Caedrel|GB|1|2021|2024|1100|Twitch
Mizkif|US|0|2018|2021|1800|Twitch
DisguisedToast|CA|6|2016|2021|2600|Twitch
Kripparrian|CA|6|2011|2016|1500|Twitch
Day9tv|US|6|2011|2016|900|Twitch
Northernlion|US|0|2011|2023|1000|Twitch
Vinesauce|US|5|2011|2017|1000|Twitch
Jerma985|US|0|2011|2021|1400|Twitch
penguinz0|US|0|2015|2023|15000|YouTube
KSI|GB|1|2011|2014|16000|YouTube
Ibai|ES|0|2019|2022|16000|Twitch
TheGrefg|ES|1|2015|2021|12000|Twitch
Rubius|ES|0|2011|2020|15000|Twitch
AuronPlay|ES|0|2014|2021|16000|Twitch
ElSpreen|AR|0|2020|2023|10000|Twitch
IlloJuan|ES|0|2016|2022|5000|Twitch
DjMaRiiO|ES|1|2012|2021|4000|Twitch
Willyrex|ES|1|2011|2016|17000|YouTube
Vegetta777|ES|4|2011|2016|33000|YouTube
Gaules|BR|1|2018|2021|4000|Twitch
alanzoka|BR|2|2014|2021|6000|Twitch
Coscu|AR|0|2017|2021|4000|Twitch
Rivers_gg|MX|0|2021|2023|5000|Twitch
Juansguarnizo|MX|0|2019|2022|8000|Twitch
Fernanfloo|SV|0|2011|2018|50000|YouTube
Squeezie|FR|0|2011|2022|19000|YouTube
ZeratoR|FR|0|2011|2019|2000|Twitch
Gotaga|FR|1|2011|2020|4000|Twitch
Kameto|FR|1|2013|2022|2000|Twitch
Domingo|FR|0|2018|2022|1500|Twitch
Inoxtag|FR|0|2015|2024|9000|YouTube
Izak|PL|1|2014|2019|1000|Twitch
Faker|KR|1|2015|2023|4000|Twitch
Kuzuha|JP|0|2018|2023|2000|YouTube
forsen|SE|5|2011|2018|1700|Twitch
Loserfruit|AU|0|2016|2020|1500|Twitch
Muselk|AU|1|2013|2019|10000|YouTube
Elraenn|TR|0|2018|2022|2500|Twitch
Metashi12|DE|0|2014|2025|560|Twitch
Craft12354|DE|0|2013|2020|70|Twitch
Naguura|DE|1|2012|2025|650|Twitch
Chaosflo44|DE|4|2012|2017|1500|YouTube
iCrimax|DE|0|2015|2021|2600|YouTube
Earliboy|DE|4|2012|2016|500|YouTube
Abgegrieft|DE|4|2013|2017|1400|YouTube
CastCrafter|DE|4|2012|2016|600|YouTube
Benx|DE|4|2013|2016|1500|YouTube
Danergy|DE|4|2013|2016|1000|YouTube
LPmitKev|DE|0|2013|2017|1300|YouTube
MrMoregame|DE|0|2012|2017|1300|YouTube
Sturmwaffel|DE|0|2012|2017|700|YouTube
Herr Bergmann|DE|3|2012|2016|800|YouTube
Klengan|DE|0|2012|2020|900|YouTube
Hänno|DE|0|2016|2022|500|Twitch
Broeki|DE|0|2017|2022|400|Twitch
Dekarldent|DE|0|2016|2022|500|Twitch
Agurin|DE|1|2016|2023|600|Twitch
Philza|GB|4|2014|2021|5000|YouTube
GeorgeNotFound|GB|4|2019|2021|10000|YouTube
Tubbo|GB|4|2019|2021|6000|YouTube
Ranboo|US|4|2020|2021|5000|YouTube
Quackity|MX|0|2018|2021|7000|YouTube
Aphmau|US|4|2012|2021|20000|YouTube
LDShadowLady|GB|4|2012|2021|7000|YouTube
stampylonghead|GB|4|2012|2015|10000|YouTube
iHasCupquake|US|4|2011|2015|7000|YouTube
SSundee|US|4|2011|2020|23000|YouTube
PrestonPlayz|US|4|2012|2021|15000|YouTube
Unspeakable|US|4|2012|2021|16000|YouTube
Jelly|NL|0|2014|2019|23000|YouTube
Kwebbelkop|NL|0|2012|2018|15000|YouTube
TheRadBrad|US|3|2010|2016|11000|YouTube
Typical Gamer|US|0|2011|2018|14000|YouTube
Syndicate|GB|1|2010|2014|10000|YouTube
Vikkstar123|GB|1|2012|2016|7000|YouTube
Miniminter|GB|1|2011|2016|10000|YouTube
Game Theory|US|3|2011|2019|19000|YouTube
AngryJoeShow|US|3|2009|2015|3000|YouTube
Yogscast|GB|4|2009|2014|10000|YouTube
SypherPK|US|1|2016|2019|6000|Twitch
Clix|US|1|2018|2021|7000|Twitch
Bugha|US|1|2018|2019|4000|Twitch
LazarBeam|AU|0|2013|2019|21000|YouTube
Lachlan|AU|1|2012|2019|15000|YouTube
Tyler1|US|1|2016|2021|5000|Twitch
Esfand|US|0|2016|2021|1500|Twitch
Xaryu|US|1|2014|2021|1300|Twitch
Towelliee|US|0|2011|2016|1000|Twitch
Quin69|NZ|0|2014|2020|900|Twitch
Preach Gaming|GB|6|2012|2016|800|YouTube
Emiru|US|0|2017|2023|1500|Twitch
QTCinderella|US|0|2017|2022|1000|Twitch
LilyPichu|US|4|2012|2021|2000|Twitch
Fuslie|US|0|2016|2022|1500|Twitch
Kyedae|CA|1|2019|2023|2500|Twitch
TenZ|CA|1|2018|2022|3000|Twitch
GMHikaru|US|6|2017|2021|2000|Twitch
GothamChess|US|6|2018|2023|5000|YouTube
Gawr Gura|US|0|2020|2021|4500|YouTube
Usada Pekora|JP|0|2019|2022|2500|YouTube
Kizuna AI|JP|0|2016|2018|3000|YouTube
Ironmouse|US|0|2017|2023|2000|Twitch
Rezendeevil|BR|4|2012|2016|28000|YouTube
Cellbit|BR|3|2012|2021|5000|YouTube
Favij|IT|2|2012|2016|6000|YouTube
Michou|FR|0|2017|2022|8000|YouTube
Joueur du Grenier|FR|5|2009|2015|3500|YouTube
JuegaGerman|CL|0|2013|2018|50000|YouTube
Mangel|ES|4|2011|2016|11000|YouTube
Alexby11|ES|0|2012|2018|8000|YouTube
";

        static List<Entry> _all;
        public static List<Entry> All
        {
            get
            {
                if (_all != null) return _all;
                _all = new List<Entry>();
                foreach (var line in Data.Split('\n'))
                {
                    var p = line.Trim().Split('|');
                    if (p.Length < 7) continue;
                    _all.Add(new Entry
                    {
                        Name = p[0], Country = p[1], Style = int.Parse(p[2]), Debut = int.Parse(p[3]), PeakYear = int.Parse(p[4]),
                        Peak = double.Parse(p[5], System.Globalization.CultureInfo.InvariantCulture) * 1000, Platform = p[6],
                    });
                }
                return _all;
            }
        }

        public static Entry Find(string name) => All.FirstOrDefault(e => e.Name == name);

        static readonly double[] EraX = { 1976, 1985, 1990, 1995, 2000, 2005, 2009, 2012 };
        static readonly double[] EraY = { 0.03, 0.05, 0.08, 0.15, 0.3, 0.55, 0.8, 1.0 };

        /// <summary>Wie weit Video und Streaming die Leute erreichen (2012 = 1): vor dem Internet nur ein Bruchteil.</summary>
        public static double InternetEra(double y)
        {
            if (y <= EraX[0]) return EraY[0];
            for (int i = 1; i < EraX.Length; i++)
                if (y <= EraX[i]) return EraY[i - 1] + (EraY[i] - EraY[i - 1]) * (y - EraX[i - 1]) / (EraX[i] - EraX[i - 1]);
            return 1;
        }

        /// <summary>
        /// Reichweite im Jahr y: Aufbau bis zum Spitzenjahr, danach langsamer Rückgang. Mit „Streamer immer da“ (seit 1.12.2)
        /// gibt es alle schon vor ihrem Startjahr mit kleiner Reichweite, alles skaliert mit dem Internet-Zeitalter, und nach
        /// dem Höhepunkt bleiben mindestens 75 %.
        /// </summary>
        public static double FollowersAt(Entry e, double y, bool always)
        {
            if (!always) return FollowersAt(e, y);
            double s = y < e.Debut ? 0 : e.PeakYear > e.Debut ? G.Clamp((y - e.Debut) / (e.PeakYear - e.Debut), 0, 1) : 1;
            double v = e.Peak * (0.06 + 0.94 * Math.Pow(s, 1.6));
            if (y > e.PeakYear + 1) v *= Math.Max(0.75, 1 - 0.02 * (y - e.PeakYear - 1));
            return v * InternetEra(y);
        }

        /// <summary>Reichweite im Jahr y: Aufbau bis zum Spitzenjahr, danach langsamer Rückgang.</summary>
        public static double FollowersAt(Entry e, double y)
        {
            if (y < e.Debut) return 0;
            double s = e.PeakYear > e.Debut ? G.Clamp((y - e.Debut) / (e.PeakYear - e.Debut), 0, 1) : 1;
            double v = e.Peak * (0.03 + 0.97 * Math.Pow(s, 1.6));
            if (y > e.PeakYear + 1) v *= Math.Max(0.45, 1 - 0.03 * (y - e.PeakYear - 1));
            return v;
        }

        /// <summary>Zuschauer im Schnitt: Live-Streamer haben mehr gleichzeitige Zuschauer je Follower als YouTube-Kanäle je Abonnent.</summary>
        public static double ViewerRatio(Entry e) => e.YouTube ? G.Rand(0.0012, 0.0028) : G.Rand(0.006, 0.016);
    }
}
