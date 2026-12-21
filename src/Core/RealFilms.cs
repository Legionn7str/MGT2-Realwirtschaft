using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Echte Kinohits (seit 1.18): Start, Verleih, Budget und Einspielergebnis in Millionen Dollar (damalige Preise), grobe Bewertung.
    /// Sie laufen als Konkurrenz in den Kinocharts und vergeben Lizenzen für Spiele zum Film. Dazu die Stoffe, deren Filmrechte
    /// du kaufen kannst: Comics, Manga, Romane, Spielzeug, Fernsehserien, gemeinfreie Klassiker und wahre Geschichten.
    /// </summary>
    public static class RealFilms
    {
        public class Film { public string Title, Studio, Prop, Director, Star; public int Year, Month, Genre, Week; public double Budget, Gross, Quality; public bool Animated, Adapted; }
        public class Prop { public string Key, De, En; public int Kind, Genre, From, To, Team; public double Strength, Price, Royalty; public string Name => Loc.De ? De : En; }

        // Titel | Jahr | Monat | Verleih | Budget Mio. | Einspiel Mio. | Bewertung | Genre | a = Animation, p = nach Vorlage | Stoff | Regie | Star
        const string FilmData = @"
Witness|1985|2|P|12|116|87|7|||Peter Weir|Harrison Ford
The Breakfast Club|1985|2|U|1|52|84|5|||John Hughes|Molly Ringwald
Rambo: First Blood Part II|1985|5|T|26|300|48|0|p|rambo|George P. Cosmatos|Sylvester Stallone
The Goonies|1985|6|W|19|125|76|1|||Richard Donner|Corey Feldman
Cocoon|1985|6|F|18|85|74|2|p||Ron Howard|Steve Guttenberg
Back to the Future|1985|7|U|19|389|94|2||bttf|Robert Zemeckis|Michael J. Fox
Commando|1985|10|F|9|58|64|0|||Mark L. Lester|Arnold Schwarzenegger
Rocky IV|1985|11|M|28|300|54|6||rocky|Sylvester Stallone|Sylvester Stallone
Out of Africa|1985|12|U|28|228|72|10|p||Sydney Pollack|Meryl Streep
Top Gun|1986|5|P|15|357|60|0|||Tony Scott|Tom Cruise
Ferris Bueller's Day Off|1986|6|P|5|71|82|5|||John Hughes|Matthew Broderick
Labyrinth|1986|6|T|25|34|74|3|||Jim Henson|David Bowie
Aliens|1986|7|F|18|183|94|2||alien|James Cameron|Sigourney Weaver
Stand by Me|1986|8|C|8|52|91|6|p||Rob Reiner|River Phoenix
Crocodile Dundee|1986|9|P|9|328|80|5|||Peter Faiman|Paul Hogan
Star Trek IV: The Voyage Home|1986|11|P|21|133|82|2|p|startrek|Leonard Nimoy|William Shatner
An American Tail|1986|11|U|9|84|68|11|a||Don Bluth|Christopher Plummer
Platoon|1986|12|O|6|138|88|13|||Oliver Stone|Charlie Sheen
Lethal Weapon|1987|3|W|15|120|80|0|||Richard Donner|Mel Gibson
Predator|1987|6|F|15|98|80|2|||John McTiernan|Arnold Schwarzenegger
RoboCop|1987|7|O|13|53|90|2|||Paul Verhoeven|Peter Weller
Superman IV: The Quest for Peace|1987|7|W|17|37|12|4|p|d_super|Sidney J. Furie|Christopher Reeve
The Living Daylights|1987|7|M|40|191|72|0|p|bond|John Glen|Timothy Dalton
Dirty Dancing|1987|8|X|5|214|70|10|||Emile Ardolino|Patrick Swayze
Fatal Attraction|1987|9|P|14|320|76|7|||Adrian Lyne|Michael Douglas
Wall Street|1987|12|F|15|44|78|6|||Oliver Stone|Michael Douglas
Beetlejuice|1988|4|W|15|75|84|5|||Tim Burton|Michael Keaton
Rambo III|1988|5|T|63|189|41|0|p|rambo|Peter MacDonald|Sylvester Stallone
Who Framed Roger Rabbit|1988|6|D|58|330|96|5|p||Robert Zemeckis|Bob Hoskins
Die Hard|1988|7|F|28|141|94|0|p||John McTiernan|Bruce Willis
Akira|1988|7|X|9|49|90|2|ap|akira|Katsuhiro Otomo|Mitsuo Iwata
The Land Before Time|1988|11|U|12|84|72|11|a||Don Bluth|Pat Hingle
Rain Man|1988|12|M|25|355|88|6|||Barry Levinson|Dustin Hoffman
Twins|1988|12|U|18|216|50|5|||Ivan Reitman|Arnold Schwarzenegger
Indiana Jones and the Last Crusade|1989|5|P|48|474|86|1||indy|Steven Spielberg|Harrison Ford
Ghostbusters II|1989|6|C|40|215|56|5||ghostbusters|Ivan Reitman|Bill Murray
Batman|1989|6|W|35|411|76|4|p|d_batman|Tim Burton|Michael Keaton
Honey, I Shrunk the Kids|1989|6|D|18|222|76|11|||Joe Johnston|Rick Moranis
Lethal Weapon 2|1989|7|W|28|228|80|0|||Richard Donner|Mel Gibson
When Harry Met Sally…|1989|7|C|16|93|90|10|||Rob Reiner|Billy Crystal
Licence to Kill|1989|7|M|32|156|78|0|p|bond|John Glen|Timothy Dalton
Back to the Future Part II|1989|11|U|40|336|66|2||bttf|Robert Zemeckis|Michael J. Fox
The Little Mermaid|1989|11|D|40|211|92|12|ap||Ron Clements & John Musker|Jodi Benson
Driving Miss Daisy|1989|12|W|8|146|82|6|p||Bruce Beresford|Morgan Freeman
Teenage Mutant Ninja Turtles|1990|3|N|14|202|52|0|p|tmnt|Steve Barron|Judith Hoag
Pretty Woman|1990|3|D|14|463|65|10|||Garry Marshall|Julia Roberts
Total Recall|1990|6|T|65|261|82|2|p||Paul Verhoeven|Arnold Schwarzenegger
Ghost|1990|7|P|22|506|74|10|||Jerry Zucker|Patrick Swayze
Goodfellas|1990|9|W|25|47|95|9|p||Martin Scorsese|Robert De Niro
Home Alone|1990|11|F|18|477|66|11|||Chris Columbus|Macaulay Culkin
Dances with Wolves|1990|11|O|22|424|85|14|p||Kevin Costner|Kevin Costner
Edward Scissorhands|1990|12|F|20|86|90|3|||Tim Burton|Johnny Depp
The Silence of the Lambs|1991|2|O|19|273|96|7|p|lambs|Jonathan Demme|Jodie Foster
Robin Hood: Prince of Thieves|1991|6|W|48|390|52|1|p||Kevin Reynolds|Kevin Costner
Terminator 2: Judgment Day|1991|7|T|102|520|93|2||terminator|James Cameron|Arnold Schwarzenegger
The Addams Family|1991|11|P|30|192|66|5|p|addams|Barry Sonnenfeld|Raul Julia
Beauty and the Beast|1991|11|D|25|425|94|12|ap||Gary Trousdale & Kirk Wise|Angela Lansbury
Hook|1991|12|T|70|301|38|1|p||Steven Spielberg|Robin Williams
Star Trek VI: The Undiscovered Country|1991|12|P|30|97|82|2|p|startrek|Nicholas Meyer|William Shatner
Wayne's World|1992|2|P|20|183|80|5|p||Penelope Spheeris|Mike Myers
Basic Instinct|1992|3|T|49|353|58|7|||Paul Verhoeven|Sharon Stone
Alien 3|1992|5|F|55|160|48|2||alien|David Fincher|Sigourney Weaver
Batman Returns|1992|6|W|80|267|80|4|p|d_batman|Tim Burton|Michael Keaton
Unforgiven|1992|8|W|14|159|96|14|||Clint Eastwood|Clint Eastwood
The Last of the Mohicans|1992|9|F|40|143|88|13|p||Michael Mann|Daniel Day-Lewis
Bram Stoker's Dracula|1992|11|C|40|216|70|8|p||Francis Ford Coppola|Gary Oldman
The Bodyguard|1992|11|W|25|411|40|10|||Mick Jackson|Kevin Costner
Aladdin|1992|11|D|28|504|94|12|ap||Ron Clements & John Musker|Robin Williams
Cliffhanger|1993|5|T|70|255|66|0|||Renny Harlin|Sylvester Stallone
Jurassic Park|1993|6|U|63|978|92|2|p|jurassic|Steven Spielberg|Sam Neill
Sleepless in Seattle|1993|6|T|21|228|76|10|||Nora Ephron|Tom Hanks
The Firm|1993|6|P|42|270|76|7|p|grisham|Sydney Pollack|Tom Cruise
The Fugitive|1993|8|W|44|369|95|7|p||Andrew Davis|Harrison Ford
Mrs. Doubtfire|1993|11|F|25|441|72|5|p||Chris Columbus|Robin Williams
Schindler's List|1993|12|U|22|322|98|13|p||Steven Spielberg|Liam Neeson
Speed|1994|6|F|30|350|94|0|||Jan de Bont|Keanu Reeves
The Lion King|1994|6|D|45|968|92|11|a||Roger Allers & Rob Minkoff|Matthew Broderick
Forrest Gump|1994|7|P|55|678|82|6|p||Robert Zemeckis|Tom Hanks
True Lies|1994|7|F|110|378|72|0|p||James Cameron|Arnold Schwarzenegger
The Mask|1994|7|N|23|352|80|5|p|mask|Chuck Russell|Jim Carrey
The Shawshank Redemption|1994|9|C|25|29|91|6|p||Frank Darabont|Tim Robbins
Pulp Fiction|1994|10|X|8|214|92|9|||Quentin Tarantino|John Travolta
Stargate|1994|10|M|55|197|54|2|||Roland Emmerich|Kurt Russell
Dumb and Dumber|1994|12|N|17|247|68|5|||Bobby Farrelly & Peter Farrelly|Jim Carrey
Braveheart|1995|5|P|65|213|78|13|||Mel Gibson|Mel Gibson
Batman Forever|1995|6|W|100|337|42|4|p|d_batman|Joel Schumacher|Val Kilmer
Apollo 13|1995|6|U|52|355|96|13|p|apollo|Ron Howard|Tom Hanks
Pocahontas|1995|6|D|55|346|56|12|a||Mike Gabriel|Mel Gibson
Waterworld|1995|7|U|175|264|45|2|||Kevin Reynolds|Kevin Costner
Se7en|1995|9|N|33|327|84|7|||David Fincher|Brad Pitt
GoldenEye|1995|11|M|60|352|80|0|p|bond|Martin Campbell|Pierce Brosnan
Toy Story|1995|11|D|30|373|98|11|a||John Lasseter|Tom Hanks
Heat|1995|12|W|60|187|86|9|||Michael Mann|Al Pacino
Jumanji|1995|12|T|65|263|56|1|p|jumanji|Joe Johnston|Robin Williams
Twister|1996|5|W|92|495|62|0|||Jan de Bont|Helen Hunt
Mission: Impossible|1996|5|P|80|458|68|0|p|mi|Brian De Palma|Tom Cruise
The Rock|1996|6|D|75|335|68|0|||Michael Bay|Sean Connery
Independence Day|1996|7|F|75|817|68|2|||Roland Emmerich|Will Smith
Scream|1996|12|X|15|173|80|8|||Wes Craven|Neve Campbell
Jerry Maguire|1996|12|T|50|274|84|10|||Cameron Crowe|Tom Cruise
The Lost World: Jurassic Park|1997|5|U|73|619|54|2|p|jurassic|Steven Spielberg|Jeff Goldblum
The Fifth Element|1997|5|C|90|264|71|2|||Luc Besson|Bruce Willis
Face/Off|1997|6|P|80|246|92|0|||John Woo|John Travolta
Hercules|1997|6|D|85|253|82|12|a||Ron Clements & John Musker|Danny DeVito
Batman & Robin|1997|6|W|125|238|12|4|p|d_batman|Joel Schumacher|George Clooney
Men in Black|1997|7|C|90|589|91|2|p|mib|Barry Sonnenfeld|Will Smith
Air Force One|1997|7|C|85|315|76|0|||Wolfgang Petersen|Harrison Ford
Princess Mononoke|1997|7|X|24|194|93|3|a||Hayao Miyazaki|Yōji Matsuda
Starship Troopers|1997|11|T|105|121|72|2|p|troopers|Paul Verhoeven|Casper Van Dien
Titanic|1997|12|P|200|1843|88|10|p|titanic|James Cameron|Leonardo DiCaprio
Tomorrow Never Dies|1997|12|M|110|333|57|0|p|bond|Roger Spottiswoode|Pierce Brosnan
Deep Impact|1998|5|P|80|350|45|2|||Mimi Leder|Robert Duvall
Godzilla|1998|5|T|130|379|20|2|p|godzilla|Roland Emmerich|Matthew Broderick
Mulan|1998|6|D|90|304|86|1|ap||Tony Bancroft|Eddie Murphy
Armageddon|1998|7|D|140|554|38|2|||Michael Bay|Bruce Willis
Saving Private Ryan|1998|7|P|70|482|94|13||dday|Steven Spielberg|Tom Hanks
There's Something About Mary|1998|7|F|23|370|83|5|||Bobby Farrelly & Peter Farrelly|Ben Stiller
Blade|1998|8|N|45|131|58|4|p|m_blade|Stephen Norrington|Wesley Snipes
Rush Hour|1998|9|N|33|244|62|5|||Brett Ratner|Jackie Chan
A Bug's Life|1998|11|D|120|363|92|11|a||John Lasseter|Dave Foley
The Matrix|1999|3|W|63|466|83|2|||Lana & Lilly Wachowski|Keanu Reeves
The Mummy|1999|5|U|80|416|61|1|||Stephen Sommers|Brendan Fraser
Star Wars: Episode I|1999|5|F|115|924|52|2||starwars|George Lucas|Liam Neeson
Notting Hill|1999|5|U|42|364|83|10|||Roger Michell|Julia Roberts
Tarzan|1999|6|D|130|448|89|11|ap||Kevin Lima|Tony Goldwyn
The Blair Witch Project|1999|7|X|1|248|86|8|||Daniel Myrick|Heather Donahue
The Sixth Sense|1999|8|D|40|673|86|7|||M. Night Shyamalan|Bruce Willis
Fight Club|1999|10|F|63|101|80|6|p||David Fincher|Brad Pitt
Toy Story 2|1999|11|D|90|497|97|11|a||John Lasseter|Tom Hanks
The World Is Not Enough|1999|11|M|135|362|52|0|p|bond|Michael Apted|Pierce Brosnan
Gladiator|2000|5|U|103|460|80|13||rome|Ridley Scott|Russell Crowe
Mission: Impossible 2|2000|5|P|125|546|57|0|p|mi|John Woo|Tom Cruise
X-Men|2000|7|F|75|296|82|4|p|m_xmen|Bryan Singer|Hugh Jackman
How the Grinch Stole Christmas|2000|11|U|123|346|49|11|p||Ron Howard|Jim Carrey
Crouching Tiger, Hidden Dragon|2000|12|S|17|214|97|1|p||Ang Lee|Michelle Yeoh
Cast Away|2000|12|F|90|430|89|6|||Robert Zemeckis|Tom Hanks
Shrek|2001|5|A|60|484|88|11|ap||Andrew Adamson|Mike Myers
Pearl Harbor|2001|5|D|140|449|24|13|||Michael Bay|Ben Affleck
The Fast and the Furious|2001|6|U|38|207|54|0|||Rob Cohen|Vin Diesel
Planet of the Apes|2001|7|F|100|362|44|2|p|apes|Tim Burton|Mark Wahlberg
Spirited Away|2001|7|X|19|355|97|3|a||Hayao Miyazaki|Rumi Hiiragi
Der Schuh des Manitu|2001|7|X|5|65|68|5|||Michael Bully Herbig|Michael Bully Herbig
Monsters, Inc.|2001|11|D|115|529|96|11|a||Pete Docter|John Goodman
Harry Potter and the Sorcerer's Stone|2001|11|W|125|975|81|3|p|potter|Chris Columbus|Daniel Radcliffe
Ocean's Eleven|2001|12|W|85|451|83|9|p||Steven Soderbergh|George Clooney
The Lord of the Rings: The Fellowship of the Ring|2001|12|N|93|888|92|3|p|lotr|Peter Jackson|Elijah Wood
Ice Age|2002|3|F|59|383|77|11|a||Chris Wedge|Ray Romano
Spider-Man|2002|5|C|139|822|90|4|p|m_spider|Sam Raimi|Tobey Maguire
Star Wars: Episode II|2002|5|F|115|649|65|2||starwars|George Lucas|Ewan McGregor
Minority Report|2002|6|F|102|358|90|2|p||Steven Spielberg|Tom Cruise
Men in Black II|2002|7|C|140|441|38|2|p|mib|Barry Sonnenfeld|Will Smith
Harry Potter and the Chamber of Secrets|2002|11|W|100|879|82|3|p|potter|Chris Columbus|Daniel Radcliffe
Die Another Day|2002|11|M|140|432|56|0|p|bond|Lee Tamahori|Pierce Brosnan
The Lord of the Rings: The Two Towers|2002|12|N|94|948|95|3|p|lotr|Peter Jackson|Viggo Mortensen
Daredevil|2003|2|F|78|179|43|4|p|m_daredevil|Mark Steven Johnson|Ben Affleck
X2|2003|5|F|125|407|85|4|p|m_xmen|Bryan Singer|Hugh Jackman
The Matrix Reloaded|2003|5|W|150|741|74|2|||Lana & Lilly Wachowski|Keanu Reeves
Finding Nemo|2003|5|D|94|871|98|11|a||Andrew Stanton|Ellen DeGeneres
Hulk|2003|6|U|137|245|62|4|p|m_hulk|Ang Lee|Eric Bana
Pirates of the Caribbean|2003|7|D|140|654|79|1|||Gore Verbinski|Johnny Depp
Terminator 3|2003|7|W|187|433|69|2||terminator|Jonathan Mostow|Arnold Schwarzenegger
Das Wunder von Bern|2003|10|X|7|28|78|6|p|bern|Sönke Wortmann|Louis Klamroth
The Lord of the Rings: The Return of the King|2003|12|N|94|1138|94|3|p|lotr|Peter Jackson|Elijah Wood
The Last Samurai|2003|12|W|140|454|66|13|||Edward Zwick|Tom Cruise
The Punisher|2004|4|L|33|55|29|0|p|m_punisher|Jonathan Hensleigh|Thomas Jane
Shrek 2|2004|5|A|150|928|89|11|a||Andrew Adamson|Mike Myers
Troy|2004|5|W|185|497|54|13|p||Wolfgang Petersen|Brad Pitt
Harry Potter and the Prisoner of Azkaban|2004|6|W|130|797|91|3|p|potter|Alfonso Cuarón|Daniel Radcliffe
Spider-Man 2|2004|7|C|200|789|93|4|p|m_spider|Sam Raimi|Tobey Maguire
I, Robot|2004|7|F|120|353|57|2|p|robot|Alex Proyas|Will Smith
Saw|2004|10|L|1|104|51|8|||James Wan|Cary Elwes
The Incredibles|2004|11|D|92|631|97|4|a||Brad Bird|Craig T. Nelson
Constantine|2005|2|W|100|231|47|8|p||Francis Lawrence|Keanu Reeves
Sin City|2005|4|X|40|159|77|9|p|sincity|Robert Rodriguez|Bruce Willis
Star Wars: Episode III|2005|5|F|113|868|79|2||starwars|George Lucas|Ewan McGregor
Batman Begins|2005|6|W|150|374|85|4|p|d_batman|Christopher Nolan|Christian Bale
War of the Worlds|2005|6|P|132|604|76|2|p||Steven Spielberg|Tom Cruise
Fantastic Four|2005|7|F|100|333|28|4|p|m_ff|Tim Story|Jessica Alba
Harry Potter and the Goblet of Fire|2005|11|W|150|896|88|3|p|potter|Mike Newell|Daniel Radcliffe
The Chronicles of Narnia|2005|12|D|180|745|75|3|p|narnia|Andrew Adamson|Tilda Swinton
King Kong|2005|12|U|207|562|84|1||kingkong|Peter Jackson|Naomi Watts
X-Men: The Last Stand|2006|5|F|210|460|57|4|p|m_xmen|Brett Ratner|Hugh Jackman
The Da Vinci Code|2006|5|C|125|760|26|7|p|davinci|Ron Howard|Tom Hanks
Cars|2006|6|D|120|462|74|11|a||John Lasseter|Owen Wilson
Superman Returns|2006|6|W|223|391|75|4|p|d_super|Bryan Singer|Brandon Routh
Pirates of the Caribbean: Dead Man's Chest|2006|7|D|225|1066|53|1|||Gore Verbinski|Johnny Depp
Das Parfum|2006|9|X|60|136|58|7|p|perfume|Tom Tykwer|Ben Whishaw
Casino Royale|2006|11|C|150|617|94|0|p|bond|Martin Campbell|Daniel Craig
Ghost Rider|2007|2|C|110|229|27|4|p|m_ghost|Mark Steven Johnson|Nicolas Cage
300|2007|3|W|65|456|61|13|p|three100|Zack Snyder|Gerard Butler
Spider-Man 3|2007|5|C|258|895|63|4|p|m_spider|Sam Raimi|Tobey Maguire
Pirates of the Caribbean: At World's End|2007|5|D|300|961|44|1|||Gore Verbinski|Johnny Depp
Ratatouille|2007|6|D|150|624|96|11|a||Brad Bird|Patton Oswalt
Transformers|2007|7|P|150|710|58|2|p|transformers|Michael Bay|Shia LaBeouf
The Simpsons Movie|2007|7|F|75|536|87|5|ap|simpsons|David Silverman|Dan Castellaneta
Harry Potter and the Order of the Phoenix|2007|7|W|150|942|78|3|p|potter|David Yates|Daniel Radcliffe
I Am Legend|2007|12|W|150|585|68|2|p||Francis Lawrence|Will Smith
Iron Man|2008|5|P|140|585|94|4|p|m_iron|Jon Favreau|Robert Downey Jr.
Indiana Jones and the Kingdom of the Crystal Skull|2008|5|P|185|791|77|1||indy|Steven Spielberg|Harrison Ford
WALL·E|2008|6|D|180|527|95|11|a||Andrew Stanton|Ben Burtt
The Incredible Hulk|2008|6|U|150|265|67|4|p|m_hulk|Louis Leterrier|Edward Norton
The Dark Knight|2008|7|W|185|1006|94|4|p|d_batman|Christopher Nolan|Christian Bale
Mamma Mia!|2008|7|U|52|611|55|12|p||Phyllida Lloyd|Meryl Streep
Twilight|2008|11|L|37|408|49|10|p|twilight|Catherine Hardwicke|Kristen Stewart
Slumdog Millionaire|2008|11|F|15|378|91|6|p||Danny Boyle|Dev Patel
Quantum of Solace|2008|11|C|200|590|63|0|p|bond|Marc Forster|Daniel Craig
Watchmen|2009|3|W|130|187|65|4|p|watchmen|Zack Snyder|Jackie Earle Haley
Star Trek|2009|5|P|150|386|94|2|p|startrek|J. J. Abrams|Chris Pine
Up|2009|5|D|175|735|98|11|a||Pete Docter|Ed Asner
The Hangover|2009|6|W|35|469|79|5|||Todd Phillips|Bradley Cooper
Transformers: Revenge of the Fallen|2009|6|P|200|836|20|2|p|transformers|Michael Bay|Shia LaBeouf
Harry Potter and the Half-Blood Prince|2009|7|W|250|934|84|3|p|potter|David Yates|Daniel Radcliffe
District 9|2009|8|C|30|211|90|2|||Neill Blomkamp|Sharlto Copley
2012|2009|11|C|200|791|39|2|||Roland Emmerich|John Cusack
The Twilight Saga: New Moon|2009|11|L|50|711|29|10|p|twilight|Chris Weitz|Kristen Stewart
Avatar|2009|12|F|237|2788|82|2|||James Cameron|Sam Worthington
Alice in Wonderland|2010|3|D|200|1025|51|3|p||Tim Burton|Johnny Depp
Iron Man 2|2010|5|P|200|624|72|4|p|m_iron|Jon Favreau|Robert Downey Jr.
Toy Story 3|2010|6|D|200|1067|98|11|a||Lee Unkrich|Tom Hanks
The Twilight Saga: Eclipse|2010|6|L|68|698|47|10|p|twilight|David Slade|Kristen Stewart
Inception|2010|7|W|160|830|87|2|||Christopher Nolan|Leonardo DiCaprio
Despicable Me|2010|7|I|69|543|81|11|a||Chris Renaud & Pierre Coffin|Steve Carell
Harry Potter and the Deathly Hallows – Part 1|2010|11|W|250|977|77|3|p|potter|David Yates|Daniel Radcliffe
Tron: Legacy|2010|12|D|170|400|51|2|||Joseph Kosinski|Jeff Bridges
Fast Five|2011|4|U|125|626|77|0|||Justin Lin|Vin Diesel
Thor|2011|5|P|150|449|77|4|p|m_thor|Kenneth Branagh|Chris Hemsworth
Transformers: Dark of the Moon|2011|6|P|195|1124|35|2|p|transformers|Michael Bay|Shia LaBeouf
X-Men: First Class|2011|6|F|160|353|86|4|p|m_xmen|Matthew Vaughn|James McAvoy
Green Lantern|2011|6|W|200|220|25|4|p|d_lantern|Martin Campbell|Ryan Reynolds
Harry Potter and the Deathly Hallows – Part 2|2011|7|W|125|1342|96|3|p|potter|David Yates|Daniel Radcliffe
Captain America: The First Avenger|2011|7|P|140|370|80|4|p|m_cap|Joe Johnston|Chris Evans
Intouchables|2011|11|X|10|426|76|5|||Olivier Nakache|Omar Sy
The Hunger Games|2012|3|L|78|694|84|2|p|panem|Gary Ross|Jennifer Lawrence
The Avengers|2012|5|D|220|1519|91|4|p|m_avengers|Joss Whedon|Robert Downey Jr.
The Dark Knight Rises|2012|7|W|250|1081|87|4|p|d_batman|Christopher Nolan|Christian Bale
The Amazing Spider-Man|2012|7|C|230|758|71|4|p|m_spider|Marc Webb|Andrew Garfield
Skyfall|2012|11|C|200|1109|92|0|p|bond|Sam Mendes|Daniel Craig
The Twilight Saga: Breaking Dawn|2012|11|L|136|830|49|10|p|twilight|Bill Condon|Kristen Stewart
The Hobbit: An Unexpected Journey|2012|12|W|200|1017|64|3|p|hobbit|Peter Jackson|Martin Freeman
Django Unchained|2012|12|C|100|426|87|14|||Quentin Tarantino|Jamie Foxx
Iron Man 3|2013|5|D|200|1215|79|4|p|m_iron|Shane Black|Robert Downey Jr.
World War Z|2013|6|P|190|540|66|8|p||Marc Forster|Brad Pitt
Man of Steel|2013|6|W|225|668|57|4|p|d_super|Zack Snyder|Henry Cavill
Pacific Rim|2013|7|W|190|411|72|2|||Guillermo del Toro|Charlie Hunnam
Gravity|2013|10|W|100|723|96|2|||Alfonso Cuarón|Sandra Bullock
Fack ju Göhte|2013|11|X|6|76|70|5|||Bora Dagtekin|Elyas M'Barek
Frozen|2013|11|D|150|1280|90|12|a||Jennifer Lee|Idina Menzel
Thor: The Dark World|2013|11|D|170|645|66|4|p|m_thor|Alan Taylor|Chris Hemsworth
The Hunger Games: Catching Fire|2013|11|L|130|865|90|2|p|panem|Francis Lawrence|Jennifer Lawrence
The Hobbit: The Desolation of Smaug|2013|12|W|225|959|74|3|p|hobbit|Peter Jackson|Martin Freeman
The LEGO Movie|2014|2|W|60|468|96|11|ap|lego|Phil Lord & Christopher Miller|Chris Pratt
Captain America: The Winter Soldier|2014|4|D|177|714|90|4|p|m_cap|Anthony & Joe Russo|Chris Evans
Godzilla (2014)|2014|5|W|160|529|76|2|p|godzilla|Gareth Edwards|Bryan Cranston
The Amazing Spider-Man 2|2014|5|C|255|709|52|4|p|m_spider|Marc Webb|Andrew Garfield
X-Men: Days of Future Past|2014|5|F|205|746|90|4|p|m_xmen|Bryan Singer|Hugh Jackman
Edge of Tomorrow|2014|6|W|178|371|91|2|p||Doug Liman|Tom Cruise
Guardians of the Galaxy|2014|8|D|196|773|92|4|p|m_guardians|James Gunn|Chris Pratt
Interstellar|2014|11|P|165|731|73|2|||Christopher Nolan|Matthew McConaughey
The Hunger Games: Mockingjay – Part 1|2014|11|L|125|755|70|2|p|panem|Francis Lawrence|Jennifer Lawrence
The Hobbit: The Battle of the Five Armies|2014|12|W|250|962|59|3|p|hobbit|Peter Jackson|Martin Freeman
Furious 7|2015|4|U|190|1515|81|0|||James Wan|Vin Diesel
Avengers: Age of Ultron|2015|5|D|365|1405|76|4|p|m_avengers|Joss Whedon|Robert Downey Jr.
Mad Max: Fury Road|2015|5|W|155|380|97|0||madmax|George Miller|Tom Hardy
Jurassic World|2015|6|U|150|1671|71|2|p|jurassic|Colin Trevorrow|Chris Pratt
Inside Out|2015|6|D|175|858|98|11|a||Pete Docter|Amy Poehler
Minions|2015|7|I|74|1159|55|11|a||Pierre Coffin & Kyle Balda|Sandra Bullock
Ant-Man|2015|7|D|130|519|83|4|p|m_ant|Peyton Reed|Paul Rudd
The Martian|2015|10|F|108|630|91|2|p|martian|Ridley Scott|Matt Damon
Spectre|2015|11|C|245|881|63|0|p|bond|Sam Mendes|Daniel Craig
The Hunger Games: Mockingjay – Part 2|2015|11|L|160|658|69|2|p|panem|Francis Lawrence|Jennifer Lawrence
Star Wars: The Force Awakens|2015|12|D|447|2068|93|2||starwars|J. J. Abrams|Harrison Ford
Deadpool|2016|2|F|58|782|85|4|p|m_deadpool|Tim Miller|Ryan Reynolds
Zootopia|2016|3|D|150|1025|98|11|a||Rich Moore & Byron Howard|Jason Bateman
Batman v Superman: Dawn of Justice|2016|3|W|250|874|29|4|p|d_batman|Zack Snyder|Ben Affleck
Captain America: Civil War|2016|5|D|250|1153|90|4|p|m_cap|Anthony & Joe Russo|Chris Evans
X-Men: Apocalypse|2016|5|F|178|544|47|4|p|m_xmen|Bryan Singer|James McAvoy
Your Name.|2016|8|X|4|382|98|10|a||Makoto Shinkai|Ryunosuke Kamiki
Suicide Squad|2016|8|W|175|749|26|4|p|d_squad|David Ayer|Will Smith
Doctor Strange|2016|11|D|165|677|89|4|p|m_strange|Scott Derrickson|Benedict Cumberbatch
Rogue One|2016|12|D|200|1056|84|2||starwars|Gareth Edwards|Felicity Jones
La La Land|2016|12|L|30|447|91|12|||Damien Chazelle|Emma Stone
Get Out|2017|2|U|5|255|98|8|||Jordan Peele|Daniel Kaluuya
Logan|2017|3|F|97|619|93|4|p|m_xmen|James Mangold|Hugh Jackman
Wonder Woman|2017|6|W|150|822|93|4|p|d_wonder|Patty Jenkins|Gal Gadot
Dunkirk|2017|7|W|100|530|92|13|p||Christopher Nolan|Fionn Whitehead
Spider-Man: Homecoming|2017|7|C|175|880|92|4|p|m_spider|Jon Watts|Tom Holland
It|2017|9|W|35|701|86|8|p|it|Andy Muschietti|Bill Skarsgård
Blade Runner 2049|2017|10|W|150|277|88|2|p|bladerunner|Denis Villeneuve|Ryan Gosling
Thor: Ragnarok|2017|11|D|180|855|93|4|p|m_thor|Taika Waititi|Chris Hemsworth
Justice League|2017|11|W|300|661|39|4|p|d_league|Zack Snyder|Ben Affleck
Jumanji: Welcome to the Jungle|2017|12|C|90|962|76|1|p|jumanji|Jake Kasdan|Dwayne Johnson
Star Wars: The Last Jedi|2017|12|D|300|1334|91|2||starwars|Rian Johnson|Daisy Ridley
Black Panther|2018|2|D|200|1349|96|4|p|m_panther|Ryan Coogler|Chadwick Boseman
A Quiet Place|2018|4|P|17|341|96|8|||John Krasinski|Emily Blunt
Avengers: Infinity War|2018|4|D|325|2052|85|4|p|m_avengers|Anthony & Joe Russo|Robert Downey Jr.
Mission: Impossible – Fallout|2018|7|P|178|791|97|0|p|mi|Christopher McQuarrie|Tom Cruise
Ant-Man and the Wasp|2018|7|D|162|623|87|4|p|m_ant|Peyton Reed|Paul Rudd
Venom|2018|10|C|100|856|30|4|p|m_spider|Ruben Fleischer|Tom Hardy
Bohemian Rhapsody|2018|11|F|52|910|60|6|p||Bryan Singer|Rami Malek
Spider-Man: Into the Spider-Verse|2018|12|C|90|384|97|4|ap|m_spider|Bob Persichetti & Peter Ramsey|Shameik Moore
Aquaman|2018|12|W|160|1152|66|4|p|d_aqua|James Wan|Jason Momoa
Captain Marvel|2019|3|D|152|1131|79|4|p|m_marvel|Anna Boden & Ryan Fleck|Brie Larson
Avengers: Endgame|2019|4|D|356|2799|94|4|p|m_avengers|Anthony & Joe Russo|Robert Downey Jr.
Parasite|2019|5|X|12|262|99|7|||Bong Joon-ho|Song Kang-ho
Spider-Man: Far From Home|2019|7|C|160|1132|90|4|p|m_spider|Jon Watts|Tom Holland
The Lion King (Remake)|2019|7|D|250|1662|52|11|a||Jon Favreau|Donald Glover
Joker|2019|10|W|55|1079|69|6|p|d_joker|Todd Phillips|Joaquin Phoenix
Star Wars: The Rise of Skywalker|2019|12|D|275|1077|51|2||starwars|J. J. Abrams|Daisy Ridley
Tenet|2020|8|W|205|365|69|2|||Christopher Nolan|John David Washington
Demon Slayer: Mugen Train|2020|10|X|16|507|98|3|ap||Haruo Sotozaki|Natsuki Hanae
Black Widow|2021|7|D|200|380|79|4|p|m_widow|Cate Shortland|Scarlett Johansson
Shang-Chi and the Legend of the Ten Rings|2021|9|D|150|432|91|4|p|m_shang|Destin Daniel Cretton|Simu Liu
Dune|2021|10|W|165|435|83|2|p|dune|Denis Villeneuve|Timothée Chalamet
No Time to Die|2021|10|M|250|774|83|0|p|bond|Cary Joji Fukunaga|Daniel Craig
Spider-Man: No Way Home|2021|12|C|200|1922|93|4|p|m_spider|Jon Watts|Tom Holland
The Batman|2022|3|W|185|772|85|4|p|d_batman|Matt Reeves|Robert Pattinson
Everything Everywhere All at Once|2022|4|X|25|143|94|2|||Daniel Kwan|Michelle Yeoh
Top Gun: Maverick|2022|5|P|170|1496|96|0|||Joseph Kosinski|Tom Cruise
Doctor Strange in the Multiverse of Madness|2022|5|D|200|956|74|4|p|m_strange|Sam Raimi|Benedict Cumberbatch
Thor: Love and Thunder|2022|7|D|250|761|63|4|p|m_thor|Taika Waititi|Chris Hemsworth
Im Westen nichts Neues|2022|10|X|20|8|90|13|p||Edward Berger|Felix Kammerer
Black Panther: Wakanda Forever|2022|11|D|250|859|83|4|p|m_panther|Ryan Coogler|Letitia Wright
Avatar: The Way of Water|2022|12|F|400|2320|76|2|||James Cameron|Sam Worthington
Guardians of the Galaxy Vol. 3|2023|5|D|250|845|82|4|p|m_guardians|James Gunn|Chris Pratt
Spider-Man: Across the Spider-Verse|2023|6|C|100|691|95|4|ap|m_spider|Joaquim Dos Santos|Shameik Moore
Barbie|2023|7|W|145|1446|88|5|p|barbie|Greta Gerwig|Margot Robbie
Oppenheimer|2023|7|U|100|975|93|13|p||Christopher Nolan|Cillian Murphy
The Marvels|2023|11|D|270|206|62|4|p|m_marvel|Nia DaCosta|Brie Larson
Godzilla Minus One|2023|12|X|12|116|98|2|p|godzilla|Takashi Yamazaki|Ryunosuke Kamiki
Dune: Part Two|2024|3|W|190|715|92|2|p|dune|Denis Villeneuve|Timothée Chalamet
Inside Out 2|2024|6|D|200|1699|91|11|a||Kelsey Mann|Amy Poehler
Deadpool & Wolverine|2024|7|D|200|1338|78|4|p|m_deadpool|Shawn Levy|Ryan Reynolds
Alien: Romulus|2024|8|F|80|351|80|8||alien|Fede Álvarez|Cailee Spaeny
Conclave|2024|10|X|20|128|93|7|p||Edward Berger|Ralph Fiennes
Gladiator II|2024|11|P|250|462|70|13||rome|Ridley Scott|Paul Mescal
Wicked|2024|11|U|150|756|88|12|p||Jon M. Chu|Cynthia Erivo
Moana 2|2024|11|D|150|1059|61|12|a||David G. Derrick Jr.|Auli'i Cravalho
Captain America: Brave New World|2025|2|D|180|415|46|4|p|m_cap|Julius Onah|Anthony Mackie
Sinners|2025|4|W|90|368|97|8|||Ryan Coogler|Michael B. Jordan
Thunderbolts*|2025|5|D|180|382|88|4|p||Jake Schreier|Florence Pugh
Mission: Impossible – The Final Reckoning|2025|5|P|350|599|80|0|p|mi|Christopher McQuarrie|Tom Cruise
How to Train Your Dragon|2025|6|U|150|636|77|3|p||Dean DeBlois|Mason Thames
F1|2025|6|W|200|630|82|6|||Joseph Kosinski|Brad Pitt
Superman|2025|7|W|225|616|83|4|p|d_super|James Gunn|David Corenswet
The Fantastic Four: First Steps|2025|7|D|200|522|86|4|p|m_ff|Matt Shakman|Pedro Pascal
Jurassic World Rebirth|2025|7|U|180|868|51|2|p|jurassic|Gareth Edwards|Scarlett Johansson
Weapons|2025|8|W|38|268|94|8|||Zach Cregger|Julia Garner
";

        // Schlüssel | Deutsch | Englisch | Art (0 Comic, 1 Manga/Japan, 2 Roman, 3 Spielzeug, 4 Fernsehserie, 5 gemeinfrei, 6 wahre Geschichte, 7 Filmreihe) | Genre | frei ab | frei bis (0 = nur komplett zu kaufen) | Stärke | Preis Mio. $ (2020) | Beteiligung % | Teamfilm-Gruppe
        const string PropData = @"
m_avengers|The Avengers|The Avengers|0|4|1985|2008|84|45|5|1
m_spider|Spider-Man|Spider-Man|0|4|1985|1998|90|38|5|1
m_xmen|X-Men|X-Men|0|4|1985|1994|82|26|5|1
m_iron|Iron Man|Iron Man|0|4|1985|2005|64|10|4|1
m_cap|Captain America|Captain America|0|4|1985|2005|66|11|4|1
m_hulk|Hulk|Hulk|0|4|1985|2000|72|16|4|1
m_thor|Thor|Thor|0|4|1985|2006|60|9|4|1
m_ff|Fantastic Four|Fantastic Four|0|4|1986|1999|66|14|4|1
m_daredevil|Daredevil|Daredevil|0|4|1985|1999|56|7|4|2
m_blade|Blade|Blade|0|4|1985|1996|46|4|4|2
m_strange|Doctor Strange|Doctor Strange|0|4|1985|2006|52|6|4|1
m_panther|Black Panther|Black Panther|0|4|1985|2006|56|7|4|1
m_guardians|Guardians of the Galaxy|Guardians of the Galaxy|0|4|1990|2009|44|4|4|1
m_ant|Ant-Man|Ant-Man|0|4|1985|2006|40|3|4|1
m_deadpool|Deadpool|Deadpool|0|4|1991|2004|52|5|4|2
m_punisher|The Punisher|The Punisher|0|0|1985|2001|52|5|3|2
m_widow|Black Widow|Black Widow|0|4|1985|2006|46|4|4|1
tmnt|Teenage Mutant Ninja Turtles|Teenage Mutant Ninja Turtles|0|0|1986|1989|74|9|4|0
dredd|Judge Dredd|Judge Dredd|0|2|1985|1994|52|5|3|0
mask|Die Maske|The Mask|0|5|1988|1993|50|4|3|0
mib|Men in Black|Men in Black|0|2|1990|1996|52|6|4|0
hellboy|Hellboy|Hellboy|0|8|1994|2003|50|5|3|0
spawn|Spawn|Spawn|0|8|1992|1996|58|6|3|0
sincity|Sin City|Sin City|0|9|1991|2004|52|5|3|0
three100|300|300|0|13|1998|2005|54|5|3|0
watchmen|Watchmen|Watchmen|0|4|1987|2005|60|9|4|0
walking|The Walking Dead|The Walking Dead|0|8|2004|2009|62|6|4|0
scott|Scott Pilgrim|Scott Pilgrim|0|5|2004|2008|44|3|3|0
asterix|Asterix|Asterix|0|11|1985|1998|78|18|5|0
tintin|Tim und Struppi|The Adventures of Tintin|0|1|1985|2008|74|18|5|0
luckyluke|Lucky Luke|Lucky Luke|0|14|1985|2030|58|6|3|0
smurfs|Die Schlümpfe|The Smurfs|0|11|1985|2009|66|10|4|0
garfield|Garfield|Garfield|0|11|1985|2003|64|10|4|0
peanuts|Die Peanuts|Peanuts|0|11|1985|2012|68|14|5|0
sandman|Sandman|The Sandman|0|3|1990|2018|60|8|4|0
akira|Akira|Akira|1|2|1985|1986|72|8|3|0
dragonball|Dragon Ball|Dragon Ball|1|0|1986|2007|82|16|4|0
sailor|Sailor Moon|Sailor Moon|1|3|1992|2030|70|10|4|0
onepiece|One Piece|One Piece|1|1|1998|2019|84|26|5|0
naruto|Naruto|Naruto|1|0|2000|2030|80|20|4|0
deathnote|Death Note|Death Note|1|7|2004|2014|70|9|4|0
gits|Ghost in the Shell|Ghost in the Shell|1|2|1990|2008|66|9|4|0
evangelion|Neon Genesis Evangelion|Neon Genesis Evangelion|1|2|1996|2030|72|12|4|0
godzilla|Godzilla|Godzilla|1|2|1985|1997|78|20|5|0
gundam|Gundam|Gundam|1|2|1985|2020|72|12|4|0
lotr|Der Herr der Ringe|The Lord of the Rings|2|3|1985|1997|90|40|5|0
hobbit|Der Hobbit|The Hobbit|2|3|1985|2008|80|26|5|0
potter|Harry Potter|Harry Potter|2|3|1997|1999|92|34|5|0
narnia|Die Chroniken von Narnia|The Chronicles of Narnia|2|3|1985|2003|76|16|4|0
dune|Dune – Der Wüstenplanet|Dune|2|2|1985|2018|74|16|4|0
foundation|Foundation|Foundation|2|2|1985|2017|64|9|3|0
robot|Ich, der Roboter|I, Robot|2|2|1985|2002|60|8|3|0
neuromancer|Neuromancer|Neuromancer|2|2|1985|2023|58|7|3|0
ender|Das große Spiel|Ender's Game|2|2|1986|2011|58|7|3|0
hitchhiker|Per Anhalter durch die Galaxis|The Hitchhiker's Guide to the Galaxy|2|5|1985|2003|66|9|3|0
troopers|Starship Troopers|Starship Troopers|2|2|1985|1995|54|5|3|0
jurassic|Jurassic Park|Jurassic Park|2|2|1990|1991|84|14|5|0
grisham|Die Firma|The Firm|2|7|1990|1992|66|7|4|0
lambs|Das Schweigen der Lämmer|The Silence of the Lambs|2|7|1987|1989|62|5|3|0
redoct|Jagd auf Roter Oktober|The Hunt for Red October|2|7|1985|1988|64|6|3|0
it|Es|It|2|8|1986|2014|78|10|4|0
darktower|Der dunkle Turm|The Dark Tower|2|3|1985|2014|62|9|4|0
medicus|Der Medicus|The Physician|2|13|1987|2011|58|4|3|0
perfume|Das Parfum|Perfume|2|7|1985|2003|66|10|3|0
swarm|Der Schwarm|The Swarm|2|2|2004|2020|56|4|3|0
inkheart|Tintenherz|Inkheart|2|3|2003|2006|58|5|3|0
momo|Momo|Momo|2|11|1985|2022|60|5|3|0
davinci|Sakrileg|The Da Vinci Code|2|7|2003|2004|84|9|4|0
twilight|Biss zum Morgengrauen|Twilight|2|10|2005|2007|74|5|4|0
panem|Die Tribute von Panem|The Hunger Games|2|2|2008|2010|76|5|4|0
martian|Der Marsianer|The Martian|2|2|2011|2013|62|4|3|0
rpo|Ready Player One|Ready Player One|2|2|2011|2015|62|6|3|0
threebody|Die drei Sonnen|The Three-Body Problem|2|2|2008|2019|64|8|4|0
metro|Metro 2033|Metro 2033|2|8|2005|2030|56|4|3|0
witcher|Der Hexer|The Witcher|2|3|1993|2016|62|5|3|0
percy|Percy Jackson|Percy Jackson|2|3|2005|2008|60|5|3|0
orient|Mord im Orient-Express|Murder on the Orient Express|2|9|1985|2014|66|8|3|0
transformers|Transformers|Transformers|3|2|1985|2004|80|22|5|0
gijoe|G.I. Joe|G.I. Joe|3|0|1985|2006|68|12|4|0
heman|Masters of the Universe|Masters of the Universe|3|3|1985|2030|66|10|4|0
barbie|Barbie|Barbie|3|5|1985|2020|80|24|6|0
lego|LEGO|LEGO|3|11|1999|2011|82|30|6|0
playmobil|Playmobil|Playmobil|3|11|1985|2017|52|4|3|0
hotwheels|Hot Wheels|Hot Wheels|3|0|1985|2030|58|7|4|0
ateam|Das A-Team|The A-Team|4|0|1986|2008|64|8|4|0
miami|Miami Vice|Miami Vice|4|9|1989|2004|60|9|4|0
knight|Knight Rider|Knight Rider|4|0|1986|2030|60|8|4|0
addams|Die Addams Family|The Addams Family|4|5|1985|1990|60|7|4|0
drwho|Doctor Who|Doctor Who|4|2|1989|2004|64|12|5|0
raumpatrouille|Raumpatrouille Orion|Raumpatrouille Orion|4|2|1985|2030|42|2|3|0
thunderbirds|Thunderbirds|Thunderbirds|4|1|1985|2002|48|4|3|0
jumanji|Jumanji|Jumanji|2|1|1985|1994|50|3|3|0
dracula|Dracula|Dracula|5|8|1985|9999|66|0|0|3
frankenstein|Frankenstein|Frankenstein|5|8|1985|9999|62|0|0|3
wolfman|Der Werwolf|The Wolf Man|5|8|1985|9999|48|0|0|3
invisible|Der Unsichtbare|The Invisible Man|5|8|1985|9999|50|0|0|3
jekyll|Dr. Jekyll und Mr. Hyde|Dr. Jekyll and Mr. Hyde|5|8|1985|9999|52|0|0|3
holmes|Sherlock Holmes|Sherlock Holmes|5|9|1985|9999|68|0|0|0
robin|Robin Hood|Robin Hood|5|1|1985|9999|64|0|0|0
arthur|König Artus|King Arthur|5|3|1985|9999|60|0|0|0
musketeers|Die drei Musketiere|The Three Musketeers|5|1|1985|9999|60|0|0|0
montecristo|Der Graf von Monte Christo|The Count of Monte Cristo|5|1|1985|9999|56|0|0|0
alice|Alice im Wunderland|Alice in Wonderland|5|3|1985|9999|64|0|0|0
peterpan|Peter Pan|Peter Pan|5|11|1985|9999|62|0|0|0
oz|Der Zauberer von Oz|The Wizard of Oz|5|12|1985|9999|64|0|0|0
treasure|Die Schatzinsel|Treasure Island|5|1|1985|9999|54|0|0|0
grimm|Grimms Märchen|Grimm's Fairy Tales|5|11|1985|9999|58|0|0|0
hercules|Herkules|Hercules|5|1|1985|9999|54|0|0|0
troy|Trojanischer Krieg|The Trojan War|5|13|1985|9999|56|0|0|0
odyssey|Die Odyssee|The Odyssey|5|1|1985|9999|58|0|0|0
nibelungen|Die Nibelungen|The Nibelungs|5|3|1985|9999|48|0|0|0
romeo|Romeo und Julia|Romeo and Juliet|5|10|1985|9999|62|0|0|0
pride|Stolz und Vorurteil|Pride and Prejudice|5|10|1985|9999|60|0|0|0
warworlds|Krieg der Welten|The War of the Worlds|5|2|1985|9999|62|0|0|0
nemo|20.000 Meilen unter dem Meer|20,000 Leagues Under the Sea|5|1|1985|9999|56|0|0|0
phantom|Das Phantom der Oper|The Phantom of the Opera|5|12|1985|9999|58|0|0|0
carol|Eine Weihnachtsgeschichte|A Christmas Carol|5|11|1985|9999|58|0|0|0
nights|Tausendundeine Nacht|One Thousand and One Nights|5|3|1985|9999|58|0|0|0
titanic|Der Untergang der Titanic|The Sinking of the Titanic|6|10|1985|9999|64|0|0|0
apollo|Apollo 13|Apollo 13|6|13|1985|1993|58|2|2|0
dday|D-Day|D-Day|6|13|1985|9999|58|0|0|0
stalingrad|Stalingrad|Stalingrad|6|13|1985|9999|48|0|0|0
rome|Gladiatoren im alten Rom|Gladiators of Ancient Rome|6|13|1985|9999|56|0|0|0
chernobyl|Tschernobyl|Chernobyl|6|6|1988|9999|54|0|0|0
bern|Das Wunder von Bern|The Miracle of Bern|6|6|1985|9999|46|0|0|0
moon|Die Mondlandung|The Moon Landing|6|13|1985|9999|58|0|0|0
pirates|Das goldene Zeitalter der Piraten|The Golden Age of Piracy|6|1|1985|9999|52|0|0|0
goldrush|Goldrausch am Klondike|The Klondike Gold Rush|6|14|1985|9999|46|0|0|0
siliconv|Garagenfirmen im Silicon Valley|Garage Start-ups of Silicon Valley|6|6|1990|9999|48|0|0|0
m_marvel|Captain Marvel|Captain Marvel|0|4|1985|2012|48|5|4|1
m_ghost|Ghost Rider|Ghost Rider|0|4|1985|2000|44|4|4|2
m_shang|Shang-Chi|Shang-Chi|0|4|1985|2017|36|3|4|1
d_batman|Batman|Batman|0|4|0|0|90|420|0|4
d_super|Superman|Superman|0|4|0|0|84|330|0|4
d_wonder|Wonder Woman|Wonder Woman|0|4|0|0|66|110|0|4
d_joker|Der Joker|The Joker|0|7|0|0|68|120|0|4
d_aqua|Aquaman|Aquaman|0|4|0|0|50|45|0|4
d_flash|The Flash|The Flash|0|4|0|0|58|70|0|4
d_lantern|Green Lantern|Green Lantern|0|4|0|0|50|45|0|4
d_squad|Suicide Squad|Suicide Squad|0|4|0|0|46|35|0|4
d_league|Justice League|Justice League|0|4|0|0|76|210|0|4
starwars|Star Wars|Star Wars|7|2|0|0|98|1500|0|0
indy|Indiana Jones|Indiana Jones|7|1|0|0|86|420|0|0
bond|James Bond|James Bond|7|0|0|0|90|900|0|0
startrek|Star Trek|Star Trek|7|2|0|0|78|420|0|0
alien|Alien|Alien|7|8|0|0|72|210|0|0
terminator|Terminator|Terminator|7|2|0|0|72|170|0|0
rocky|Rocky|Rocky|7|6|0|0|74|190|0|0
rambo|Rambo|Rambo|7|0|0|0|64|95|0|0
ghostbusters|Ghostbusters|Ghostbusters|7|5|0|0|76|210|0|0
bttf|Zurück in die Zukunft|Back to the Future|7|2|1986|0|84|300|0|0
madmax|Mad Max|Mad Max|7|0|0|0|58|65|0|0
mi|Mission: Impossible|Mission: Impossible|4|0|0|0|64|120|0|0
apes|Planet der Affen|Planet of the Apes|7|2|0|0|62|110|0|0
bladerunner|Blade Runner|Blade Runner|7|2|0|0|56|50|0|0
jaws|Der weiße Hai|Jaws|7|8|0|0|66|110|0|0
halloween|Halloween|Halloween|7|8|0|0|56|45|0|0
elm|Nightmare on Elm Street|A Nightmare on Elm Street|7|8|1985|0|58|50|0|0
friday|Freitag der 13.|Friday the 13th|7|8|0|0|54|40|0|0
kingkong|King Kong|King Kong|7|1|0|0|68|130|0|0
conan|Conan der Barbar|Conan the Barbarian|7|3|0|0|52|40|0|0
neverending|Die unendliche Geschichte|The NeverEnding Story|7|3|0|0|58|45|0|0
muppets|Die Muppets|The Muppets|4|11|0|0|68|160|0|0
simpsons|Die Simpsons|The Simpsons|4|5|1990|0|80|420|0|0
southpark|South Park|South Park|4|5|1998|0|62|130|0|0
digimon|Digimon|Digimon|1|1|1999|2030|60|9|4|0
";

        static readonly Dictionary<string, string> StudioNames = new Dictionary<string, string>
        {
            ["U"] = "Universal Pictures", ["W"] = "Warner Bros.", ["P"] = "Paramount Pictures", ["C"] = "Columbia Pictures", ["S"] = "Sony Pictures", ["T"] = "TriStar Pictures",
            ["F"] = "20th Century Fox", ["D"] = "Walt Disney Pictures", ["N"] = "New Line Cinema", ["L"] = "Lionsgate", ["A"] = "DreamWorks Animation", ["I"] = "Illumination",
            ["O"] = "Orion Pictures", ["M"] = "MGM", ["X"] = "Independent",
        };

        static List<Film> _films; static List<Prop> _props;
        public static List<Film> Films
        {
            get
            {
                if (_films != null) return _films;
                var ci = CultureInfo.InvariantCulture; var l = new List<Film>();
                foreach (var line in FilmData.Split('\n'))
                {
                    var p = line.Trim().Split('|'); if (p.Length < 12) continue;
                    var f = new Film
                    {
                        Title = p[0], Year = int.Parse(p[1]), Month = int.Parse(p[2]), Studio = StudioNames.TryGetValue(p[3], out var s) ? s : "Independent", Budget = double.Parse(p[4], ci) * 1e6, Gross = double.Parse(p[5], ci) * 1e6,
                        Quality = double.Parse(p[6], ci), Genre = int.Parse(p[7]), Animated = p[8].Contains("a"), Adapted = p[8].Contains("p"), Prop = p[9], Director = p[10], Star = p[11],
                    };
                    if (p[3] == "F" && f.Year >= 2020) f.Studio = "20th Century Studios";
                    f.Week = f.Year * 48 + (f.Month - 1) * 4 + (l.Count % 3);
                    l.Add(f);
                }
                return _films = l;
            }
        }

        public static List<Prop> Props
        {
            get
            {
                if (_props != null) return _props;
                var ci = CultureInfo.InvariantCulture; var l = new List<Prop>();
                foreach (var line in PropData.Split('\n'))
                {
                    var p = line.Trim().Split('|'); if (p.Length < 11) continue;
                    l.Add(new Prop { Key = p[0], De = p[1], En = p[2], Kind = int.Parse(p[3]), Genre = int.Parse(p[4]), From = int.Parse(p[5]), To = int.Parse(p[6]), Strength = double.Parse(p[7], ci), Price = double.Parse(p[8], ci) * 1e6, Royalty = double.Parse(p[9], ci) / 100, Team = int.Parse(p[10]) });
                }
                return _props = l;
            }
        }

        /// <summary>Komplettpakete: mehrere Marken auf einmal, für immer und mit Rabatt.</summary>
        public class Bundle { public string Key, De, En, UniDe, UniEn; public Func<Prop, bool> Has; public string Name => Loc.De ? De : En; }
        public static readonly Bundle[] Bundles =
        {
            new Bundle { Key = "marvel", De = "Marvel komplett", En = "All of Marvel", UniDe = "Marvel-Universum", UniEn = "Marvel Universe", Has = p => p.Key.StartsWith("m_") },
            new Bundle { Key = "dc", De = "DC komplett", En = "All of DC", UniDe = "DC-Universum", UniEn = "DC Universe", Has = p => p.Key.StartsWith("d_") },
            new Bundle { Key = "tolkien", De = "Mittelerde (Der Herr der Ringe & Der Hobbit)", En = "Middle-earth (The Lord of the Rings & The Hobbit)", UniDe = "Mittelerde", UniEn = "Middle-earth", Has = p => p.Key == "lotr" || p.Key == "hobbit" },
            new Bundle { Key = "lucas", De = "Lucasfilm-Paket (Star Wars & Indiana Jones)", En = "Lucasfilm package (Star Wars & Indiana Jones)", Has = p => p.Key == "starwars" || p.Key == "indy" },
            new Bundle { Key = "slasher", De = "Horror-Ikonen (Halloween, Nightmare on Elm Street, Freitag der 13.)", En = "Horror icons (Halloween, A Nightmare on Elm Street, Friday the 13th)", UniDe = "Horror-Ikonen", UniEn = "Horror icons", Has = p => p.Key == "halloween" || p.Key == "elm" || p.Key == "friday" },
            new Bundle { Key = "shonen", De = "Manga-Helden (Dragon Ball, One Piece, Naruto)", En = "Manga heroes (Dragon Ball, One Piece, Naruto)", Has = p => p.Key == "dragonball" || p.Key == "onepiece" || p.Key == "naruto" },
        };

        public static Prop FindProp(string key) => string.IsNullOrEmpty(key) ? null : Props.FirstOrDefault(p => p.Key == key);

        public static string KindName(int k)
        {
            switch (k)
            {
                case 0: return "Comic";
                case 1: return Loc.T("Manga & Japan", "Manga & Japan");
                case 2: return Loc.T("Roman", "Novel");
                case 3: return Loc.T("Spielzeug", "Toy");
                case 4: return Loc.T("Fernsehserie", "TV series");
                case 5: return Loc.T("gemeinfreier Klassiker", "public-domain classic");
                case 7: return Loc.T("Filmreihe", "film series");
                default: return Loc.T("wahre Geschichte", "true story");
            }
        }
    }
}
