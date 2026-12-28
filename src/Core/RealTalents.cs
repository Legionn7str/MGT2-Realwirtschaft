using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Echte Filmleute für Verfilmungen (seit 1.12.2): Regie/Showrunner, Drehbuch/Autoren und Hauptrollen (auch Sprechrollen
    /// für Animation und Anime). Start = ab wann sie im Spiel buchbar sind (grob der Karrierestart), Spitzenjahr = wann sie
    /// am bekanntesten waren. Können und Bekanntheit sind grobe Spielwerte, keine Urteile; Hits, Flops und Preise im Spiel
    /// verschieben sie. Niemand verschwindet: Nach dem Höhepunkt sinkt die Bekanntheit nur langsam und bleibt bei mindestens 60 %.
    /// </summary>
    public static partial class RealTalents
    {
        public class Entry
        {
            public string Name;
            public int Role, Debut, PeakYear;
            public bool Female;
            public double Skill, Fame;
            public int Born;            // Jahrgang, 0 = Duo
            public string Tags = "";    // Genre-Stärken
            public bool Top;            // immer Bestwerte
            public int Group;           // eingespielte Truppe (1 = Mittelerde): untereinander immer gute Chemie
            public int From;            // ab wann buchbar, sonst wie Debut
        }

        /// <summary>
        /// Lieblinge des Nutzers (seit 1.19.6): vom Karrierestart an immer 100 in Können, Bekanntheit und Vorlagentreue, dazu jedes
        /// Genre samt Animation. Die Werte liefert <see cref="Talent"/> selbst, gespeicherte Zahlen spielen für sie keine Rolle.
        /// </summary>
        static readonly HashSet<string> Best = new HashSet<string>
        {
            "Christopher Nolan", "Robert Pattinson", "Pedro Pascal", "Hunter Schafer", "Travis Fimmel", "Viggo Mortensen", "Tom Holland", "Zendaya", "Christian Bale",
            "Ryan Gosling", "Ryan Reynolds", "Elijah Wood", "Ian McKellen", "Orlando Bloom", "Keanu Reeves",   // seit 1.19.7
            "Peter Jackson",   // seit 1.21.1
        };
        public const string AllTags = "ASCDTHRMFWV";
        public static bool IsTop(string key) => !string.IsNullOrEmpty(key) && Best.Contains(key);

        // Name | Rolle (0 Regie/Showrunner, 1 Drehbuch/Autor, 2 Hauptrolle) | m/f | Start | Spitzenjahr | Können | Bekanntheit
        const string Data = @"
Steven Spielberg|0|m|1971|1993|96|99
George Lucas|0|m|1971|1977|85|95
Martin Scorsese|0|m|1967|1990|97|92
Francis Ford Coppola|0|m|1963|1974|94|90
Ridley Scott|0|m|1977|2000|90|90
Tony Scott|0|m|1983|1990|80|80
James Cameron|0|m|1981|1997|93|97
Robert Zemeckis|0|m|1978|1994|88|88
John Carpenter|0|m|1974|1982|82|75
Ron Howard|0|m|1977|1995|84|85
Tim Burton|0|m|1985|1994|85|88
Peter Jackson|0|m|1987|2003|91|93
Christopher Nolan|0|m|1998|2010|95|96
Quentin Tarantino|0|m|1992|2003|93|94
David Fincher|0|m|1992|2010|93|88
Steven Soderbergh|0|m|1989|2001|86|80
Sam Raimi|0|m|1981|2004|83|84
Guillermo del Toro|0|m|1993|2017|89|86
Denis Villeneuve|0|m|1998|2021|93|88
Wes Anderson|0|m|1996|2014|88|83
Kathryn Bigelow|0|f|1981|2009|87|80
Sofia Coppola|0|f|1999|2003|82|76
Greta Gerwig|0|f|2017|2023|87|88
Patty Jenkins|0|f|2001|2017|80|78
Chloé Zhao|0|f|2015|2021|84|74
Jane Campion|0|f|1989|2021|88|74
Ava DuVernay|0|f|2014|2016|82|72
Penny Marshall|0|f|1986|1992|76|74
Amy Heckerling|0|f|1982|1995|74|68
Nancy Meyers|0|f|1998|2003|76|74
Jennifer Lee|0|f|2013|2013|84|80
Lana & Lilly Wachowski|0|f|1996|1999|84|82
Michael Bay|0|m|1995|2007|72|86
Roland Emmerich|0|m|1984|1996|74|84
Wolfgang Petersen|0|m|1974|1997|85|82
Tom Tykwer|0|m|1993|1998|83|70
Florian Henckel von Donnersmarck|0|m|2006|2006|85|60
Wim Wenders|0|m|1970|1987|87|65
Werner Herzog|0|m|1967|1982|88|70
Fatih Akin|0|m|1998|2004|84|62
Sönke Wortmann|0|m|1991|2003|80|70
Caroline Link|0|f|1996|2003|84|65
Doris Dörrie|0|f|1985|1985|80|62
Edward Berger|0|m|1994|2023|88|78
Baran bo Odar|0|m|2010|2019|86|72
Michael Bully Herbig|0|m|1997|2001|72|75
Pete Docter|0|m|1995|2015|89|82
Brad Bird|0|m|1999|2004|90|82
Andrew Stanton|0|m|1995|2008|88|80
Ron Clements & John Musker|0|m|1986|1992|86|80
Don Bluth|0|m|1982|1988|80|72
Genndy Tartakovsky|0|m|1996|2012|84|72
Phil Lord & Christopher Miller|0|m|2009|2014|86|82
Hayao Miyazaki|0|m|1979|2001|98|90
Isao Takahata|0|m|1968|1988|90|70
Mamoru Hosoda|0|m|2000|2012|86|70
Makoto Shinkai|0|m|2002|2016|87|82
Satoshi Kon|0|m|1997|2006|90|68
Katsuhiro Otomo|0|m|1988|1988|88|72
Hideaki Anno|0|m|1988|1995|87|78
Yoshiyuki Tomino|0|m|1979|1985|84|72
Paul W. S. Anderson|0|m|1994|2002|66|70
Christophe Gans|0|m|1995|2006|74|55
Duncan Jones|0|m|2009|2016|78|60
Jeff Fowler|0|m|2020|2022|72|68
Aaron Horvath & Michael Jelenic|0|m|2023|2023|74|72
Jared Hess|0|m|2004|2025|72|74
Simon West|0|m|1997|2001|68|66
Roar Uthaug|0|m|2008|2018|72|60
Mike Newell|0|m|1994|2005|80|72
Justin Kurzel|0|m|2011|2016|76|58
Rob Letterman|0|m|2004|2019|72|68
Kunihiko Yuyama|0|m|1997|1999|70|68
Jon Favreau|0|m|2001|2019|84|88
James Gunn|0|m|2006|2017|85|88
Anthony & Joe Russo|0|m|1997|2019|82|88
Taika Waititi|0|m|2007|2019|84|84
Jordan Peele|0|m|2017|2019|88|82
Bong Joon-ho|0|m|2000|2019|94|82
Park Chan-wook|0|m|2000|2003|90|70
Ang Lee|0|m|1992|2005|90|80
Zhang Yimou|0|m|1987|2002|88|72
John Woo|0|m|1986|1997|84|78
Alfonso Cuarón|0|m|1991|2013|92|82
Alejandro G. Iñárritu|0|m|2000|2015|91|80
Darren Aronofsky|0|m|1998|2010|86|74
Ryan Coogler|0|m|2013|2018|86|84
Rian Johnson|0|m|2005|2019|84|80
J. J. Abrams|0|m|2006|2015|80|88
Zack Snyder|0|m|2004|2016|72|82
Matthew Vaughn|0|m|2004|2014|80|76
Edgar Wright|0|m|2004|2017|86|76
Guy Ritchie|0|m|1998|2009|78|80
Danny Boyle|0|m|1994|2008|86|78
Sam Mendes|0|m|1999|2012|88|80
Gore Verbinski|0|m|1997|2006|78|80
Chris Columbus|0|m|1987|2001|76|84
Barry Sonnenfeld|0|m|1990|1997|72|74
John McTiernan|0|m|1986|1988|82|78
Richard Donner|0|m|1976|1987|80|80
Ivan Reitman|0|m|1979|1984|76|80
John Hughes|0|m|1984|1987|80|80
Joe Dante|0|m|1978|1984|74|70
Rob Reiner|0|m|1984|1989|82|78
Luc Besson|0|m|1983|1997|82|80
Jean-Pierre Jeunet|0|m|1991|2001|86|72
Paul Verhoeven|0|m|1971|1990|84|76
David Cronenberg|0|m|1975|1986|85|72
David Lynch|0|m|1977|1990|90|78
Terry Gilliam|0|m|1975|1995|85|72
Oliver Stone|0|m|1974|1991|84|80
Clint Eastwood|0|m|1971|2004|88|88
Mike Flanagan|0|m|2011|2018|86|74
Matt Groening|0|m|1989|1995|88|90
Vince Gilligan|0|m|1993|2013|94|88
David Benioff & D. B. Weiss|0|m|2011|2014|84|86
Shonda Rhimes|0|f|2005|2012|84|84
Damon Lindelof|0|m|2004|2008|82|78
The Duffer Brothers|0|m|2015|2019|84|86
Craig Mazin|0|m|2019|2023|90|82
Jonathan Nolan|0|m|2000|2024|90|82
Lauren Schmidt Hissrich|0|f|2019|2019|74|68
Christian Linke|0|m|2021|2021|88|70
Mike Judge|0|m|1993|1999|82|74
Seth MacFarlane|0|m|1999|2012|78|82
Trey Parker & Matt Stone|0|m|1997|2006|84|84
William Goldman|1|m|1969|1987|92|78
Lawrence Kasdan|1|m|1980|1983|88|80
Aaron Sorkin|1|m|1992|2010|94|84
Charlie Kaufman|1|m|1999|2004|93|74
Nora Ephron|1|f|1983|1993|86|76
Diablo Cody|1|f|2007|2007|80|70
Shane Black|1|m|1987|1991|84|76
Paul Schrader|1|m|1976|1980|86|70
Robert Towne|1|m|1973|1974|88|68
Callie Khouri|1|f|1991|1991|84|64
Richard Curtis|1|m|1994|2003|86|78
Steven Zaillian|1|m|1993|1993|90|70
Eric Roth|1|m|1994|1994|88|70
Tony Gilroy|1|m|1997|2022|88|74
Christopher McQuarrie|1|m|1995|2018|88|78
David Koepp|1|m|1993|1997|82|80
Akiva Goldsman|1|m|1994|2001|72|72
Drew Goddard|1|m|2005|2015|86|74
Christopher Markus & Stephen McFeely|1|m|2005|2019|82|74
Simon Kinberg|1|m|2005|2016|72|72
Phoebe Waller-Bridge|1|f|2016|2019|90|80
Emerald Fennell|1|f|2018|2020|84|72
Taylor Sheridan|1|m|2015|2022|86|82
Tina Fey|1|f|1997|2006|86|84
Larry David|1|m|1989|1998|90|80
Chuck Lorre|1|m|1990|2010|78|80
David Simon|1|m|2002|2006|92|72
Steven Moffat|1|m|1999|2012|84|78
Russell T Davies|1|m|1999|2005|86|76
Charlie Brooker|1|m|2000|2016|88|78
Lisa Joy|1|f|2016|2024|84|72
Jantje Friese|1|f|2014|2019|86|66
Bora Dagtekin|1|m|2006|2013|78|74
Neil Druckmann|1|m|2009|2023|90|80
Amy Hennig|1|f|1998|2009|88|70
Rhianna Pratchett|1|f|2005|2013|80|60
Brian K. Vaughan|1|m|2002|2014|84|68
Alan Moore|1|m|1982|1987|92|74
Stan Lee|1|m|1961|2000|86|95
Stephen King|1|m|1974|1990|90|95
Michael Crichton|1|m|1969|1993|88|90
Tom Clancy|1|m|1984|1991|82|88
George R. R. Martin|1|m|1976|2014|88|90
Terry Pratchett|1|m|1983|2000|90|82
Douglas Adams|1|m|1978|1985|88|82
Anne Rice|1|f|1976|1994|84|78
Suzanne Collins|1|f|2008|2012|84|86
Stephenie Meyer|1|f|2005|2009|72|86
Dan Brown|1|m|2000|2006|72|88
John Grisham|1|m|1989|1995|78|84
Andrzej Sapkowski|1|m|1986|2019|86|80
Dmitry Glukhovsky|1|m|2002|2010|80|70
Cornelia Funke|1|f|1988|2003|84|78
Michael Ende|1|m|1960|1979|92|84
Walter Moers|1|m|1985|1999|82|68
Sebastian Fitzek|1|m|2006|2016|76|80
Frank Schätzing|1|m|1995|2004|78|72
Andreas Eschbach|1|m|1995|1998|80|68
Wolfgang Hohlbein|1|m|1982|1995|72|72
Akira Toriyama|1|m|1980|1995|92|90
Eiichiro Oda|1|m|1997|2010|92|92
Rumiko Takahashi|1|f|1978|1990|90|82
Naoko Takeuchi|1|f|1991|1994|84|78
Masashi Kishimoto|1|m|1999|2007|86|86
Hajime Isayama|1|m|2009|2015|86|82
Kentaro Miura|1|m|1989|1997|90|70
Hirohiko Araki|1|m|1986|2012|88|76
Harrison Ford|2|m|1973|1989|84|98
Arnold Schwarzenegger|2|m|1977|1991|72|98
Sylvester Stallone|2|m|1974|1985|74|96
Tom Cruise|2|m|1981|1996|84|99
Tom Hanks|2|m|1980|1994|94|98
Robin Williams|2|m|1978|1993|92|92
Eddie Murphy|2|m|1980|1988|84|94
Jack Nicholson|2|m|1969|1980|95|94
Al Pacino|2|m|1971|1993|95|92
Robert De Niro|2|m|1973|1990|96|94
Jeff Bridges|2|m|1971|2010|88|80
Kurt Russell|2|m|1979|1986|80|84
Michael J. Fox|2|m|1982|1987|82|88
Jim Carrey|2|m|1990|1998|86|94
Will Smith|2|m|1990|2004|82|96
Keanu Reeves|2|m|1986|1999|78|94
Denzel Washington|2|m|1981|2001|94|92
Morgan Freeman|2|m|1971|1995|92|92
Samuel L. Jackson|2|m|1989|2000|88|94
Brad Pitt|2|m|1991|2004|86|97
Leonardo DiCaprio|2|m|1991|2013|94|98
Matt Damon|2|m|1997|2007|86|90
Ben Affleck|2|m|1997|2016|76|86
George Clooney|2|m|1994|2005|84|92
Hugh Jackman|2|m|2000|2009|86|92
Christian Bale|2|m|1987|2008|94|88
Robert Downey Jr.|2|m|1983|2012|90|96
Chris Evans|2|m|2001|2019|78|90
Chris Hemsworth|2|m|2009|2019|76|90
Chris Pratt|2|m|2000|2015|74|88
Ryan Reynolds|2|m|1993|2016|78|92
Ryan Gosling|2|m|1993|2017|88|90
Dwayne Johnson|2|m|2001|2019|70|96
Vin Diesel|2|m|1998|2015|68|88
Jason Statham|2|m|1998|2015|70|88
Jackie Chan|2|m|1978|1998|80|95
Jet Li|2|m|1982|2000|74|82
Daniel Craig|2|m|1992|2012|84|88
Pierce Brosnan|2|m|1980|1997|76|84
Sean Connery|2|m|1962|1990|86|92
Anthony Hopkins|2|m|1968|1993|96|90
Ian McKellen|2|m|1964|2003|94|86
Patrick Stewart|2|m|1966|2001|90|86
Michael Caine|2|m|1964|1988|90|86
Gary Oldman|2|m|1982|2017|95|84
Benedict Cumberbatch|2|m|2001|2016|90|88
Tom Hiddleston|2|m|2006|2013|84|80
Idris Elba|2|m|1994|2013|86|84
Cillian Murphy|2|m|1997|2023|92|86
Joaquin Phoenix|2|m|1986|2019|94|86
Matthew McConaughey|2|m|1993|2014|88|88
Mark Wahlberg|2|m|1994|2010|72|84
Adam Sandler|2|m|1989|1999|72|88
Ben Stiller|2|m|1987|2004|76|84
Jack Black|2|m|1992|2007|78|86
Seth Rogen|2|m|1999|2009|74|82
Owen Wilson|2|m|1996|2006|74|80
Steve Carell|2|m|1991|2008|84|86
Bill Murray|2|m|1975|1984|86|88
Dan Aykroyd|2|m|1975|1984|80|82
Danny DeVito|2|m|1975|1990|80|84
Jean-Claude Van Damme|2|m|1984|1994|64|82
Bob Hoskins|2|m|1972|1988|84|76
John Leguizamo|2|m|1984|1996|78|70
Mark Hamill|2|m|1970|1980|76|84
Ewan McGregor|2|m|1993|2002|84|84
Orlando Bloom|2|m|1997|2003|70|82
Viggo Mortensen|2|m|1985|2003|86|80
Elijah Wood|2|m|1989|2003|76|80
Daniel Radcliffe|2|m|1999|2005|74|86
Tom Holland|2|m|2010|2019|78|90
Timothée Chalamet|2|m|2008|2024|86|90
Pedro Pascal|2|m|1996|2023|86|90
Henry Cavill|2|m|2001|2019|76|88
Michael Fassbender|2|m|2001|2016|90|80
Jake Gyllenhaal|2|m|1991|2010|86|84
Ben Schwartz|2|m|2009|2020|72|68
Paul Rudd|2|m|1992|2015|78|84
Kevin Hart|2|m|2001|2016|68|86
Oscar Isaac|2|m|2002|2016|86|80
Adam Driver|2|m|2010|2019|88|80
Austin Butler|2|m|2005|2022|84|78
Rami Malek|2|m|2004|2018|84|78
Mahershala Ali|2|m|2001|2018|90|78
Michael B. Jordan|2|m|1999|2018|82|84
Daniel Kaluuya|2|m|2006|2017|86|74
Dev Patel|2|m|2007|2016|80|74
Ke Huy Quan|2|m|1984|2022|80|72
Ken Watanabe|2|m|1979|2003|84|76
Hiroyuki Sanada|2|m|1975|2024|84|72
Chow Yun-fat|2|m|1976|2000|84|80
Tony Leung|2|m|1983|2000|90|74
Donnie Yen|2|m|1984|2016|76|80
Lee Byung-hun|2|m|1991|2021|84|76
Song Kang-ho|2|m|1996|2019|92|74
Jean Reno|2|m|1979|1996|82|80
Omar Sy|2|m|1999|2021|80|80
Vincent Cassel|2|m|1988|2010|84|74
Javier Bardem|2|m|1990|2007|92|82
Antonio Banderas|2|m|1982|1998|80|86
Mads Mikkelsen|2|m|1996|2016|90|80
Stellan Skarsgård|2|m|1972|2022|86|74
Bill Skarsgård|2|m|2000|2017|78|76
Christoph Waltz|2|m|1977|2010|92|82
Daniel Brühl|2|m|1995|2016|84|78
Matthias Schweighöfer|2|m|2001|2017|72|80
Elyas M'Barek|2|m|2001|2013|72|82
Moritz Bleibtreu|2|m|1992|2004|84|70
Jürgen Prochnow|2|m|1970|1981|84|72
Armin Mueller-Stahl|2|m|1954|1996|88|70
Bruno Ganz|2|m|1960|2004|94|72
August Diehl|2|m|1998|2009|86|66
Tom Schilling|2|m|1999|2013|80|66
Lars Eidinger|2|m|1999|2014|86|66
Albrecht Schuch|2|m|2002|2022|86|62
Louis Hofmann|2|m|2004|2019|78|66
Otto Waalkes|2|m|1973|1985|74|84
Christoph Maria Herbst|2|m|1999|2004|80|74
Bastian Pastewka|2|m|1999|2010|78|74
Hape Kerkeling|2|m|1984|2009|80|82
Mark Ruffalo|2|m|1996|2015|86|84
Tom Hardy|2|m|2001|2015|88|86
Bradley Cooper|2|m|1999|2013|84|86
Woody Harrelson|2|m|1985|2012|84|82
Jeff Goldblum|2|m|1974|1996|82|84
Liam Neeson|2|m|1977|2009|84|88
Russell Crowe|2|m|1990|2000|88|86
Kevin Costner|2|m|1981|1991|78|86
Nicolas Cage|2|m|1982|1997|78|88
John Travolta|2|m|1975|1994|76|88
Richard Gere|2|m|1975|1990|76|84
Sean Penn|2|m|1981|2003|92|80
Ethan Hawke|2|m|1985|2004|86|78
Willem Dafoe|2|m|1980|2018|90|82
Steve Buscemi|2|m|1986|1996|84|74
John Goodman|2|m|1983|1998|84|80
Christopher Walken|2|m|1969|1994|86|82
Laurence Fishburne|2|m|1979|1999|84|82
Wesley Snipes|2|m|1986|1998|76|80
Forest Whitaker|2|m|1982|2006|88|76
Jamie Foxx|2|m|1991|2004|86|86
Andy Serkis|2|m|1987|2003|90|78
Jason Momoa|2|m|1999|2018|70|86
Karl Urban|2|m|1993|2020|78|76
Ben Kingsley|2|m|1966|1982|92|80
Jeffrey Wright|2|m|1990|2016|88|72
Giancarlo Esposito|2|m|1980|2012|86|74
Bryan Cranston|2|m|1987|2012|92|84
Aaron Paul|2|m|1999|2012|82|76
Bob Odenkirk|2|m|1987|2017|86|76
Peter Dinklage|2|m|1995|2014|88|82
Kit Harington|2|m|2008|2015|74|80
Walton Goggins|2|m|1989|2024|86|74
Kyle MacLachlan|2|m|1984|1990|80|74
Andrew Garfield|2|m|2005|2016|86|82
Tobey Maguire|2|m|1993|2004|78|84
Michael Keaton|2|m|1982|1989|86|84
Kevin Bacon|2|m|1978|1995|80|80
Tim Robbins|2|m|1984|1994|86|78
Ed Harris|2|m|1978|2000|88|76
Tommy Lee Jones|2|m|1970|1997|86|84
Gene Hackman|2|m|1967|1992|94|84
Sean Bean|2|m|1984|2011|80|80
Ralph Fiennes|2|m|1990|2005|92|82
Colin Firth|2|m|1984|2010|86|82
Hugh Grant|2|m|1987|1999|80|86
Jude Law|2|m|1994|2004|84|82
Daniel Day-Lewis|2|m|1971|2007|98|84
Eddie Redmayne|2|m|1998|2014|84|78
Alan Rickman|2|m|1985|2001|92|84
Christopher Lee|2|m|1948|2002|86|82
Charles Martinet|2|m|1990|2010|80|72
Nolan North|2|m|1997|2011|80|62
Troy Baker|2|m|2001|2013|84|70
Steve Downes|2|m|1980|2007|74|60
Meryl Streep|2|f|1977|2002|98|94
Sigourney Weaver|2|f|1977|1986|88|86
Jodie Foster|2|f|1976|1991|92|86
Michelle Pfeiffer|2|f|1978|1992|86|84
Julia Roberts|2|f|1986|2000|86|96
Sandra Bullock|2|f|1987|2009|82|92
Nicole Kidman|2|f|1983|2001|90|90
Cate Blanchett|2|f|1992|2013|96|88
Kate Winslet|2|f|1991|2008|94|90
Angelina Jolie|2|f|1993|2005|80|96
Jennifer Lawrence|2|f|2006|2013|86|92
Emma Stone|2|f|2004|2023|90|90
Scarlett Johansson|2|f|1994|2019|84|94
Natalie Portman|2|f|1994|2010|88|88
Anne Hathaway|2|f|1999|2012|84|88
Charlize Theron|2|f|1995|2015|90|88
Halle Berry|2|f|1991|2002|80|86
Viola Davis|2|f|1996|2016|94|84
Octavia Spencer|2|f|1996|2012|84|72
Lupita Nyong'o|2|f|2008|2014|86|76
Zoe Saldaña|2|f|1999|2022|76|84
Zendaya|2|f|2009|2024|82|90
Margot Robbie|2|f|2008|2023|86|92
Florence Pugh|2|f|2014|2023|88|82
Saoirse Ronan|2|f|2003|2018|92|80
Gal Gadot|2|f|2007|2017|68|86
Brie Larson|2|f|1998|2019|84|82
Milla Jovovich|2|f|1988|2002|70|84
Alicia Vikander|2|f|2002|2018|84|76
Anya Taylor-Joy|2|f|2014|2023|86|84
Bella Ramsey|2|f|2016|2023|82|74
Hailee Steinfeld|2|f|2010|2021|82|80
Ella Purnell|2|f|2005|2024|80|74
Freya Allan|2|f|2016|2019|74|62
Anya Chalotra|2|f|2016|2019|76|60
Millie Bobby Brown|2|f|2013|2019|78|86
Winona Ryder|2|f|1986|1994|82|82
Sarah Jessica Parker|2|f|1979|2003|76|80
Jennifer Aniston|2|f|1990|2002|78|90
Courteney Cox|2|f|1984|1998|72|78
Lisa Kudrow|2|f|1989|1998|78|72
Drew Barrymore|2|f|1980|2000|76|84
Whoopi Goldberg|2|f|1985|1992|86|86
Goldie Hawn|2|f|1967|1980|80|84
Diane Keaton|2|f|1970|1980|88|84
Susan Sarandon|2|f|1970|1991|88|80
Jamie Lee Curtis|2|f|1978|2022|84|84
Glenn Close|2|f|1982|1991|92|82
Kathleen Turner|2|f|1981|1986|82|76
Demi Moore|2|f|1981|1991|74|86
Sharon Stone|2|f|1980|1995|78|86
Uma Thurman|2|f|1987|2004|82|84
Gwyneth Paltrow|2|f|1991|2008|80|86
Reese Witherspoon|2|f|1991|2006|84|88
Cameron Diaz|2|f|1994|2003|74|88
Jennifer Lopez|2|f|1986|2001|70|88
Salma Hayek|2|f|1988|2002|78|84
Penélope Cruz|2|f|1992|2008|88|84
Marion Cotillard|2|f|1993|2007|90|80
Audrey Tautou|2|f|1996|2001|82|74
Isabelle Huppert|2|f|1971|2016|94|72
Juliette Binoche|2|f|1983|1996|92|78
Tilda Swinton|2|f|1986|2008|92|78
Helen Mirren|2|f|1967|2006|94|84
Judi Dench|2|f|1957|1998|95|84
Maggie Smith|2|f|1958|2001|95|82
Emma Thompson|2|f|1982|1995|92|84
Emma Watson|2|f|1999|2011|74|90
Keira Knightley|2|f|1993|2005|80|86
Olivia Colman|2|f|2000|2019|94|80
Rosamund Pike|2|f|1998|2014|86|78
Carey Mulligan|2|f|2004|2020|88|74
Michelle Yeoh|2|f|1984|2022|88|86
Gong Li|2|f|1987|1994|90|76
Zhang Ziyi|2|f|1999|2005|84|76
Rinko Kikuchi|2|f|1999|2006|80|62
Franka Potente|2|f|1995|1998|80|74
Diane Kruger|2|f|2000|2009|80|78
Nastassja Kinski|2|f|1975|1984|82|76
Iris Berben|2|f|1968|1990|80|72
Veronica Ferres|2|f|1990|1997|72|70
Nora Tschirner|2|f|2001|2007|74|72
Karoline Herfurth|2|f|2000|2013|78|72
Jella Haase|2|f|2010|2013|76|70
Sandra Hüller|2|f|1999|2023|94|76
Nina Hoss|2|f|1996|2014|90|66
Martina Gedeck|2|f|1986|2006|88|70
Heike Makatsch|2|f|1995|2003|76|68
Paula Beer|2|f|2016|2020|84|62
Alexandra Maria Lara|2|f|1994|2004|80|72
Anke Engelke|2|f|1978|2004|82|80
Emilia Clarke|2|f|2009|2016|78|86
Jenna Ortega|2|f|2012|2023|80|86
Sydney Sweeney|2|f|2009|2024|78|86
Elisabeth Moss|2|f|1990|2017|90|76
Julia Louis-Dreyfus|2|f|1982|2017|90|80
Amy Poehler|2|f|1996|2015|80|80
Kristen Bell|2|f|1998|2013|74|80
Idina Menzel|2|f|1995|2013|80|78
Melissa McCarthy|2|f|1997|2011|80|82
Awkwafina|2|f|2012|2019|74|76
Ana de Armas|2|f|2006|2022|80|84
Daisy Ridley|2|f|2013|2016|74|80
Rosario Dawson|2|f|1995|2005|76|72
Lena Headey|2|f|1989|2014|82|76
Gillian Anderson|2|f|1993|1998|86|82
Claire Danes|2|f|1994|2012|86|76
Sarah Michelle Gellar|2|f|1983|1999|76|80
Jessica Chastain|2|f|2004|2022|90|80
Amy Adams|2|f|1999|2016|90|86
Rachel McAdams|2|f|2001|2005|82|82
Mila Kunis|2|f|1994|2011|74|82
Masako Nozawa|2|f|1957|1989|90|80
Mayumi Tanaka|2|f|1977|2000|84|72
Megumi Hayashibara|2|f|1986|1998|84|72
Ashley Johnson|2|f|1991|2013|80|64
Jennifer Hale|2|f|1991|2012|84|62
Shinichirō Watanabe|0|m|1994|1998|88|72
Mamoru Oshii|0|m|1983|1995|88|70
Helmut Dietl|0|m|1983|1992|86|66
Dominik Graf|0|m|1979|1994|84|56
Detlev Buck|0|m|1993|1993|76|58
John Milius|1|m|1973|1982|82|66
Bob Gale|1|m|1978|1985|84|66
Dan O'Bannon|1|m|1974|1979|82|60
Ed Neumeier|1|m|1987|1997|78|56
Harold Ramis|1|m|1978|1984|84|74
Gary Ross|1|m|1988|1998|80|62
Ted Tally|1|m|1983|1991|84|58
Bo Goldman|1|m|1975|1980|86|56
Frank Darabont|1|m|1985|1994|90|74
Ronald D. Moore|1|m|1989|2004|86|66
J. Michael Straczynski|1|m|1984|1994|82|62
Gene Roddenberry|1|m|1964|1987|84|80
Chris Carter|1|m|1987|1996|84|74
Joe Eszterhas|1|m|1983|1992|72|72
Tom Stoppard|1|m|1966|1998|94|70
Nicholas Meyer|1|m|1976|1982|80|58
Brian Helgeland|1|m|1988|1997|84|62
Kevin Williamson|1|m|1996|1998|78|66
Andrew Kevin Walker|1|m|1995|1995|84|56
Scott Frank|1|m|1991|2020|86|62
Ursula K. Le Guin|1|f|1966|1972|88|70
Isaac Asimov|1|m|1950|1980|88|82
Arthur C. Clarke|1|m|1951|1968|88|78
Frank Herbert|1|m|1965|1984|86|78
Ray Bradbury|1|m|1950|1970|88|76
Roald Dahl|1|m|1961|1988|90|86
Astrid Lindgren|1|f|1945|1980|92|86
Otfried Preußler|1|m|1956|1971|86|72
Patrick Süskind|1|m|1985|2006|86|70
Ken Follett|1|m|1978|1989|78|82
Clive Barker|1|m|1984|1987|82|68
Dean Koontz|1|m|1980|1990|74|76
Robert Ludlum|1|m|1971|1986|74|74
Margaret Atwood|1|f|1969|2017|90|78
Gillian Flynn|1|f|2006|2014|84|72
R. L. Stine|1|m|1986|1995|70|78
Andy Weir|1|m|2011|2015|80|72
Ernest Cline|1|m|2011|2018|72|70
Jack Kirby|1|m|1940|1970|90|78
Chris Claremont|1|m|1975|1991|86|66
Mike Mignola|1|m|1993|2004|84|64
Robert Kirkman|1|m|2003|2013|80|74
Loriot|1|m|1967|1988|94|86
Hideo Kojima|1|m|1987|2015|90|86
Ken Levine|1|m|2007|2013|86|66
Tim Schafer|1|m|1990|1998|86|66
Ron Gilbert|1|m|1987|1991|84|62
Jane Jensen|1|f|1993|1995|80|52
Drew Karpyshyn|1|m|2003|2007|78|52
Yoko Taro|1|m|2003|2017|84|62
Kazushige Nojima|1|m|1995|1997|80|58
Hironobu Sakaguchi|1|m|1987|1997|86|72
Sam Lake|1|m|2001|2023|84|62
Cory Barlog|1|m|2005|2018|84|62
Dan Houser|1|m|1998|2013|86|66
Mari Okada|1|f|2006|2018|80|52
Gen Urobuchi|1|m|2004|2011|84|60
";

        static List<Entry> _all;
        static Dictionary<string, Entry> _byName;

        /// <summary>Ab hier altert niemand mehr: Alter, Können und Bekanntheit bleiben auf dem Stand von 2026 (seit 1.18).</summary>
        public const int AgeStop = 2026;
        /// <summary>Hochzählen, sobald das Verzeichnis neue Leute oder Fächer bekommt: Laufende Spielstände holen sie dann sofort nach.</summary>
        public const int Pack = 5;
        public static List<Entry> All
        {
            get
            {
                if (_all != null) return _all;
                _all = new List<Entry>();
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                foreach (var line in Data.Split('\n'))
                {
                    var p = line.Trim().Split('|');
                    if (p.Length < 7) continue;
                    _all.Add(new Entry
                    {
                        Name = p[0], Role = int.Parse(p[1]), Female = p[2] == "f", Debut = int.Parse(p[3]), PeakYear = int.Parse(p[4]),
                        Skill = double.Parse(p[5], ci), Fame = double.Parse(p[6], ci),
                    });
                }
                var by = new Dictionary<string, Entry>();
                foreach (var e in _all) by[e.Name] = e;
                foreach (var line in Info.Split('\n'))
                {
                    var p = line.Trim().Split('|');
                    if (p.Length >= 3 && by.TryGetValue(p[0], out var e)) { e.Born = int.Parse(p[1]); e.Tags = p[2]; }
                }
                foreach (var line in (Data2 + Data3 + Data4).Split('\n'))
                {
                    var p = line.Trim().Split('|');
                    if (p.Length < 9 || by.ContainsKey(p[0])) continue;
                    var e = new Entry { Name = p[0], Role = int.Parse(p[1]), Female = p[2] == "f", Debut = int.Parse(p[3]), PeakYear = int.Parse(p[4]), Skill = double.Parse(p[5], ci), Fame = double.Parse(p[6], ci), Born = int.Parse(p[7]), Tags = p[8] };
                    _all.Add(e); by[e.Name] = e;
                }
                foreach (var n in Best) if (by.TryGetValue(n, out var e)) { e.Top = true; e.Skill = e.Fame = 100; e.Tags = AllTags; }
                foreach (var line in (MiddleEarth + Data4).Split('\n')) if (by.TryGetValue(line.Trim().Split('|')[0], out var e)) e.Group = 1;
                foreach (var e in _all) e.From = e.Group == 1 && !e.Top && e.Born > 0 ? Math.Min(e.Debut, e.Born + 13) : e.Debut;
                _byName = by;
                return _all;
            }
        }

        public static Entry Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_byName == null) { var _ = All; }
            return _byName.TryGetValue(name, out var e) ? e : null;
        }

        /// <summary>Bekanntheit im Jahr y: Aufbau ab dem Start, Höhepunkt, danach langsam auf mindestens 60 %.</summary>
        public static double FameAt(Entry e, double y)
        {
            if (e.Top) return 100;
            y = Math.Min(y, AgeStop);
            double s = e.PeakYear > e.Debut ? G.Clamp((y - e.Debut) / (e.PeakYear - e.Debut), 0, 1) : 1;
            double v = e.Fame * (0.3 + 0.7 * Math.Pow(s, 1.3));
            if (y > e.PeakYear + 2) v *= Math.Max(0.6, 1 - 0.012 * (y - e.PeakYear - 2));
            return G.Clamp(Math.Max(v, MinOf(e.Name)), 1, 100);
        }

        /// <summary>Können im Jahr y: in den ersten Jahren etwas darunter, im hohen Alter leicht darunter, nie weg.</summary>
        public static double SkillAt(Entry e, double y)
        {
            if (e.Top) return 100;
            y = Math.Min(y, AgeStop);
            double start = G.Clamp((y - e.Debut) / 6.0, 0, 1);
            double v = e.Skill - 8 * (1 - start);
            int late = (int)(y - e.Debut) - 35;
            if (late > 0) v -= Math.Min(8, late * 0.4);
            return G.Clamp(Math.Max(v, MinOf(e.Name)), 15, 99);
        }
    }
}
