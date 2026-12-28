using System.Collections.Generic;

namespace Realwirtschaft
{
    /// <summary>
    /// Star Wars (seit 1.21.2): wer eine bekannte Figur gespielt oder gesprochen hat und im Verzeichnis noch fehlte, dazu Regie, Drehbuch,
    /// Musik und Produktion der Reihe. Gut 70 Leute (Harrison Ford, Carrie Fisher, Ewan McGregor …) standen schon in den anderen Teilen.
    /// </summary>
    public static partial class RealTalents
    {
        /// <summary>
        /// Mindestwert für Können, Bekanntheit und Vorlagentreue vom Karrierestart an. Anders als bei <see cref="Best"/> darf es nach oben
        /// gehen (Hits, Preise), und die Genres bleiben, wie sie sind.
        /// </summary>
        static readonly Dictionary<string, double> AtLeast = new Dictionary<string, double> { { "Hayden Christensen", 90 } };
        public static double MinOf(string key) => !string.IsNullOrEmpty(key) && AtLeast.TryGetValue(key, out double v) ? v : 0;

        // Name | Rolle (0 Regie, 1 Drehbuch, 2 Schauspiel, 3 Musik, 4 Produktion) | m/f | Start | Spitzenjahr | Können | Bekanntheit | Jahrgang | Genre-Stärken
        const string Data3 = @"
Hayden Christensen|2|m|1993|2005|90|90|1981|SADT
Peter Cushing|2|m|1939|1977|88|78|1913|HS
Anthony Daniels|2|m|1974|1980|74|66|1946|SVF
Kenny Baker|2|m|1960|1983|68|58|1934|SF
Peter Mayhew|2|m|1977|1980|66|62|1944|S
David Prowse|2|m|1967|1980|64|64|1935|SH
Ian McDiarmid|2|m|1976|2005|88|70|1944|SD
Jeremy Bulloch|2|m|1958|1980|68|52|1945|SA
Warwick Davis|2|m|1983|2001|78|70|1970|SFC
Sebastian Shaw|2|m|1936|1983|84|46|1905|D
Phil Brown|2|m|1941|1977|70|40|1916|DS
Denis Lawson|2|m|1969|1983|80|54|1947|DC
Julian Glover|2|m|1963|1989|84|60|1935|ADS
Michael Pennington|2|m|1965|1983|84|44|1943|D
Kenneth Colley|2|m|1961|1980|78|44|1937|DC
Caroline Blakiston|2|f|1960|1983|78|42|1933|D
Jake Lloyd|2|m|1996|1999|62|62|1989|SF
Ray Park|2|m|1997|1999|64|62|1974|AS
Peter Serafinowicz|2|m|1996|2013|80|58|1972|CV
Pernilla August|2|f|1975|1999|88|58|1958|D
Ahmed Best|2|m|1999|1999|68|56|1973|SFV
Daniel Logan|2|m|2000|2002|62|46|1987|SV
Jimmy Smits|2|m|1984|1995|82|74|1955|DT
Bonnie Piesse|2|f|2001|2005|68|42|1983|D
Hugh Quarshie|2|m|1980|1999|80|48|1954|DS
Terence Stamp|2|m|1962|1980|88|78|1938|DST
Brian Blessed|2|m|1962|1980|82|72|1936|SCV
Oliver Ford Davies|2|m|1967|1999|82|46|1939|D
Silas Carson|2|m|1992|1999|72|44|1965|SV
Andy Secombe|2|m|1980|1999|70|40|1953|VC
Jack Thompson|2|m|1968|1980|86|62|1940|DW
John Boyega|2|m|2011|2015|82|78|1992|SAD
Domhnall Gleeson|2|m|2001|2015|86|74|1983|DSR
Kelly Marie Tran|2|f|2011|2021|76|64|1989|SVF
Joonas Suotamo|2|m|2015|2018|66|46|1986|S
Billie Lourd|2|f|2015|2019|76|62|1992|HCS
Richard E. Grant|2|m|1986|2018|88|72|1957|CD
Keri Russell|2|f|1992|2015|84|78|1976|DT
Greg Grunberg|2|m|1992|2008|72|56|1966|SA
Dominic Monaghan|2|m|1996|2004|78|74|1976|SD
Jiang Wen|2|m|1986|2010|88|68|1963|DA
Ben Mendelsohn|2|m|1985|2016|90|74|1969|TDS
Riz Ahmed|2|m|2006|2020|90|74|1982|DT
Genevieve O'Reilly|2|f|2002|2022|84|58|1977|SD
Alden Ehrenreich|2|m|2009|2018|78|64|1989|SD
Gina Carano|2|f|2009|2019|62|66|1982|AS
Ming-Na Wen|2|f|1985|1999|78|72|1963|ASV
Bill Burr|2|m|1996|2019|76|74|1968|C
Nick Nolte|2|m|1973|1991|88|84|1941|DT
Emily Swallow|2|f|2008|2019|76|50|1979|S
Omid Abtahi|2|m|2005|2019|76|46|1979|SD
Moses Ingram|2|f|2020|2022|80|56|1994|DS
Rupert Friend|2|m|2004|2013|82|64|1981|DTS
Sung Kang|2|m|2002|2013|74|66|1972|A
Kumail Nanjiani|2|m|2008|2017|80|74|1978|CS
Indira Varma|2|f|1996|2014|84|64|1973|DS
O'Shea Jackson Jr.|2|m|2015|2018|76|66|1991|AC
Denise Gough|2|f|2007|2022|88|60|1980|DS
Kyle Soller|2|m|2010|2022|84|52|1983|DS
Adria Arjona|2|f|2012|2024|80|70|1992|SRA
Faye Marsay|2|f|2012|2022|80|50|1986|SD
Elizabeth Dulau|2|f|2022|2025|82|48|1995|SD
Varada Sethu|2|f|2015|2025|78|54|1992|S
Anton Lesser|2|m|1979|2022|88|54|1952|DS
Alex Lawther|2|m|2014|2017|84|60|1995|DS
Ebon Moss-Bachrach|2|m|1999|2023|88|72|1977|DC
Natasha Liu Bordizzo|2|f|2016|2023|74|62|1994|AS
Mary Elizabeth Winstead|2|f|1997|2016|84|76|1984|HTS
Ray Stevenson|2|m|1993|2011|82|68|1964|AS
Ivanna Sakhno|2|f|2013|2023|74|54|1997|SA
Lars Mikkelsen|2|m|1999|2015|88|66|1964|TDSV
Eman Esfandi|2|m|2021|2023|74|50|1997|SD
Amandla Stenberg|2|f|2011|2018|80|70|1998|DS
Manny Jacinto|2|m|2012|2024|80|68|1987|CS
Dafne Keen|2|f|2014|2024|82|68|2005|AS
Carrie-Anne Moss|2|f|1991|2003|78|78|1967|SAT
Jodie Turner-Smith|2|f|2013|2019|80|64|1986|DS
Jennifer Beals|2|f|1980|1983|76|74|1963|MRD
Amy Sedaris|2|f|1995|2019|80|62|1961|CV
Katy O'Brian|2|f|2016|2024|80|62|1989|AS
Aaron Pierre|2|m|2018|2025|84|68|1994|AD
Jeremy Allen White|2|m|2006|2023|88|80|1991|DC
Jason Isaacs|2|m|1988|2002|88|78|1963|TDV
David Oyelowo|2|m|1998|2014|88|70|1976|DV
Benjamin Bratt|2|m|1988|1999|78|66|1963|TDV
Bryce Dallas Howard|2|f|2004|2015|80|80|1981|SD
Rhea Perlman|2|f|1974|1986|82|70|1948|CV
Ashley Eckstein|2|f|2002|2008|76|58|1981|VSF
Matt Lanter|2|m|2004|2010|76|60|1983|VS
James Arnold Taylor|2|m|1995|2008|82|54|1969|V
Dee Bradley Baker|2|m|1993|2008|90|58|1962|VS
Sam Witwer|2|m|2001|2012|82|58|1977|SVH
Tom Kane|2|m|1990|2008|84|52|1962|V
Stephen Stanton|2|m|1991|2014|78|42|1961|V
Freddie Prinze Jr.|2|m|1995|1999|66|76|1976|RCV
Vanessa Marshall|2|f|1995|2014|82|54|1969|V
Steve Blum|2|m|1991|2001|88|62|1960|V
Taylor Gray|2|m|2011|2014|72|48|1993|VS
Tiya Sircar|2|f|2007|2016|74|50|1982|VC
Michelle Ang|2|f|2002|2021|76|46|1983|VD
Catherine Taber|2|f|1998|2008|76|48|1979|V
Nika Futterman|2|f|1993|2008|80|50|1969|V
Corey Burton|2|m|1973|2008|84|50|1955|V
Matthew Wood|2|m|1999|2005|74|46|1972|V
Debra Wilson|2|f|1995|2019|84|60|1962|VC
Janina Gavankar|2|f|2007|2017|76|58|1980|SDV
Cameron Monaghan|2|m|2003|2019|82|68|1993|SDV
Irvin Kershner|0|m|1958|1980|86|66|1923|SAD
Richard Marquand|0|m|1972|1983|80|56|1937|ST
Deborah Chow|0|f|2010|2022|80|58|1972|S
Leslye Headland|0|f|2012|2019|78|54|1980|CS
Timothy Zahn|1|m|1979|1991|84|62|1951|S
Chris Weitz|1|m|1998|2016|80|58|1969|SC
Gary Whitta|1|m|2010|2016|74|48|1972|S
Jonathan Kasdan|1|m|2007|2018|76|46|1979|SC
Kevin Kiner|3|m|1987|2008|84|50|1958|SVA
Gary Kurtz|4|m|1971|1980|86|58|1940|S
Rick McCallum|4|m|1981|2002|76|48|1954|S
";
    }
}
