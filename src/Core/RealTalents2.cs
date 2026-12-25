namespace Realwirtschaft
{
    /// <summary>
    /// Erweiterung des Filmtalent-Verzeichnisses (seit 1.18): weitere Darsteller, Regie und Drehbuch, dazu Filmmusik (Rolle 3) und
    /// Produzenten (Rolle 4) sowie Jahrgang und Genre-Stärken aller Leute. Die Werte sind grobe Spielwerte, keine Urteile.
    /// Genre-Kürzel: A Action, S Sci-Fi/Fantasy, C Komödie, D Drama, T Thriller, H Horror, R Romanze, M Musik, F Familie,
    /// W Western, V Stimme/Animation.
    /// </summary>
    public static partial class RealTalents
    {
        // Name | Jahrgang (0 = Duo) | Genre-Stärken
        const string Info = @"
Steven Spielberg|1946|ASDF
George Lucas|1944|ASF
Martin Scorsese|1942|DT
Francis Ford Coppola|1939|DT
Ridley Scott|1937|SDA
Tony Scott|1944|AT
James Cameron|1954|AS
Robert Zemeckis|1952|SCFV
John Carpenter|1948|HS
Ron Howard|1954|DC
Tim Burton|1958|SFHV
Peter Jackson|1961|SAH
Christopher Nolan|1970|ASTD
Quentin Tarantino|1963|TWA
David Fincher|1962|TD
Steven Soderbergh|1963|TD
Sam Raimi|1959|HA
Guillermo del Toro|1964|SH
Denis Villeneuve|1967|ST
Wes Anderson|1969|CDV
Kathryn Bigelow|1951|AT
Sofia Coppola|1971|DR
Greta Gerwig|1983|CD
Patty Jenkins|1971|AD
Chloé Zhao|1982|DW
Jane Campion|1954|DR
Ava DuVernay|1972|D
Penny Marshall|1943|CD
Amy Heckerling|1954|C
Nancy Meyers|1949|CR
Jennifer Lee|1971|VFM
Lana & Lilly Wachowski|0|AS
Michael Bay|1965|A
Roland Emmerich|1955|SA
Wolfgang Petersen|1941|TDA
Tom Tykwer|1965|TD
Florian Henckel von Donnersmarck|1973|DT
Wim Wenders|1945|D
Werner Herzog|1942|D
Fatih Akin|1973|D
Sönke Wortmann|1959|CD
Caroline Link|1964|DF
Doris Dörrie|1955|CR
Edward Berger|1970|DT
Baran bo Odar|1978|TS
Michael Bully Herbig|1968|CF
Pete Docter|1968|VF
Brad Bird|1957|VFA
Andrew Stanton|1965|VFS
Ron Clements & John Musker|0|VFM
Don Bluth|1937|VF
Genndy Tartakovsky|1970|VFC
Phil Lord & Christopher Miller|0|VC
Hayao Miyazaki|1941|VFS
Isao Takahata|1935|VD
Mamoru Hosoda|1967|VF
Makoto Shinkai|1973|VR
Satoshi Kon|1963|VT
Katsuhiro Otomo|1954|VS
Hideaki Anno|1960|VS
Yoshiyuki Tomino|1941|VS
Paul W. S. Anderson|1965|AHS
Christophe Gans|1960|HA
Duncan Jones|1971|S
Jeff Fowler|1978|FC
Aaron Horvath & Michael Jelenic|0|VF
Jared Hess|1979|C
Simon West|1961|A
Roar Uthaug|1973|A
Mike Newell|1942|RD
Justin Kurzel|1974|DT
Rob Letterman|1970|FV
Kunihiko Yuyama|1952|VF
Jon Favreau|1966|AF
James Gunn|1966|AC
Anthony & Joe Russo|0|A
Taika Waititi|1975|CA
Jordan Peele|1979|H
Bong Joon-ho|1969|TD
Park Chan-wook|1963|T
Ang Lee|1954|DA
Zhang Yimou|1950|AD
John Woo|1946|A
Alfonso Cuarón|1961|SD
Alejandro G. Iñárritu|1963|D
Darren Aronofsky|1969|DT
Ryan Coogler|1986|AD
Rian Johnson|1973|TS
J. J. Abrams|1966|SA
Zack Snyder|1966|A
Matthew Vaughn|1971|A
Edgar Wright|1974|CA
Guy Ritchie|1968|TA
Danny Boyle|1956|DH
Sam Mendes|1965|DA
Gore Verbinski|1964|AHV
Chris Columbus|1958|FC
Barry Sonnenfeld|1953|CS
John McTiernan|1951|A
Richard Donner|1930|AF
Ivan Reitman|1946|C
John Hughes|1950|CR
Joe Dante|1946|HC
Rob Reiner|1947|CRD
Luc Besson|1959|AS
Jean-Pierre Jeunet|1953|RS
Paul Verhoeven|1938|ST
David Cronenberg|1943|HS
David Lynch|1946|T
Terry Gilliam|1940|S
Oliver Stone|1946|D
Clint Eastwood|1930|DWT
Mike Flanagan|1978|H
Matt Groening|1954|VC
Vince Gilligan|1967|TD
David Benioff & D. B. Weiss|0|SA
Shonda Rhimes|1970|DR
Damon Lindelof|1973|TS
The Duffer Brothers|0|HS
Craig Mazin|1971|D
Jonathan Nolan|1976|ST
Lauren Schmidt Hissrich|1978|S
Christian Linke|1987|V
Mike Judge|1962|CV
Seth MacFarlane|1973|CV
Trey Parker & Matt Stone|0|CV
William Goldman|1931|TW
Lawrence Kasdan|1949|AS
Aaron Sorkin|1961|D
Charlie Kaufman|1958|DC
Nora Ephron|1941|RC
Diablo Cody|1978|C
Shane Black|1961|A
Paul Schrader|1946|D
Robert Towne|1934|T
Callie Khouri|1957|D
Richard Curtis|1956|RC
Steven Zaillian|1953|D
Eric Roth|1945|D
Tony Gilroy|1956|TS
Christopher McQuarrie|1968|TA
David Koepp|1963|SA
Akiva Goldsman|1962|D
Drew Goddard|1975|HS
Christopher Markus & Stephen McFeely|0|A
Simon Kinberg|1973|A
Phoebe Waller-Bridge|1985|C
Emerald Fennell|1985|T
Taylor Sheridan|1970|WT
Tina Fey|1970|C
Larry David|1947|C
Chuck Lorre|1952|C
David Simon|1960|T
Steven Moffat|1961|ST
Russell T Davies|1963|S
Charlie Brooker|1971|S
Lisa Joy|1977|S
Jantje Friese|1977|TS
Bora Dagtekin|1978|C
Neil Druckmann|1978|HD
Amy Hennig|1964|A
Rhianna Pratchett|1976|A
Brian K. Vaughan|1976|S
Alan Moore|1953|AS
Stan Lee|1922|A
Stephen King|1947|H
Michael Crichton|1942|ST
Tom Clancy|1947|TA
George R. R. Martin|1948|S
Terry Pratchett|1948|SC
Douglas Adams|1952|SC
Anne Rice|1941|H
Suzanne Collins|1962|S
Stephenie Meyer|1973|R
Dan Brown|1964|T
John Grisham|1955|T
Andrzej Sapkowski|1948|S
Dmitry Glukhovsky|1979|SH
Cornelia Funke|1958|FS
Michael Ende|1929|FS
Walter Moers|1957|FC
Sebastian Fitzek|1971|T
Frank Schätzing|1957|TS
Andreas Eschbach|1959|S
Wolfgang Hohlbein|1953|SH
Akira Toriyama|1955|VA
Eiichiro Oda|1975|VA
Rumiko Takahashi|1957|VR
Naoko Takeuchi|1967|VR
Masashi Kishimoto|1974|VA
Hajime Isayama|1986|VS
Kentaro Miura|1966|VS
Hirohiko Araki|1960|VA
Harrison Ford|1942|AST
Arnold Schwarzenegger|1947|ASC
Sylvester Stallone|1946|AD
Tom Cruise|1962|AST
Tom Hanks|1956|DCV
Robin Williams|1951|CDFV
Eddie Murphy|1961|CAV
Jack Nicholson|1937|DTC
Al Pacino|1940|TD
Robert De Niro|1943|TD
Jeff Bridges|1949|DWS
Kurt Russell|1951|AS
Michael J. Fox|1961|CFS
Jim Carrey|1962|CF
Will Smith|1968|ASC
Keanu Reeves|1964|AS
Denzel Washington|1954|DTA
Morgan Freeman|1937|DT
Samuel L. Jackson|1948|ATS
Brad Pitt|1963|DTA
Leonardo DiCaprio|1974|DTR
Matt Damon|1970|DAT
Ben Affleck|1972|TA
George Clooney|1961|TDC
Hugh Jackman|1968|AM
Christian Bale|1974|DA
Robert Downey Jr.|1965|ADC
Chris Evans|1981|A
Chris Hemsworth|1983|AC
Chris Pratt|1979|ACV
Ryan Reynolds|1976|AC
Ryan Gosling|1980|DRM
Dwayne Johnson|1972|ACF
Vin Diesel|1967|A
Jason Statham|1967|A
Jackie Chan|1954|AC
Jet Li|1963|A
Daniel Craig|1968|AT
Pierce Brosnan|1953|AR
Sean Connery|1930|AT
Anthony Hopkins|1937|DT
Ian McKellen|1939|SD
Patrick Stewart|1940|SD
Michael Caine|1933|DT
Gary Oldman|1958|DT
Benedict Cumberbatch|1976|DA
Tom Hiddleston|1981|AD
Idris Elba|1972|AT
Cillian Murphy|1976|DT
Joaquin Phoenix|1974|D
Matthew McConaughey|1969|DRS
Mark Wahlberg|1971|AC
Adam Sandler|1966|C
Ben Stiller|1965|C
Jack Black|1969|CFV
Seth Rogen|1982|CV
Owen Wilson|1968|CV
Steve Carell|1962|CDV
Bill Murray|1950|C
Dan Aykroyd|1952|C
Danny DeVito|1944|C
Jean-Claude Van Damme|1960|A
Bob Hoskins|1942|DC
John Leguizamo|1960|CV
Mark Hamill|1951|SV
Ewan McGregor|1971|DSM
Orlando Bloom|1977|A
Viggo Mortensen|1958|DS
Elijah Wood|1981|SF
Daniel Radcliffe|1989|SF
Tom Holland|1996|A
Timothée Chalamet|1995|DRS
Pedro Pascal|1975|ADS
Henry Cavill|1983|AS
Michael Fassbender|1977|DA
Jake Gyllenhaal|1980|DT
Ben Schwartz|1981|CV
Paul Rudd|1969|CA
Kevin Hart|1979|CV
Oscar Isaac|1979|DSA
Adam Driver|1983|DS
Austin Butler|1991|D
Rami Malek|1981|DT
Mahershala Ali|1974|D
Michael B. Jordan|1987|AD
Daniel Kaluuya|1989|DH
Dev Patel|1990|D
Ke Huy Quan|1971|AC
Ken Watanabe|1959|DA
Hiroyuki Sanada|1960|AD
Chow Yun-fat|1955|A
Tony Leung|1962|DR
Donnie Yen|1963|A
Lee Byung-hun|1970|AT
Song Kang-ho|1967|D
Jean Reno|1948|AC
Omar Sy|1978|CD
Vincent Cassel|1966|T
Javier Bardem|1969|DT
Antonio Banderas|1960|ARV
Mads Mikkelsen|1965|DT
Stellan Skarsgård|1951|DS
Bill Skarsgård|1990|H
Christoph Waltz|1956|DT
Daniel Brühl|1978|D
Matthias Schweighöfer|1981|CR
Elyas M'Barek|1982|C
Moritz Bleibtreu|1971|DT
Jürgen Prochnow|1941|DS
Armin Mueller-Stahl|1930|D
Bruno Ganz|1941|D
August Diehl|1976|D
Tom Schilling|1982|D
Lars Eidinger|1976|D
Albrecht Schuch|1985|D
Louis Hofmann|1997|DT
Otto Waalkes|1948|CV
Christoph Maria Herbst|1966|C
Bastian Pastewka|1972|C
Hape Kerkeling|1964|CV
Mark Ruffalo|1967|DA
Tom Hardy|1977|AD
Bradley Cooper|1975|DCM
Woody Harrelson|1961|CD
Jeff Goldblum|1952|SC
Liam Neeson|1952|AD
Russell Crowe|1964|DA
Kevin Costner|1955|WD
Nicolas Cage|1964|AT
John Travolta|1954|TM
Richard Gere|1949|R
Sean Penn|1960|D
Ethan Hawke|1970|DR
Willem Dafoe|1955|DH
Steve Buscemi|1957|TCV
John Goodman|1952|CV
Christopher Walken|1943|T
Laurence Fishburne|1961|SD
Wesley Snipes|1962|A
Forest Whitaker|1961|D
Jamie Foxx|1967|DM
Andy Serkis|1964|SV
Jason Momoa|1979|A
Karl Urban|1972|AS
Ben Kingsley|1943|D
Jeffrey Wright|1965|D
Giancarlo Esposito|1958|T
Bryan Cranston|1956|DC
Aaron Paul|1979|D
Bob Odenkirk|1962|CD
Peter Dinklage|1969|SD
Kit Harington|1986|S
Walton Goggins|1971|WD
Kyle MacLachlan|1959|T
Andrew Garfield|1983|DA
Tobey Maguire|1975|AD
Michael Keaton|1951|CA
Kevin Bacon|1958|TH
Tim Robbins|1958|D
Ed Harris|1950|D
Tommy Lee Jones|1946|TW
Gene Hackman|1930|T
Sean Bean|1959|AS
Ralph Fiennes|1962|D
Colin Firth|1960|RD
Hugh Grant|1960|RC
Jude Law|1972|RD
Daniel Day-Lewis|1957|D
Eddie Redmayne|1982|D
Alan Rickman|1946|DT
Christopher Lee|1922|HS
Charles Martinet|1955|V
Nolan North|1970|VA
Troy Baker|1976|V
Steve Downes|1950|V
Meryl Streep|1949|DM
Sigourney Weaver|1949|SC
Jodie Foster|1962|TD
Michelle Pfeiffer|1958|RA
Julia Roberts|1967|RD
Sandra Bullock|1964|CRA
Nicole Kidman|1967|DM
Cate Blanchett|1969|DS
Kate Winslet|1975|DR
Angelina Jolie|1975|AF
Jennifer Lawrence|1990|DS
Emma Stone|1988|CDM
Scarlett Johansson|1984|ASV
Natalie Portman|1981|DS
Anne Hathaway|1982|CDM
Charlize Theron|1975|AD
Halle Berry|1966|AD
Viola Davis|1965|D
Octavia Spencer|1970|D
Lupita Nyong'o|1983|DH
Zoe Saldaña|1978|SA
Zendaya|1996|DSM
Margot Robbie|1990|DCA
Florence Pugh|1996|DA
Saoirse Ronan|1994|D
Gal Gadot|1985|A
Brie Larson|1989|DA
Milla Jovovich|1975|AS
Alicia Vikander|1988|DA
Anya Taylor-Joy|1996|HD
Bella Ramsey|2003|D
Hailee Steinfeld|1996|AV
Ella Purnell|1996|SV
Freya Allan|2001|S
Anya Chalotra|1995|S
Millie Bobby Brown|2004|S
Winona Ryder|1971|DH
Sarah Jessica Parker|1965|CR
Jennifer Aniston|1969|CR
Courteney Cox|1964|CH
Lisa Kudrow|1963|C
Drew Barrymore|1975|RCF
Whoopi Goldberg|1955|CD
Goldie Hawn|1945|C
Diane Keaton|1946|CD
Susan Sarandon|1946|D
Jamie Lee Curtis|1958|HC
Glenn Close|1947|DT
Kathleen Turner|1954|TR
Demi Moore|1962|RT
Sharon Stone|1958|T
Uma Thurman|1970|A
Gwyneth Paltrow|1972|RD
Reese Witherspoon|1976|CR
Cameron Diaz|1972|CV
Jennifer Lopez|1969|RM
Salma Hayek|1966|AD
Penélope Cruz|1974|DR
Marion Cotillard|1975|DR
Audrey Tautou|1976|R
Isabelle Huppert|1953|D
Juliette Binoche|1964|DR
Tilda Swinton|1960|DS
Helen Mirren|1945|D
Judi Dench|1934|D
Maggie Smith|1934|DF
Emma Thompson|1959|DF
Emma Watson|1990|FM
Keira Knightley|1985|RA
Olivia Colman|1974|DC
Rosamund Pike|1979|T
Carey Mulligan|1985|D
Michelle Yeoh|1962|A
Gong Li|1965|D
Zhang Ziyi|1979|AR
Rinko Kikuchi|1981|DS
Franka Potente|1974|AT
Diane Kruger|1976|DA
Nastassja Kinski|1961|D
Iris Berben|1950|DC
Veronica Ferres|1965|D
Nora Tschirner|1981|C
Karoline Herfurth|1984|C
Jella Haase|1992|C
Sandra Hüller|1978|D
Nina Hoss|1975|D
Martina Gedeck|1961|D
Heike Makatsch|1971|R
Paula Beer|1995|D
Alexandra Maria Lara|1978|D
Anke Engelke|1965|CV
Emilia Clarke|1986|SR
Jenna Ortega|2002|HC
Sydney Sweeney|1997|RH
Elisabeth Moss|1982|DH
Julia Louis-Dreyfus|1961|C
Amy Poehler|1971|CV
Kristen Bell|1980|CVM
Idina Menzel|1971|MV
Melissa McCarthy|1970|C
Awkwafina|1988|CV
Ana de Armas|1988|TA
Daisy Ridley|1992|S
Rosario Dawson|1979|A
Lena Headey|1973|S
Gillian Anderson|1968|SD
Claire Danes|1979|DR
Sarah Michelle Gellar|1977|H
Jessica Chastain|1977|D
Amy Adams|1974|DS
Rachel McAdams|1978|RC
Mila Kunis|1983|CV
Masako Nozawa|1936|V
Mayumi Tanaka|1955|V
Megumi Hayashibara|1967|V
Ashley Johnson|1983|V
Jennifer Hale|1965|V
Shinichirō Watanabe|1965|V
Mamoru Oshii|1951|V
Helmut Dietl|1944|C
Dominik Graf|1952|T
Detlev Buck|1962|C
John Milius|1944|AW
Bob Gale|1951|SC
Dan O'Bannon|1946|HS
Ed Neumeier|1957|S
Harold Ramis|1944|C
Gary Ross|1956|D
Ted Tally|1952|T
Bo Goldman|1932|D
Frank Darabont|1959|DH
Ronald D. Moore|1964|S
J. Michael Straczynski|1954|S
Gene Roddenberry|1921|S
Chris Carter|1956|SH
Joe Eszterhas|1944|T
Tom Stoppard|1937|DR
Nicholas Meyer|1945|S
Brian Helgeland|1961|T
Kevin Williamson|1965|H
Andrew Kevin Walker|1964|TH
Scott Frank|1960|T
Ursula K. Le Guin|1929|S
Isaac Asimov|1920|S
Arthur C. Clarke|1917|S
Frank Herbert|1920|S
Ray Bradbury|1920|S
Roald Dahl|1916|F
Astrid Lindgren|1907|F
Otfried Preußler|1923|F
Patrick Süskind|1949|D
Ken Follett|1949|TD
Clive Barker|1952|H
Dean Koontz|1945|H
Robert Ludlum|1927|T
Margaret Atwood|1939|DS
Gillian Flynn|1971|T
R. L. Stine|1943|HF
Andy Weir|1972|S
Ernest Cline|1972|S
Jack Kirby|1917|A
Chris Claremont|1950|A
Mike Mignola|1960|HA
Robert Kirkman|1978|HA
Loriot|1923|C
Hideo Kojima|1963|AT
Ken Levine|1966|S
Tim Schafer|1967|C
Ron Gilbert|1964|C
Jane Jensen|1963|T
Drew Karpyshyn|1971|S
Yoko Taro|1970|S
Kazushige Nojima|1964|S
Hironobu Sakaguchi|1962|S
Sam Lake|1970|T
Cory Barlog|1975|A
Dan Houser|1973|T
Mari Okada|1976|VR
Gen Urobuchi|1972|VS
";

        // Name | Rolle | m/f | Start | Spitzenjahr | Können | Bekanntheit | Jahrgang | Genre-Stärken
        const string Data2 = @"
Paul Newman|2|m|1954|1969|92|92|1925|DW
Robert Redford|2|m|1962|1976|86|92|1936|DRW
Marlon Brando|2|m|1950|1972|97|93|1924|D
Charlton Heston|2|m|1950|1959|80|86|1923|DS
Burt Reynolds|2|m|1959|1977|74|86|1936|CA
Gregory Peck|2|m|1944|1962|90|84|1916|DW
James Stewart|2|m|1935|1954|93|82|1908|DTW
Jack Lemmon|2|m|1954|1960|92|80|1925|CD
Walter Matthau|2|m|1955|1968|88|78|1920|C
Dustin Hoffman|2|m|1967|1988|95|90|1937|DC
Steve Martin|2|m|1977|1989|82|86|1945|C
Chevy Chase|2|m|1975|1983|72|82|1943|C
John Candy|2|m|1975|1989|78|78|1950|CF
John Belushi|2|m|1975|1980|80|78|1949|C
Mel Brooks|2|m|1950|1974|82|78|1926|C
Woody Allen|2|m|1965|1977|84|82|1935|C
Mel Gibson|2|m|1977|1995|80|92|1956|AD
Bruce Willis|2|m|1985|1994|78|96|1955|AT
Danny Glover|2|m|1979|1989|80|78|1946|A
Chuck Norris|2|m|1972|1986|58|84|1940|A
Steven Seagal|2|m|1988|1992|50|78|1952|A
Dolph Lundgren|2|m|1985|1987|58|74|1957|A
Carl Weathers|2|m|1973|1985|68|72|1948|A
Patrick Swayze|2|m|1979|1990|74|84|1952|RA
Tom Berenger|2|m|1976|1986|76|68|1949|DA
Charlie Sheen|2|m|1984|1988|70|80|1965|CD
Emilio Estevez|2|m|1982|1986|70|72|1962|CW
Matthew Broderick|2|m|1983|1986|76|76|1962|CV
Matt Dillon|2|m|1979|1989|76|72|1964|DT
Rob Lowe|2|m|1979|1985|70|76|1964|CD
River Phoenix|2|m|1985|1991|86|76|1970|D
Corey Feldman|2|m|1981|1987|64|66|1971|FH
John Cusack|2|m|1983|1999|80|80|1966|CR
Johnny Depp|2|m|1984|2006|84|96|1963|SAC
Val Kilmer|2|m|1984|1995|78|80|1959|AW
Christian Slater|2|m|1985|1993|72|74|1969|T
Kiefer Sutherland|2|m|1983|2003|78|82|1966|TA
Donald Sutherland|2|m|1964|1980|90|80|1935|DT
Robert Duvall|2|m|1962|1983|94|80|1931|DW
James Caan|2|m|1964|1975|82|76|1940|T
Roy Scheider|2|m|1964|1977|82|76|1932|T
Richard Dreyfuss|2|m|1967|1977|84|78|1947|CD
Peter Weller|2|m|1979|1987|76|70|1947|S
Michael Biehn|2|m|1977|1986|74|70|1956|AS
Bill Paxton|2|m|1975|1996|80|74|1955|AT
Lance Henriksen|2|m|1972|1986|76|66|1940|HS
Rutger Hauer|2|m|1969|1982|82|74|1944|ST
Robert Englund|2|m|1974|1987|70|74|1947|H
Christopher Lloyd|2|m|1975|1985|84|80|1938|CSF
Christopher Reeve|2|m|1976|1980|78|84|1952|AR
Billy Dee Williams|2|m|1959|1981|74|70|1937|SA
James Earl Jones|2|m|1964|1980|92|82|1931|VD
Alec Guinness|2|m|1946|1957|95|84|1914|DS
Peter O'Toole|2|m|1960|1963|94|82|1932|D
Richard Burton|2|m|1949|1966|92|82|1925|D
Laurence Olivier|2|m|1930|1960|96|84|1907|D
John Gielgud|2|m|1932|1981|94|74|1904|D
Peter Ustinov|2|m|1942|1978|90|76|1921|C
David Niven|2|m|1935|1960|82|74|1910|C
Roger Moore|2|m|1954|1977|72|88|1927|AC
Timothy Dalton|2|m|1968|1988|78|76|1946|A
Michael Palin|2|m|1969|1983|82|76|1943|C
John Cleese|2|m|1968|1988|86|84|1939|C
Rowan Atkinson|2|m|1979|1997|84|86|1955|CV
Hugh Laurie|2|m|1981|2008|86|82|1959|CD
Stephen Fry|2|m|1981|1997|82|76|1957|CV
Peter Sellers|2|m|1951|1964|94|82|1925|C
Max von Sydow|2|m|1949|1973|94|78|1929|DH
Klaus Kinski|2|m|1948|1982|84|76|1926|D
Klaus Maria Brandauer|2|m|1972|1985|88|72|1943|D
Götz George|2|m|1953|1991|86|76|1938|TD
Til Schweiger|2|m|1990|2007|68|82|1963|CA
Heiner Lauterbach|2|m|1977|1988|76|68|1953|CD
Uwe Ochsenknecht|2|m|1978|1988|78|68|1956|C
Jan Josef Liefers|2|m|1989|2010|78|74|1964|CT
Axel Prahl|2|m|1992|2010|80|68|1960|T
Ulrich Mühe|2|m|1983|2006|92|66|1953|D
Sebastian Koch|2|m|1986|2006|84|66|1962|D
Heino Ferch|2|m|1988|1999|76|66|1963|D
Benno Fürmann|2|m|1992|2000|74|64|1972|A
Florian David Fitz|2|m|1998|2011|76|70|1974|C
Fahri Yardım|2|m|2004|2014|76|66|1980|C
Frederick Lau|2|m|2000|2015|80|64|1989|D
David Kross|2|m|2002|2008|78|62|1990|D
Tom Wlaschiha|2|m|1995|2014|74|60|1973|S
Alexander Fehling|2|m|2006|2009|78|56|1981|D
Florian Lukas|2|m|1990|2003|78|56|1973|C
Christian Ulmen|2|m|1998|2009|74|66|1975|C
Jan Böhmermann|2|m|2009|2016|66|74|1981|C
Dieter Hallervorden|2|m|1960|1980|76|72|1935|C
Mario Adorf|2|m|1954|1979|88|76|1930|D
Terence Hill|2|m|1951|1974|70|86|1939|WC
Bud Spencer|2|m|1951|1974|68|86|1929|CA
Marcello Mastroianni|2|m|1948|1963|94|80|1924|RD
Roberto Benigni|2|m|1977|1998|84|76|1952|C
Gérard Depardieu|2|m|1967|1990|90|82|1948|D
Jean-Paul Belmondo|2|m|1957|1965|84|84|1933|AC
Alain Delon|2|m|1957|1967|82|84|1935|T
Louis de Funès|2|m|1946|1966|88|82|1914|C
Jean Dujardin|2|m|1996|2011|84|74|1972|C
Mathieu Amalric|2|m|1984|2007|86|64|1965|D
Tahar Rahim|2|m|2005|2009|86|62|1981|D
Daniel Auteuil|2|m|1975|1986|90|70|1950|D
Toshiro Mifune|2|m|1947|1961|94|78|1920|A
Takeshi Kitano|2|m|1981|1997|86|76|1947|T
Tadanobu Asano|2|m|1990|2011|80|66|1973|AT
Hidetoshi Nishijima|2|m|1992|2021|84|62|1971|D
Takeru Satoh|2|m|2006|2014|72|64|1989|A
Sonny Chiba|2|m|1960|1975|70|68|1939|A
Bruce Lee|2|m|1964|1973|74|92|1940|A
Sammo Hung|2|m|1961|1986|74|66|1952|AC
Stephen Chow|2|m|1982|2004|80|76|1962|C
Andy Lau|2|m|1981|2002|78|78|1961|TA
Leslie Cheung|2|m|1978|1993|88|70|1956|R
Simu Liu|2|m|2012|2021|70|74|1989|A
Lee Jung-jae|2|m|1994|2021|84|82|1972|T
Gong Yoo|2|m|2001|2016|80|78|1979|TR
Ma Dong-seok|2|m|2004|2022|74|76|1971|A
Choi Min-sik|2|m|1989|2003|92|70|1962|T
Hyun Bin|2|m|2003|2020|74|74|1982|R
Park Seo-joon|2|m|2011|2019|74|72|1988|R
Shah Rukh Khan|2|m|1988|1998|78|94|1965|RC
Aamir Khan|2|m|1984|2009|86|86|1965|D
Salman Khan|2|m|1988|2010|66|86|1965|A
Amitabh Bachchan|2|m|1969|1978|86|88|1942|D
Hrithik Roshan|2|m|2000|2006|74|80|1974|A
Irrfan Khan|2|m|1988|2012|92|76|1967|D
Ram Charan|2|m|2007|2022|74|76|1985|A
N. T. Rama Rao Jr.|2|m|2001|2022|76|74|1983|A
Prabhas|2|m|2002|2017|70|76|1979|A
Ricardo Darín|2|m|1969|2009|90|66|1957|T
Gael García Bernal|2|m|1989|2004|86|74|1978|D
Diego Luna|2|m|1991|2022|84|74|1979|SD
Benicio del Toro|2|m|1987|2000|90|80|1967|T
Danny Trejo|2|m|1985|2010|66|74|1944|A
Andy García|2|m|1978|1990|80|74|1956|T
Edward James Olmos|2|m|1975|1988|84|66|1947|S
Raul Julia|2|m|1971|1991|86|72|1940|C
Wagner Moura|2|m|1999|2015|84|70|1976|T
Taron Egerton|2|m|2011|2019|80|74|1989|AM
Mark Strong|2|m|1989|2010|82|68|1963|T
Jeremy Irons|2|m|1974|1990|92|80|1948|D
Pete Postlethwaite|2|m|1975|1996|90|64|1946|D
Bill Nighy|2|m|1976|2006|86|76|1949|C
Jim Broadbent|2|m|1978|2001|90|70|1949|D
Timothy Spall|2|m|1979|2014|90|66|1957|D
Ray Winstone|2|m|1976|2006|80|66|1957|T
Brendan Gleeson|2|m|1989|2008|90|72|1955|D
Colin Farrell|2|m|1996|2022|86|84|1976|TD
Liam Cunningham|2|m|1991|2014|82|66|1961|S
Barry Keoghan|2|m|2011|2023|88|74|1992|D
Paul Mescal|2|m|2020|2024|86|78|1996|DR
Jonathan Bailey|2|m|1995|2024|80|78|1988|MR
Callum Turner|2|m|2011|2024|74|64|1990|D
Jonathan Pryce|2|m|1976|2019|90|70|1947|D
Charles Dance|2|m|1974|2013|86|74|1946|S
Iain Glen|2|m|1986|2012|80|64|1961|S
Nikolaj Coster-Waldau|2|m|1993|2014|78|74|1970|S
Alexander Skarsgård|2|m|1984|2017|80|76|1976|AH
Joel Kinnaman|2|m|2002|2018|76|68|1979|S
Peter Stormare|2|m|1986|1996|80|66|1953|T
Matt Smith|2|m|2003|2013|82|78|1982|S
David Tennant|2|m|1987|2008|86|82|1971|S
Peter Capaldi|2|m|1982|2014|86|70|1958|S
Christopher Eccleston|2|m|1990|2005|84|68|1964|S
Martin Freeman|2|m|1997|2012|84|80|1971|CD
Simon Pegg|2|m|1996|2009|80|78|1970|CS
Nick Frost|2|m|1999|2007|76|70|1972|C
James McAvoy|2|m|1995|2016|88|80|1979|AT
Robert Pattinson|2|m|2004|2022|84|86|1986|RT
Travis Fimmel|2|m|2003|2014|80|66|1979|ASD
Taylor Lautner|2|m|2001|2010|56|74|1992|A
Rupert Grint|2|m|2001|2005|74|78|1988|F
Robbie Coltrane|2|m|1979|2001|82|72|1950|F
Michael Gambon|2|m|1965|2005|92|74|1940|D
Richard Harris|2|m|1959|1963|90|76|1930|D
John Hurt|2|m|1962|1980|94|74|1940|D
Ian Holm|2|m|1965|2001|92|72|1931|SD
Hugo Weaving|2|m|1981|2001|84|76|1960|S
Sam Neill|2|m|1975|1993|84|78|1947|S
Geoffrey Rush|2|m|1981|2003|94|80|1951|DC
Eric Bana|2|m|1993|2005|78|72|1968|A
Heath Ledger|2|m|1993|2008|92|88|1979|D
Guy Pearce|2|m|1986|2000|84|72|1967|T
Sam Worthington|2|m|2000|2009|68|74|1976|SA
Joel Edgerton|2|m|1995|2016|84|70|1974|D
Liam Hemsworth|2|m|2007|2014|66|76|1990|A
Paul Hogan|2|m|1973|1986|68|74|1939|C
Temuera Morrison|2|m|1973|2021|72|64|1960|S
Jeremy Renner|2|m|1995|2012|82|82|1971|A
Anthony Mackie|2|m|2002|2021|78|78|1978|A
Sebastian Stan|2|m|2003|2024|82|82|1982|AD
Don Cheadle|2|m|1985|2004|88|76|1964|AD
Paul Bettany|2|m|1997|2021|84|78|1971|AD
Josh Brolin|2|m|1985|2018|84|82|1968|AT
Dave Bautista|2|m|2009|2017|74|80|1969|AS
Terry Crews|2|m|1999|2013|70|74|1968|C
Clark Gregg|2|m|1986|2012|76|64|1962|A
Stanley Tucci|2|m|1985|2010|88|74|1960|D
Tony Shalhoub|2|m|1986|2004|86|68|1953|C
Tyler Hoechlin|2|m|1996|2016|70|64|1987|A
Chadwick Boseman|2|m|2003|2018|86|86|1976|AD
Winston Duke|2|m|2014|2019|80|68|1986|A
Simon Helberg|2|m|1999|2012|74|66|1980|C
Jim Parsons|2|m|2000|2012|80|80|1973|C
Charlie Cox|2|m|2002|2016|82|74|1982|A
Jon Bernthal|2|m|2002|2017|82|76|1976|AT
Vincent D'Onofrio|2|m|1983|2015|88|74|1959|T
Mike Colter|2|m|2002|2016|72|60|1976|A
Joe Pesci|2|m|1961|1990|86|80|1943|TC
Ray Liotta|2|m|1978|1990|82|76|1954|T
Harvey Keitel|2|m|1967|1992|88|78|1939|T
Christopher Plummer|2|m|1958|1965|92|78|1929|D
Leonard Nimoy|2|m|1951|1982|82|82|1931|S
William Shatner|2|m|1951|1982|68|84|1931|S
George Takei|2|m|1955|1986|70|70|1937|SV
LeVar Burton|2|m|1977|1990|74|66|1957|S
Brent Spiner|2|m|1978|1994|78|66|1949|S
Chris Pine|2|m|2003|2013|78|82|1980|AS
Zachary Quinto|2|m|2000|2009|78|72|1977|S
Simon Yam|2|m|1978|2005|76|58|1955|T
John Cho|2|m|1997|2009|76|66|1972|C
Anton Yelchin|2|m|2000|2009|80|64|1989|S
Benedict Wong|2|m|1993|2016|78|66|1971|A
Steven Yeun|2|m|2005|2020|86|74|1983|DH
Randall Park|2|m|2003|2019|74|64|1974|C
Andrew Lincoln|2|m|1994|2013|78|74|1973|HR
Norman Reedus|2|m|1997|2014|72|78|1969|H
Jeffrey Dean Morgan|2|m|1991|2016|76|74|1966|H
Jared Padalecki|2|m|1999|2010|66|68|1982|H
Jensen Ackles|2|m|1996|2022|72|74|1978|HA
David Duchovny|2|m|1988|1997|76|80|1960|S
Kelsey Grammer|2|m|1979|1998|82|74|1955|CV
David Hyde Pierce|2|m|1987|1998|86|66|1959|CV
Jerry Seinfeld|2|m|1981|1996|72|86|1954|C
Jason Alexander|2|m|1981|1994|84|72|1959|CV
Michael Richards|2|m|1980|1996|80|70|1949|C
Matt LeBlanc|2|m|1988|1999|68|78|1967|C
Matthew Perry|2|m|1985|1999|76|82|1969|C
David Schwimmer|2|m|1989|1998|74|78|1966|CV
Neil Patrick Harris|2|m|1988|2010|80|80|1973|CM
Jason Segel|2|m|1998|2009|76|74|1980|CM
Josh Radnor|2|m|2001|2009|68|66|1974|C
Zach Braff|2|m|1993|2005|74|70|1975|C
Donald Faison|2|m|1992|2005|74|64|1974|C
John C. McGinley|2|m|1986|2004|78|62|1959|C
Ashton Kutcher|2|m|1998|2006|64|80|1978|C
Charlie Day|2|m|2000|2014|74|70|1976|CV
Danny Pudi|2|m|2006|2012|74|60|1979|C
Donald Glover|2|m|2006|2018|84|82|1983|CM
Will Ferrell|2|m|1995|2006|78|84|1967|CV
John C. Reilly|2|m|1989|2008|88|76|1965|CV
Vince Vaughn|2|m|1991|2005|72|78|1970|C
Luke Wilson|2|m|1996|2003|72|68|1971|C
Zach Galifianakis|2|m|1996|2011|74|76|1969|C
Ed Helms|2|m|2002|2011|72|72|1974|C
Jonah Hill|2|m|2004|2013|82|78|1983|CD
Michael Cera|2|m|1999|2010|76|72|1988|C
Jesse Eisenberg|2|m|1999|2010|84|76|1983|DC
Christopher Mintz-Plasse|2|m|2007|2010|68|62|1989|C
James Franco|2|m|1997|2010|76|76|1978|DC
Channing Tatum|2|m|2004|2012|70|82|1980|CA
Zac Efron|2|m|2002|2012|70|82|1987|CM
Miles Teller|2|m|2004|2022|80|78|1987|AD
Glen Powell|2|m|2003|2024|76|84|1988|AR
Jacob Elordi|2|m|2018|2024|78|80|1997|DR
Kieran Culkin|2|m|1990|2024|86|74|1982|DC
Macaulay Culkin|2|m|1988|1991|70|86|1980|F
Haley Joel Osment|2|m|1994|1999|80|74|1988|DS
Freddie Highmore|2|m|1999|2005|80|72|1992|FD
Jeremy Strong|2|m|2008|2021|90|74|1978|D
Brian Cox|2|m|1965|2020|90|76|1946|D
Matthew Macfadyen|2|m|1998|2021|84|70|1974|D
Dan Stevens|2|m|2004|2017|78|68|1982|RS
Michael C. Hall|2|m|1999|2009|82|74|1971|T
James Gandolfini|2|m|1987|2002|94|82|1961|T
Jon Hamm|2|m|2000|2010|84|78|1971|D
Kyle Chandler|2|m|1988|2010|80|68|1965|D
Timothy Olyphant|2|m|1995|2012|78|70|1968|W
Ian McShane|2|m|1962|2006|84|72|1942|WT
Titus Welliver|2|m|1989|2016|78|60|1962|T
Dominic West|2|m|1995|2006|82|68|1969|T
Michael K. Williams|2|m|1996|2006|88|66|1966|T
Wendell Pierce|2|m|1985|2005|82|58|1963|T
Lance Reddick|2|m|1996|2014|82|66|1962|TV
Sterling K. Brown|2|m|2002|2018|88|72|1976|D
Damian Lewis|2|m|1995|2012|84|72|1971|D
Hugh Dancy|2|m|1998|2013|78|62|1975|T
Rufus Sewell|2|m|1991|2016|80|62|1967|D
Sacha Baron Cohen|2|m|1995|2006|82|82|1971|C
Ricky Gervais|2|m|1998|2005|80|80|1961|C
Dudley Moore|2|m|1961|1981|78|74|1935|C
Gene Wilder|2|m|1967|1974|88|80|1933|CF
Richard Pryor|2|m|1967|1980|84|80|1940|C
Martin Short|2|m|1979|1987|80|72|1950|CV
Rick Moranis|2|m|1976|1989|80|78|1953|CF
Eugene Levy|2|m|1973|2020|82|72|1946|C
Tim Allen|2|m|1988|1997|72|82|1953|CV
Billy Crystal|2|m|1975|1989|80|80|1948|CV
Mike Myers|2|m|1987|1999|80|84|1963|CV
Dana Carvey|2|m|1982|1992|74|70|1955|C
Chris Rock|2|m|1984|2001|74|82|1965|CV
Martin Lawrence|2|m|1987|1997|68|78|1965|C
Chris Tucker|2|m|1992|2001|66|78|1971|C
Ice Cube|2|m|1991|2014|68|76|1969|CA
Eddie Griffin|2|m|1991|2002|62|58|1968|C
Cuba Gooding Jr.|2|m|1986|1997|74|74|1968|D
Billy Bob Thornton|2|m|1986|1996|88|76|1955|DT
Edward Norton|2|m|1996|1999|92|82|1969|T
Philip Seymour Hoffman|2|m|1991|2005|97|80|1967|D
John Malkovich|2|m|1984|1999|90|80|1953|T
William H. Macy|2|m|1978|1996|86|72|1950|C
Paul Giamatti|2|m|1990|2004|90|74|1967|DC
J. K. Simmons|2|m|1994|2014|90|76|1955|DV
Gary Sinise|2|m|1978|1995|84|74|1955|D
Joe Pantoliano|2|m|1974|1999|78|64|1951|T
Tim Roth|2|m|1982|1994|88|76|1961|T
Michael Madsen|2|m|1982|1992|74|68|1957|T
Ving Rhames|2|m|1984|1996|76|72|1959|A
Michael Clarke Duncan|2|m|1995|1999|76|72|1957|D
Bruce Campbell|2|m|1978|1992|72|72|1958|HC
Ron Perlman|2|m|1975|2004|80|74|1950|SV
Doug Jones|2|m|1987|2017|80|62|1960|H
Michael Shannon|2|m|1992|2013|88|72|1974|D
Michael Peña|2|m|1996|2015|78|68|1976|C
Jason Bateman|2|m|1981|2017|78|78|1969|CT
Will Arnett|2|m|1996|2014|76|72|1970|CV
Nathan Fillion|2|m|1994|2010|76|74|1971|SCV
Alan Tudyk|2|m|1997|2016|82|70|1971|VC
Adam Baldwin|2|m|1980|2005|70|62|1962|A
Scott Bakula|2|m|1977|1991|72|68|1954|S
Richard Dean Anderson|2|m|1976|1999|70|76|1950|AS
David Hasselhoff|2|m|1975|1985|54|82|1952|A
Mr. T|2|m|1982|1984|52|78|1952|A
George Peppard|2|m|1956|1983|74|72|1928|A
Dirk Benedict|2|m|1972|1984|66|68|1945|AC
Don Johnson|2|m|1970|1986|68|80|1949|T
Tom Selleck|2|m|1969|1983|70|82|1945|TR
Larry Hagman|2|m|1951|1981|74|80|1931|D
Henry Winkler|2|m|1972|1978|80|78|1945|C
Peter Falk|2|m|1957|1976|90|80|1927|T
Telly Savalas|2|m|1961|1975|76|74|1922|T
Lee Van Cleef|2|m|1952|1967|78|68|1925|W
Charles Bronson|2|m|1951|1975|68|82|1921|AW
James Coburn|2|m|1959|1967|80|74|1928|W
Lee Marvin|2|m|1951|1967|82|74|1924|W
Michael Douglas|2|m|1966|1987|86|88|1944|TR
Kirk Douglas|2|m|1946|1960|90|84|1916|D
Jon Voight|2|m|1967|1979|86|74|1938|D
Martin Sheen|2|m|1961|1979|86|78|1940|D
Dennis Hopper|2|m|1955|1986|82|76|1936|T
Peter Fonda|2|m|1962|1969|72|68|1940|D
Mickey Rourke|2|m|1979|1987|78|76|1952|DT
Sam Elliott|2|m|1968|1998|80|74|1944|W
Kris Kristofferson|2|m|1971|1976|72|72|1936|W
Powers Boothe|2|m|1977|1993|80|62|1948|WT
Miguel Ferrer|2|m|1983|1990|76|58|1955|T
Kurtwood Smith|2|m|1980|1998|76|60|1943|C
Ronny Cox|2|m|1972|1987|76|58|1938|S
Clancy Brown|2|m|1983|1994|80|66|1959|V
Tim Curry|2|m|1968|1990|86|80|1946|HMV
Phil Hartman|2|m|1978|1995|82|68|1948|CV
Dan Castellaneta|2|m|1987|1993|86|68|1957|V
Hank Azaria|2|m|1986|1998|84|70|1964|V
Harry Shearer|2|m|1979|1993|82|64|1943|V
Billy West|2|m|1988|2000|86|62|1952|V
John DiMaggio|2|m|1993|2001|84|62|1968|V
Tom Kenny|2|m|1992|2004|86|66|1962|V
Frank Welker|2|m|1969|1986|88|62|1946|V
Peter Cullen|2|m|1968|2007|84|66|1941|V
Mel Blanc|2|m|1937|1960|96|76|1908|V
Jim Cummings|2|m|1984|1995|86|58|1952|V
Kevin Conroy|2|m|1980|2009|86|68|1955|V
Keith David|2|m|1979|1994|84|64|1956|V
Kevin Michael Richardson|2|m|1992|2005|82|54|1964|V
Koichi Yamadera|2|m|1985|1998|88|64|1961|V
Akio Otsuka|2|m|1987|1998|84|58|1959|V
Tomokazu Seki|2|m|1991|2004|82|56|1972|V
Hiroshi Kamiya|2|m|1995|2013|84|60|1975|V
Yuki Kaji|2|m|2004|2013|82|62|1985|V
Mamoru Miyano|2|m|2001|2014|84|64|1983|V
Natsuki Hanae|2|m|2010|2020|82|62|1991|V
Doug Cockle|2|m|1998|2015|78|54|1970|V
Roger Craig Smith|2|m|2005|2012|78|54|1975|V
Matthew Mercer|2|m|2002|2018|80|62|1982|V
Christopher Judge|2|m|1990|2018|80|60|1964|SV
David Hayter|2|m|1996|2008|78|58|1969|V
Christoph Maria Ohrt|2|m|1985|2000|74|58|1960|C
Oliver Kalkofe|2|m|1991|2004|66|62|1965|C
Rick Kavanian|2|m|1997|2004|74|62|1971|CV
Christian Tramitz|2|m|1984|2004|74|62|1955|CV
Oliver Welke|2|m|1995|2012|62|64|1966|C
Olli Dittrich|2|m|1989|2004|82|66|1956|C
Tobias Moretti|2|m|1985|1995|80|62|1959|DW
Devid Striesow|2|m|1999|2007|82|60|1973|D
Ronald Zehrfeld|2|m|2005|2014|78|58|1977|D
Volker Bruch|2|m|2004|2018|80|62|1980|T
Jannis Niewöhner|2|m|2003|2015|74|60|1992|A
Emilio Sakraya|2|m|2010|2022|70|60|1996|A
Felix Kammerer|2|m|2019|2022|84|60|1995|D
Franz Rogowski|2|m|2011|2020|84|60|1986|D
Mike Vogel|2|m|2001|2008|66|50|1979|A
Josh Hutcherson|2|m|2002|2013|74|76|1992|AS
Sam Claflin|2|m|2010|2014|74|72|1986|R
Nicholas Hoult|2|m|1996|2024|82|78|1989|AD
Asa Butterfield|2|m|2006|2019|76|70|1997|SF
Noah Centineo|2|m|2009|2018|64|68|1996|R
Finn Wolfhard|2|m|2014|2019|74|74|2002|HS
Gaten Matarazzo|2|m|2011|2019|74|68|2002|C
Noah Schnapp|2|m|2015|2019|72|68|2004|S
David Harbour|2|m|1999|2019|78|76|1975|AC
Joe Keery|2|m|2015|2022|76|74|1992|C
Joseph Quinn|2|m|2011|2024|78|74|1994|A
Jacob Tremblay|2|m|2013|2017|80|66|2006|F
Dacre Montgomery|2|m|2015|2017|72|64|1994|H
Mason Thames|2|m|2020|2025|74|66|2007|HF
Damson Idris|2|m|2015|2025|78|66|1991|D
David Corenswet|2|m|2011|2025|74|78|1993|A
Kelvin Harrison Jr.|2|m|2012|2021|82|60|1994|D
LaKeith Stanfield|2|m|2008|2021|86|70|1991|CD
Anthony Ramos|2|m|2015|2021|76|66|1991|M
Lin-Manuel Miranda|2|m|2002|2016|78|76|1980|MV
Leslie Odom Jr.|2|m|2003|2020|82|66|1981|M
Ben Platt|2|m|2002|2017|72|64|1993|M
Josh Gad|2|m|2004|2013|76|74|1981|MV
Jonathan Groff|2|m|2005|2019|80|70|1985|MV
Dick Van Dyke|2|m|1959|1964|84|80|1925|M
Gene Kelly|2|m|1942|1952|88|78|1912|M
Fred Astaire|2|m|1933|1945|86|78|1899|M
David Bowie|2|m|1967|1986|78|90|1947|MS
Sting|2|m|1979|1984|66|78|1951|S
Elvis Presley|2|m|1956|1964|60|96|1935|M
Justin Timberlake|2|m|1993|2010|70|82|1981|CM
Harry Styles|2|m|2017|2022|62|82|1994|R
Eminem|2|m|2001|2002|66|84|1972|D
Snoop Dogg|2|m|1998|2004|60|80|1971|C
Hulk Hogan|2|m|1982|1991|42|80|1953|A
John Cena|2|m|2006|2022|66|84|1977|AC
Shaquille O'Neal|2|m|1994|1996|42|76|1972|C
Michael Jordan|2|m|1996|1996|50|94|1963|F
LeBron James|2|m|2015|2021|50|88|1984|F
Audrey Hepburn|2|f|1951|1961|90|92|1929|RD
Elizabeth Taylor|2|f|1942|1963|88|92|1932|DR
Katharine Hepburn|2|f|1932|1968|97|84|1907|DC
Ingrid Bergman|2|f|1935|1944|94|82|1915|DR
Bette Davis|2|f|1931|1950|96|80|1908|D
Sophia Loren|2|f|1950|1961|88|86|1934|RD
Brigitte Bardot|2|f|1952|1960|66|84|1934|R
Shirley MacLaine|2|f|1955|1983|88|78|1934|CD
Jane Fonda|2|f|1960|1978|88|86|1937|D
Faye Dunaway|2|f|1967|1976|86|78|1941|T
Barbra Streisand|2|f|1968|1976|84|90|1942|MC
Liza Minnelli|2|f|1967|1972|86|80|1946|M
Julie Andrews|2|f|1954|1965|88|86|1935|MFV
Sally Field|2|f|1965|1984|88|78|1946|DC
Sissy Spacek|2|f|1970|1980|90|72|1949|DH
Jessica Lange|2|f|1976|1982|90|76|1949|DH
Mia Farrow|2|f|1963|1968|84|74|1945|HD
Carrie Fisher|2|f|1975|1983|78|86|1956|SC
Linda Hamilton|2|f|1979|1991|76|78|1956|SA
Karen Allen|2|f|1978|1981|76|68|1951|A
Geena Davis|2|f|1982|1991|80|80|1956|CA
Kim Basinger|2|f|1976|1989|74|82|1953|TR
Melanie Griffith|2|f|1973|1988|74|72|1957|CR
Meg Ryan|2|f|1981|1993|80|86|1961|RC
Debra Winger|2|f|1976|1983|86|70|1955|D
Bette Midler|2|f|1965|1988|82|80|1945|CM
Cher|2|f|1965|1987|80|88|1946|MC
Madonna|2|f|1985|1996|58|92|1958|M
Whitney Houston|2|f|1992|1992|62|88|1963|MR
Molly Ringwald|2|f|1979|1986|74|76|1968|CR
Ally Sheedy|2|f|1981|1986|72|66|1962|C
Jennifer Grey|2|f|1979|1987|72|68|1960|R
Jennifer Connelly|2|f|1984|2001|86|76|1970|DS
Helen Hunt|2|f|1973|1997|84|76|1963|DC
Holly Hunter|2|f|1981|1993|90|72|1958|DV
Kathy Bates|2|f|1971|1990|92|76|1948|DH
Frances McDormand|2|f|1984|1996|97|78|1957|DT
Anjelica Huston|2|f|1969|1991|88|76|1951|C
Rene Russo|2|f|1989|1999|76|74|1954|A
Annette Bening|2|f|1986|1999|90|74|1958|D
Andie MacDowell|2|f|1984|1994|72|76|1958|R
Bridget Fonda|2|f|1982|1992|76|70|1964|T
Marisa Tomei|2|f|1984|1992|86|74|1964|CD
Mary Elizabeth Mastrantonio|2|f|1983|1989|82|64|1958|D
Mary Steenburgen|2|f|1978|1990|82|66|1953|C
Lea Thompson|2|f|1983|1985|72|70|1961|CS
Phoebe Cates|2|f|1982|1984|66|70|1963|C
Kelly McGillis|2|f|1983|1986|74|68|1957|R
Rebecca De Mornay|2|f|1981|1992|74|66|1959|T
Brooke Shields|2|f|1978|1981|60|76|1965|R
Jamie Pressly|2|f|1996|2006|70|60|1977|C
Laura Dern|2|f|1973|2017|90|78|1967|DS
Julianne Moore|2|f|1984|2002|95|82|1960|D
Naomi Watts|2|f|1986|2003|88|80|1968|HD
Toni Collette|2|f|1990|2018|94|76|1972|DH
Rachel Weisz|2|f|1992|2005|90|80|1970|DA
Helena Bonham Carter|2|f|1983|2007|88|82|1966|SD
Kristin Scott Thomas|2|f|1984|1996|90|72|1960|D
Emily Watson|2|f|1996|1998|92|64|1967|D
Samantha Morton|2|f|1991|2002|90|62|1977|D
Miranda Richardson|2|f|1980|1992|88|62|1958|D
Imelda Staunton|2|f|1986|2007|90|70|1956|D
Fiona Shaw|2|f|1984|2018|86|64|1958|T
Emily Blunt|2|f|2003|2018|88|86|1983|ADM
Emily Mortimer|2|f|1995|2010|80|64|1971|D
Hayley Atwell|2|f|2005|2014|80|72|1982|A
Gemma Arterton|2|f|2007|2010|74|70|1986|A
Felicity Jones|2|f|1996|2016|84|72|1983|DS
Lily James|2|f|2010|2015|76|76|1989|RM
Lily Collins|2|f|2009|2020|74|78|1989|RC
Kate Beckinsale|2|f|1991|2003|74|78|1973|A
Rebecca Ferguson|2|f|2004|2018|84|78|1983|AS
Eva Green|2|f|2003|2006|82|76|1980|TS
Léa Seydoux|2|f|2006|2015|86|74|1985|DT
Mélanie Laurent|2|f|1999|2009|82|66|1983|D
Sophie Marceau|2|f|1980|1999|80|78|1966|RD
Catherine Deneuve|2|f|1957|1967|90|82|1943|D
Isabelle Adjani|2|f|1970|1981|92|72|1955|D
Emmanuelle Béart|2|f|1983|1991|82|66|1963|D
Eva Mendes|2|f|1998|2007|68|76|1974|T
Monica Bellucci|2|f|1990|2003|76|80|1964|T
Noomi Rapace|2|f|1996|2012|84|72|1979|T
Ingrid Bolsø Berdal|2|f|2005|2016|74|52|1980|H
Renate Reinsve|2|f|2011|2021|88|60|1987|D
Hanna Schygulla|2|f|1968|1980|90|64|1943|D
Romy Schneider|2|f|1953|1972|94|82|1938|RD
Marlene Dietrich|2|f|1923|1932|88|82|1901|D
Senta Berger|2|f|1955|1970|82|68|1941|D
Hannelore Elsner|2|f|1959|2000|86|64|1942|T
Katja Riemann|2|f|1986|1997|84|70|1963|CR
Maria Furtwängler|2|f|1974|2005|74|68|1966|T
Jasmin Tabatabai|2|f|1992|1997|76|60|1967|D
Christiane Paul|2|f|1992|2000|80|62|1974|D
Hannah Herzsprung|2|f|1997|2007|84|62|1981|D
Jessica Schwarz|2|f|2000|2008|78|64|1977|D
Anna Maria Mühe|2|f|2002|2012|80|60|1985|D
Lavinia Wilson|2|f|1990|2010|80|54|1980|D
Sibel Kekilli|2|f|2004|2012|80|64|1980|D
Emilia Schüle|2|f|2005|2014|74|62|1992|R
Liv Lisa Fries|2|f|2006|2018|84|62|1990|TD
Luna Wedler|2|f|2015|2022|82|58|1999|D
Lena Urzendowsky|2|f|2014|2022|82|54|2000|D
Jasna Fritzi Bauer|2|f|2011|2015|78|54|1989|C
Alina Levshin|2|f|2006|2012|82|52|1984|D
Palina Rojinski|2|f|2009|2014|66|64|1985|C
Annette Frier|2|f|1997|2010|76|64|1974|C
Hella von Sinnen|2|f|1988|1990|66|64|1959|C
Kirsten Dunst|2|f|1988|2002|86|80|1982|DR
Christina Ricci|2|f|1990|1998|80|74|1980|HC
Claire Forlani|2|f|1992|1998|70|58|1971|R
Neve Campbell|2|f|1992|1997|74|74|1973|H
Jennifer Love Hewitt|2|f|1989|1998|64|74|1979|H
Alyson Hannigan|2|f|1986|2008|76|74|1974|CH
Eliza Dushku|2|f|1992|2001|68|66|1980|A
Sarah Polley|2|f|1985|2004|82|58|1979|D
Chloë Sevigny|2|f|1995|2000|84|64|1974|D
Maggie Gyllenhaal|2|f|1992|2008|86|72|1977|D
Kate Hudson|2|f|1996|2003|74|78|1979|RC
Katherine Heigl|2|f|1992|2007|66|76|1978|RC
Ellen Pompeo|2|f|1995|2008|74|74|1969|D
Sandra Oh|2|f|1989|2018|88|74|1971|TD
Kerry Washington|2|f|1994|2013|80|76|1977|T
Eva Longoria|2|f|1999|2005|68|76|1975|C
Teri Hatcher|2|f|1985|2005|68|72|1964|C
Felicity Huffman|2|f|1978|2005|78|60|1962|C
Marcia Cross|2|f|1984|2005|74|64|1962|C
Kristin Davis|2|f|1987|2002|70|66|1965|C
Kim Cattrall|2|f|1975|2001|74|72|1956|C
Cynthia Nixon|2|f|1980|2002|84|66|1966|D
Calista Flockhart|2|f|1989|1999|74|70|1964|C
Lucy Liu|2|f|1991|2003|74|78|1968|A
Lauren Graham|2|f|1996|2003|80|70|1967|C
Alexis Bledel|2|f|2000|2005|72|68|1981|C
Lucy Lawless|2|f|1989|1998|72|74|1968|A
Pamela Anderson|2|f|1989|1996|48|84|1967|C
Carmen Electra|2|f|1996|2003|44|70|1972|C
Alyssa Milano|2|f|1982|2001|64|76|1972|S
Shannen Doherty|2|f|1981|1993|68|72|1971|D
Jennie Garth|2|f|1987|1994|64|66|1972|R
Tori Spelling|2|f|1981|1995|52|64|1973|C
Christina Applegate|2|f|1981|2004|78|74|1971|C
Katey Sagal|2|f|1973|1990|80|66|1954|CV
Fran Drescher|2|f|1977|1996|74|72|1957|CV
Roseanne Barr|2|f|1985|1990|72|70|1952|C
Candice Bergen|2|f|1966|1992|78|70|1946|C
Heather Locklear|2|f|1980|1995|64|70|1961|D
Joan Collins|2|f|1951|1985|72|78|1933|D
Linda Evans|2|f|1960|1984|68|68|1942|D
Victoria Principal|2|f|1972|1983|64|66|1950|D
Farrah Fawcett|2|f|1969|1977|66|78|1947|A
Jaclyn Smith|2|f|1969|1978|66|70|1945|A
Lynda Carter|2|f|1974|1978|66|74|1951|A
Angela Lansbury|2|f|1944|1986|92|78|1925|TV
Betty White|2|f|1949|1988|84|78|1922|C
Bea Arthur|2|f|1964|1987|86|66|1922|C
Taraji P. Henson|2|f|1996|2016|86|74|1970|D
Regina King|2|f|1985|2019|90|72|1971|D
Angela Bassett|2|f|1985|1993|90|78|1958|DA
Queen Latifah|2|f|1991|2002|76|78|1970|CM
Kerry Condon|2|f|1999|2022|84|60|1983|D
Thandiwe Newton|2|f|1991|2016|84|72|1972|SD
Naomie Harris|2|f|1987|2016|84|70|1976|TD
Letitia Wright|2|f|2011|2018|80|74|1993|A
Danai Gurira|2|f|2007|2018|82|74|1978|A
Tessa Thompson|2|f|2002|2017|82|76|1983|A
Teyonah Parris|2|f|2009|2021|76|62|1987|A
Quinta Brunson|2|f|2014|2022|80|70|1989|C
Ayo Edebiri|2|f|2019|2023|84|72|1995|C
Issa Rae|2|f|2011|2018|78|70|1985|C
Janelle Monáe|2|f|2016|2022|80|72|1985|D
Cynthia Erivo|2|f|2015|2024|88|76|1987|M
Ariana Grande|2|f|2008|2024|76|90|1993|M
Lady Gaga|2|f|2011|2018|80|92|1986|MD
Beyoncé|2|f|2001|2006|64|94|1981|M
Rihanna|2|f|2012|2018|56|90|1988|C
Taylor Swift|2|f|2009|2023|52|96|1989|MV
Selena Gomez|2|f|2002|2021|72|86|1992|CV
Miley Cyrus|2|f|2003|2009|62|84|1992|M
Hilary Duff|2|f|1997|2004|62|76|1987|CF
Lindsay Lohan|2|f|1998|2004|68|78|1986|C
Vanessa Hudgens|2|f|2003|2008|66|74|1988|M
Anna Kendrick|2|f|2003|2012|80|78|1985|CMV
Rebel Wilson|2|f|2003|2012|72|72|1980|C
Elizabeth Banks|2|f|1998|2012|78|76|1974|C
Leslie Mann|2|f|1996|2009|76|66|1972|C
Isla Fisher|2|f|1993|2009|74|68|1976|C
Mindy Kaling|2|f|2004|2013|74|72|1979|CV
Ellie Kemper|2|f|2006|2015|76|66|1980|C
Jenna Fischer|2|f|1998|2009|76|70|1974|C
Aubrey Plaza|2|f|2006|2022|82|76|1984|C
Rashida Jones|2|f|1997|2010|76|68|1976|C
Kristen Wiig|2|f|2003|2011|84|78|1973|CV
Maya Rudolph|2|f|1996|2018|82|74|1972|CV
Kate McKinnon|2|f|2007|2016|80|72|1984|C
Tiffany Haddish|2|f|2005|2017|70|70|1979|C
Ali Wong|2|f|2011|2023|80|66|1982|C
Alison Brie|2|f|2004|2017|78|70|1982|C
Gillian Jacobs|2|f|2005|2016|76|62|1982|C
Yvonne Strahovski|2|f|2003|2018|78|64|1982|D
Kaley Cuoco|2|f|1992|2013|74|78|1985|C
Melissa Rauch|2|f|2005|2014|72|58|1980|C
Mayim Bialik|2|f|1987|1992|74|66|1975|C
Cobie Smulders|2|f|2002|2012|74|70|1982|CA
Evangeline Lilly|2|f|2002|2015|72|74|1979|A
Karen Gillan|2|f|2006|2017|78|74|1987|AC
Pom Klementieff|2|f|2007|2017|74|66|1986|A
Elizabeth Olsen|2|f|2011|2021|88|80|1989|AD
Kat Dennings|2|f|2000|2012|72|72|1986|C
Rebecca Hall|2|f|2006|2017|84|66|1982|D
Kathryn Hahn|2|f|1999|2021|86|70|1973|C
Tatiana Maslany|2|f|1997|2014|90|66|1985|S
Krysten Ritter|2|f|2001|2016|76|66|1981|T
Élodie Yung|2|f|2002|2016|72|56|1981|A
Iman Vellani|2|f|2022|2023|74|58|2002|A
Xochitl Gomez|2|f|2018|2022|72|56|2006|A
Gemma Chan|2|f|2006|2018|76|68|1982|S
Constance Wu|2|f|2006|2018|78|66|1982|CR
Sandra Ng|2|f|1985|2002|78|60|1965|C
Maggie Cheung|2|f|1984|2000|92|74|1964|RD
Brigitte Lin|2|f|1973|1992|80|66|1954|A
Anita Mui|2|f|1983|1993|82|70|1963|A
Fan Bingbing|2|f|1996|2010|72|76|1981|D
Zhou Xun|2|f|1991|2006|86|64|1974|D
Tang Wei|2|f|2004|2022|86|66|1979|R
Bae Doona|2|f|1998|2015|84|68|1979|S
Kim Tae-ri|2|f|2014|2018|86|66|1990|D
Jun Ji-hyun|2|f|1997|2014|76|76|1981|RC
Son Ye-jin|2|f|2000|2020|80|72|1982|R
Jung Ho-yeon|2|f|2021|2021|72|76|1994|T
Youn Yuh-jung|2|f|1966|2020|92|64|1947|D
Meiko Kaji|2|f|1965|1973|78|62|1947|A
Setsuko Hara|2|f|1935|1953|94|60|1920|D
Kirin Kiki|2|f|1964|2015|92|58|1943|D
Haruka Ayase|2|f|2000|2013|74|62|1985|R
Satomi Ishihara|2|f|2003|2016|72|62|1986|C
Masami Nagasawa|2|f|2000|2016|76|62|1987|R
Aishwarya Rai Bachchan|2|f|1997|2004|74|86|1973|R
Kajol|2|f|1992|1998|80|80|1974|R
Deepika Padukone|2|f|2006|2018|76|84|1986|RA
Priyanka Chopra Jonas|2|f|2002|2015|74|84|1982|AT
Alia Bhatt|2|f|2012|2022|82|78|1993|D
Tabu|2|f|1985|2012|88|68|1971|D
Sofía Vergara|2|f|1995|2013|74|82|1972|C
America Ferrera|2|f|2002|2023|80|74|1984|CV
Michelle Rodriguez|2|f|2000|2009|70|78|1978|A
Jessica Alba|2|f|1994|2005|62|82|1981|A
Zoë Kravitz|2|f|2007|2022|78|76|1988|TA
Megan Fox|2|f|2001|2009|54|82|1986|A
Blake Lively|2|f|2005|2012|72|80|1987|R
Leighton Meester|2|f|1999|2009|72|68|1986|R
Kristen Stewart|2|f|1999|2010|82|86|1990|RD
Nikki Reed|2|f|2003|2009|68|60|1988|R
Ashley Greene|2|f|2005|2010|60|62|1987|R
Dakota Fanning|2|f|2000|2005|82|76|1994|DF
Elle Fanning|2|f|2001|2020|84|74|1998|DS
Dakota Johnson|2|f|1999|2015|74|78|1989|R
Shailene Woodley|2|f|1999|2014|80|74|1991|DR
Chloë Grace Moretz|2|f|2004|2010|76|76|1997|AH
Abigail Breslin|2|f|2002|2006|78|68|1996|F
Lucy Boynton|2|f|2006|2018|76|62|1994|D
Maisie Williams|2|f|2011|2015|78|74|1997|S
Sophie Turner|2|f|2011|2016|72|76|1996|S
Gwendoline Christie|2|f|2006|2015|78|70|1978|S
Natalie Dormer|2|f|2005|2014|78|72|1982|S
Carice van Houten|2|f|1999|2012|82|64|1976|S
Nathalie Emmanuel|2|f|2006|2015|70|68|1989|A
Rose Leslie|2|f|2008|2012|76|66|1987|S
Emma D'Arcy|2|f|2015|2022|84|68|1992|S
Milly Alcock|2|f|2014|2025|80|72|2000|SA
Olivia Cooke|2|f|2012|2022|82|70|1993|S
Phoebe Dynevor|2|f|2009|2020|72|70|1995|R
Nicola Coughlan|2|f|2004|2024|80|72|1987|RC
Simone Ashley|2|f|2016|2022|72|68|1995|R
Jodie Comer|2|f|2008|2019|92|74|1993|T
Jodie Whittaker|2|f|2006|2018|80|68|1982|S
Billie Piper|2|f|1998|2006|80|70|1982|S
Catherine Tate|2|f|1998|2008|80|66|1969|C
Jennifer Saunders|2|f|1981|1995|82|68|1958|CV
Joanna Lumley|2|f|1969|1994|80|70|1946|C
Vanessa Redgrave|2|f|1958|1977|95|74|1937|D
Claire Foy|2|f|2008|2016|88|72|1984|D
Vanessa Kirby|2|f|2010|2018|84|74|1988|DA
Elizabeth Debicki|2|f|2011|2022|86|72|1990|D
Emma Corrin|2|f|2019|2020|82|66|1995|D
Emma Mackey|2|f|2019|2019|78|68|1996|C
Jessie Buckley|2|f|2008|2021|92|66|1989|DM
Ruth Negga|2|f|2004|2016|86|60|1981|D
Andrea Riseborough|2|f|2005|2022|90|60|1981|D
Naomi Ackie|2|f|2015|2022|82|60|1992|D
Daisy Edgar-Jones|2|f|2016|2020|80|72|1998|RA
Mia Goth|2|f|2013|2022|88|72|1993|H
Maika Monroe|2|f|2012|2014|76|62|1993|H
Samara Weaving|2|f|2008|2019|76|64|1992|H
Jamie Clayton|2|f|2010|2022|72|52|1978|S
Hunter Schafer|2|f|2019|2024|78|68|1998|HD
Rachel Zegler|2|f|2021|2021|78|70|2001|M
Auli'i Cravalho|2|f|2016|2016|78|66|2000|VM
Maya Hawke|2|f|2017|2022|78|70|1998|CS
Sadie Sink|2|f|2011|2022|82|74|2002|HD
Natalia Dyer|2|f|2009|2019|74|66|1995|S
McKenna Grace|2|f|2013|2017|80|66|2006|HF
Thomasin McKenzie|2|f|2012|2021|84|62|2000|HD
Isabela Merced|2|f|2012|2025|78|66|2001|AF
Kaitlyn Dever|2|f|2009|2025|86|68|1996|D
Rachel Brosnahan|2|f|2009|2025|84|74|1990|CA
Mikey Madison|2|f|2013|2024|86|74|1999|D
Margaret Qualley|2|f|2013|2024|84|74|1994|DH
Cailee Spaeny|2|f|2016|2024|82|66|1998|SD
Mia Wasikowska|2|f|2004|2010|80|68|1989|S
Rose Byrne|2|f|1994|2015|82|74|1979|CH
Isla Johnston|2|f|2020|2025|76|50|2007|D
Rooney Mara|2|f|2005|2011|88|74|1985|DT
Kate Mara|2|f|1997|2015|76|66|1983|D
Anna Paquin|2|f|1993|2008|82|70|1982|AH
Famke Janssen|2|f|1992|2003|74|72|1964|A
Rebecca Romijn|2|f|1998|2003|66|72|1972|A
Olivia Wilde|2|f|2003|2010|72|74|1984|S
Olivia Munn|2|f|2004|2016|64|70|1980|A
Summer Glau|2|f|2002|2005|68|60|1981|S
Morena Baccarin|2|f|2001|2016|74|70|1979|S
Tricia Helfer|2|f|2002|2006|70|60|1974|S
Katee Sackhoff|2|f|1997|2020|76|66|1980|SV
Mary McDonnell|2|f|1980|1990|86|62|1952|SD
Kate Mulgrew|2|f|1975|1998|82|66|1955|S
Marina Sirtis|2|f|1977|1992|72|60|1955|S
Nichelle Nichols|2|f|1959|1967|76|66|1932|S
Jeri Ryan|2|f|1991|1999|72|68|1968|S
Amanda Tapping|2|f|1993|2003|74|58|1965|S
Claudia Black|2|f|1994|2009|78|58|1972|SV
Virginia Madsen|2|f|1983|1992|78|64|1961|H
Heather Langenkamp|2|f|1983|1987|64|60|1964|H
Adrienne Barbeau|2|f|1972|1981|72|60|1945|H
Dee Wallace|2|f|1974|1982|74|58|1948|H
Vera Farmiga|2|f|1998|2013|88|72|1973|H
Lin Shaye|2|f|1975|2013|78|56|1943|H
Taissa Farmiga|2|f|2011|2018|78|62|1994|H
Lupe Ontiveros|2|f|1976|2002|80|50|1942|D
Tara Strong|2|f|1987|2004|86|62|1973|V
Nancy Cartwright|2|f|1981|1992|84|66|1957|V
Yeardley Smith|2|f|1985|1994|80|62|1964|V
Julie Kavner|2|f|1974|1992|84|64|1950|V
June Foray|2|f|1943|1965|88|56|1917|V
Grey DeLisle|2|f|1996|2010|82|52|1973|V
Cree Summer|2|f|1983|1996|80|54|1969|V
Laura Bailey|2|f|1999|2018|82|60|1981|V
Kath Soucie|2|f|1986|1997|78|48|1953|V
Mary Kay Bergman|2|f|1989|1998|80|48|1961|V
Maaya Sakamoto|2|f|1992|2004|84|58|1980|V
Romi Park|2|f|1998|2004|84|56|1972|V
Kana Hanazawa|2|f|2003|2013|82|60|1989|V
Aoi Yuki|2|f|2003|2014|82|56|1992|V
Miyuki Sawashiro|2|f|1999|2012|84|54|1985|V
Kotono Mitsuishi|2|f|1989|1994|82|58|1967|V
Megumi Ogata|2|f|1992|1996|84|58|1965|V
Melissanthi Mahut|2|f|2012|2018|76|50|1985|V
Erika Ishii|2|f|2015|2025|78|50|1987|V
Eliza Schneider|2|f|1994|2003|76|46|1978|V
Tress MacNeille|2|f|1980|1995|86|56|1951|V
Ellen DeGeneres|2|f|1986|2003|70|82|1958|CV
Oprah Winfrey|2|f|1985|1998|80|92|1954|D
Stanley Kubrick|0|m|1953|1968|99|90|1928|DHS
Alfred Hitchcock|0|m|1925|1960|97|90|1899|T
Billy Wilder|0|m|1942|1960|95|80|1906|CD
Sidney Lumet|0|m|1957|1975|93|76|1924|TD
Sergio Leone|0|m|1961|1968|94|80|1929|W
Sam Peckinpah|0|m|1961|1969|84|68|1925|W
Akira Kurosawa|0|m|1943|1954|98|84|1910|DA
Ingmar Bergman|0|m|1946|1957|97|74|1918|D
Federico Fellini|0|m|1950|1963|96|76|1920|D
François Truffaut|0|m|1959|1973|92|70|1932|RD
Brian De Palma|0|m|1968|1987|84|78|1940|TH
George Miller|0|m|1979|2015|90|82|1945|AF
Peter Weir|0|m|1974|1998|90|76|1944|D
Terrence Malick|0|m|1973|1998|90|70|1943|D
Milos Forman|0|m|1964|1984|93|76|1932|D
Barry Levinson|0|m|1982|1988|82|72|1942|D
Richard Linklater|0|m|1990|2014|88|74|1960|RC
Joel Schumacher|0|m|1981|1995|68|72|1939|AT
John Landis|0|m|1977|1983|78|74|1950|CH
Wes Craven|0|m|1972|1996|80|78|1939|H
George A. Romero|0|m|1968|1978|82|72|1940|H
Tobe Hooper|0|m|1974|1982|74|66|1943|H
Dario Argento|0|m|1970|1977|80|66|1940|H
James Wan|0|m|2004|2018|84|82|1977|HA
Ari Aster|0|m|2018|2019|86|70|1986|H
Robert Eggers|0|m|2015|2024|88|72|1983|H
Eli Roth|0|m|2002|2006|64|64|1972|H
Zach Cregger|0|m|2009|2025|84|68|1981|HC
John Krasinski|0|m|2009|2018|80|76|1979|HF
M. Night Shyamalan|0|m|1992|1999|78|84|1970|TH
Hideo Nakata|0|m|1996|1998|80|58|1961|H
Takashi Miike|0|m|1991|1999|82|62|1960|H
Sidney J. Furie|0|m|1959|1986|60|46|1933|A
Renny Harlin|0|m|1986|1993|68|66|1959|A
Jan de Bont|0|m|1994|1996|68|66|1943|A
Martin Campbell|0|m|1973|2006|82|74|1943|A
Paul Greengrass|0|m|1989|2007|88|74|1955|T
Doug Liman|0|m|1994|2002|80|70|1965|AS
Justin Lin|0|m|2002|2011|74|74|1971|A
F. Gary Gray|0|m|1995|2017|76|68|1969|A
Antoine Fuqua|0|m|1998|2001|80|72|1965|TA
Chad Stahelski|0|m|2014|2023|86|74|1968|A
David Leitch|0|m|2014|2018|78|70|1975|A
Joseph Kosinski|0|m|2010|2022|84|76|1974|AS
Francis Lawrence|0|m|2005|2013|76|70|1971|S
Gareth Edwards|0|m|2010|2016|80|70|1975|S
Colin Trevorrow|0|m|2012|2015|68|66|1976|S
Neill Blomkamp|0|m|2005|2009|78|68|1979|S
Alex Proyas|0|m|1994|1998|76|62|1963|S
Kenneth Branagh|0|m|1989|2011|80|74|1960|DA
Joe Johnston|0|m|1989|2011|74|66|1950|AF
Shawn Levy|0|m|1997|2024|76|74|1968|CA
Destin Daniel Cretton|0|m|2012|2021|80|66|1978|A
Peyton Reed|0|m|2000|2015|74|62|1964|CA
Scott Derrickson|0|m|2000|2016|78|66|1966|HA
Jon Watts|0|m|2014|2021|80|72|1981|A
Cate Shortland|0|f|2004|2021|78|56|1968|DA
Nia DaCosta|0|f|2018|2021|76|58|1989|HA
Anna Boden & Ryan Fleck|0|f|2006|2019|78|60|0|DA
Matt Reeves|0|m|1996|2022|86|74|1966|AS
Todd Phillips|0|m|2000|2019|80|80|1970|CD
Andy Muschietti|0|m|2013|2017|80|72|1973|H
Adam McKay|0|m|2004|2015|82|74|1968|CD
Judd Apatow|0|m|2005|2007|76|74|1967|C
Bobby Farrelly & Peter Farrelly|0|m|1994|1998|72|72|0|C
Jay Roach|0|m|1997|2000|72|64|1957|C
Harold Becker|0|m|1972|1989|72|44|1928|T
Dennis Dugan|0|m|1990|1999|52|52|1946|C
Tom Shadyac|0|m|1994|1997|66|62|1958|C
Paul Feig|0|m|2006|2011|74|66|1962|C
Jason Reitman|0|m|2005|2009|82|66|1977|CD
Alexander Payne|0|m|1996|2004|88|68|1961|CD
Garry Marshall|0|m|1982|1990|70|68|1934|R
Rob Marshall|0|m|2002|2002|78|68|1960|M
Baz Luhrmann|0|m|1992|2001|84|78|1962|MR
Damien Chazelle|0|m|2009|2016|90|78|1985|M
Jon M. Chu|0|m|2008|2024|80|74|1979|MR
Tom Hooper|0|m|2004|2010|80|66|1972|DM
Bill Condon|0|m|1987|2006|78|62|1955|M
Robert Altman|0|m|1957|1975|91|72|1925|D
Hal Ashby|0|m|1970|1979|88|60|1929|D
Alan J. Pakula|0|m|1969|1976|86|62|1928|T
Alan Parker|0|m|1976|1988|85|66|1944|DM
Roman Coppola|0|m|2001|2012|68|44|1965|C
Adrian Lyne|0|m|1980|1987|76|66|1941|R
Paul Thomas Anderson|0|m|1996|2007|96|80|1970|D
Joel & Ethan Coen|0|m|1984|2007|95|84|0|TCW
David O. Russell|0|m|1994|2012|82|68|1958|D
Spike Lee|0|m|1986|1989|88|80|1957|D
Gus Van Sant|0|m|1985|1997|84|66|1952|D
Spike Jonze|0|m|1999|2013|88|70|1969|DR
Michel Gondry|0|m|2001|2004|84|62|1963|R
Richard Kelly|0|m|2001|2001|74|52|1975|S
Barry Jenkins|0|m|2008|2016|90|68|1979|D
Steve McQueen (Regie)|0|m|2008|2013|91|70|1969|D
Yorgos Lanthimos|0|m|2005|2023|89|72|1973|D
Lars von Trier|0|m|1984|2003|86|70|1956|D
Pedro Almodóvar|0|m|1980|1999|93|74|1949|D
Alejandro Amenábar|0|m|1996|2001|84|58|1972|T
Michael Haneke|0|m|1989|2009|92|64|1942|D
Uli Edel|0|m|1981|1981|72|48|1947|D
Volker Schlöndorff|0|m|1966|1979|84|62|1939|D
Rainer Werner Fassbinder|0|m|1969|1979|93|68|1945|D
Margarethe von Trotta|0|f|1975|1981|82|52|1942|D
Joseph Vilsmaier|0|m|1988|1993|74|56|1939|D
Oliver Hirschbiegel|0|m|1986|2004|80|58|1957|D
Dennis Gansel|0|m|2000|2008|74|56|1973|D
Maren Ade|0|f|2003|2016|88|58|1976|CD
Christian Petzold|0|m|1995|2012|88|56|1960|D
Simon Verhoeven|0|m|2001|2016|70|58|1972|C
David Wnendt|0|m|2011|2015|74|48|1977|C
Uwe Boll|0|m|1991|2005|22|66|1965|HA
Leander Haußmann|0|m|1999|1999|74|56|1959|C
Marcus H. Rosenmüller|0|m|2006|2006|74|52|1973|C
Jean-Luc Godard|0|m|1960|1965|92|72|1930|D
Mathieu Kassovitz|0|m|1993|1995|80|62|1967|D
Jacques Audiard|0|m|1994|2009|90|60|1952|DM
Céline Sciamma|0|f|2007|2019|90|60|1978|R
Coralie Fargeat|0|f|2017|2024|86|62|1976|H
Justine Triet|0|f|2013|2023|88|62|1978|D
Julia Ducournau|0|f|2016|2021|86|56|1983|H
Nadine Labaki|0|f|2007|2018|82|48|1974|D
Wong Kar-wai|0|m|1988|2000|94|74|1958|R
Tsui Hark|0|m|1979|1991|80|62|1950|A
Yuen Woo-ping|0|m|1978|1993|78|60|1945|A
Ringo Lam|0|m|1983|1987|74|50|1955|A
Hirokazu Kore-eda|0|m|1995|2018|93|66|1962|D
Ryusuke Hamaguchi|0|m|2008|2021|91|58|1978|D
Takashi Yamazaki|0|m|2000|2023|84|66|1964|S
Kinji Fukasaku|0|m|1961|2000|84|62|1930|A
Lee Chang-dong|0|m|1997|2018|92|56|1954|D
Hwang Dong-hyuk|0|m|2007|2021|84|72|1971|T
Yeon Sang-ho|0|m|2011|2016|82|64|1978|HV
S. S. Rajamouli|0|m|2001|2022|88|78|1973|A
Karan Johar|0|m|1998|2001|72|70|1972|R
Rajkumar Hirani|0|m|2003|2009|86|68|1962|CD
Fernando Meirelles|0|m|1998|2002|86|64|1955|T
Walter Salles|0|m|1991|2024|88|62|1956|D
Mel Gibson (Regie)|0|m|1993|2004|84|78|1956|AD
Ben Affleck (Regie)|0|m|2007|2012|84|76|1972|T
Bradley Cooper (Regie)|0|m|2018|2018|82|74|1975|MD
Robert Rodriguez|0|m|1992|2005|76|74|1968|AF
Kevin Smith|0|m|1994|1999|68|72|1970|C
Louis Leterrier|0|m|2002|2013|66|56|1973|A
Gavin Hood|0|m|1999|2005|74|50|1963|A
Marc Forster|0|m|2000|2004|78|60|1969|DA
Joe Wright|0|m|2005|2007|84|64|1972|RD
Stephen Frears|0|m|1971|2006|88|60|1941|D
James Ivory|0|m|1963|1992|86|60|1928|R
Richard Attenborough|0|m|1969|1982|84|72|1923|D
Hugh Hudson|0|m|1981|1981|74|46|1936|D
Franklin J. Schaffner|0|m|1963|1970|82|52|1920|D
Robert Wise|0|m|1944|1965|88|60|1914|MS
Blake Edwards|0|m|1952|1964|80|64|1922|C
Mel Brooks (Regie)|0|m|1967|1974|84|76|1926|C
Zucker, Abrahams & Zucker|0|m|1980|1980|80|68|0|C
Frank Oz|0|m|1982|1988|78|66|1944|CF
Jim Henson|0|m|1981|1982|88|84|1936|FC
Joe Pytka|0|m|1989|1996|56|42|1938|F
Henry Selick|0|m|1993|1993|88|66|1952|VF
Nick Park|0|m|1989|2005|92|72|1958|VC
John Lasseter|0|m|1986|1995|88|82|1957|VF
Lee Unkrich|0|m|1999|2017|88|64|1967|VF
Dean DeBlois & Chris Sanders|0|m|2002|2010|88|70|0|VF
Kelly Asbury|0|m|2002|2004|74|46|1960|VF
Andrew Adamson|0|m|2001|2004|78|60|1966|VF
Eric Darnell|0|m|1998|2005|74|50|1961|VF
Chris Renaud & Pierre Coffin|0|m|2010|2013|78|62|0|VF
Chris Wedge|0|m|2002|2002|76|52|1957|VF
Rich Moore & Byron Howard|0|m|2012|2016|86|60|0|VF
Gary Trousdale & Kirk Wise|0|m|1991|1991|88|60|0|VM
Roger Allers & Rob Minkoff|0|m|1994|1994|88|62|0|VM
Ralph Bakshi|0|m|1972|1978|72|60|1938|V
Bill Plympton|0|m|1987|1997|78|46|1946|V
Tomm Moore|0|m|2009|2014|90|52|1977|VF
Joaquim Dos Santos|0|m|2006|2023|88|62|1977|VA
Peter Ramsey|0|m|2010|2018|84|54|1962|VA
Domee Shi|0|f|2018|2022|82|56|1989|VF
Masaaki Yuasa|0|m|2004|2017|88|54|1965|V
Naoko Yamada|0|f|2009|2016|86|54|1984|VR
Osamu Tezuka|0|m|1963|1980|92|80|1928|VS
Rintaro|0|m|1967|2001|80|50|1941|VS
Osamu Dezaki|0|m|1970|1979|84|50|1943|V
Yoshiaki Kawajiri|0|m|1984|1993|80|50|1950|VA
Kunihiko Ikuhara|0|m|1992|1997|82|52|1964|V
Tetsurō Araki|0|m|2005|2013|82|58|1976|VA
Haruo Sotozaki|0|m|2015|2020|84|62|1970|VA
Michael Dante DiMartino & Bryan Konietzko|0|m|2005|2005|86|66|0|VA
Bruce Timm|0|m|1989|1992|88|68|1961|VA
Lauren Faust|0|f|1994|2010|78|54|1974|VF
Rebecca Sugar|0|f|2010|2013|82|60|1987|VM
David Chase|0|m|1980|1999|94|76|1945|T
Matthew Weiner|0|m|1996|2007|90|64|1965|D
David E. Kelley|0|m|1986|1997|84|68|1956|D
Aaron Spelling|0|m|1960|1984|64|80|1923|D
Stephen J. Cannell|0|m|1971|1983|74|68|1941|A
Glen A. Larson|0|m|1968|1982|64|64|1937|S
Donald P. Bellisario|0|m|1977|1989|70|58|1935|A
Dick Wolf|0|m|1985|1990|76|72|1946|T
Ryan Murphy|0|m|1999|2011|78|78|1965|H
Greg Berlanti|0|m|1998|2012|74|64|1972|AR
Sam Esmail|0|m|2014|2015|86|62|1977|T
Jesse Armstrong|0|m|2003|2018|94|68|1970|DC
Mike White|0|m|2000|2021|88|66|1970|C
Bill Lawrence|0|m|1996|2020|80|64|1968|C
Tony McNamara|0|m|2003|2020|86|52|1967|C
Eric Kripke|0|m|2003|2019|82|64|1974|AH
Rockne S. O'Bannon|0|m|1985|1999|74|46|1955|S
Noah Hawley|0|m|2009|2014|86|60|1967|T
Alex Kurtzman|0|m|2009|2017|66|58|1973|S
Dave Filoni|0|m|2005|2019|82|72|1974|VS
Mario Puzo|1|m|1969|1972|86|78|1920|T
Paddy Chayefsky|1|m|1955|1976|93|58|1923|D
Neil Simon|1|m|1963|1977|86|72|1927|C
David Mamet|1|m|1981|1992|88|68|1947|T
Horton Foote|1|m|1962|1983|84|46|1916|D
Ruth Prawer Jhabvala|1|f|1963|1992|86|48|1927|R
Melissa Mathison|1|f|1979|1982|84|56|1950|F
Leigh Brackett|1|f|1946|1980|84|52|1915|SW
Gloria Katz & Willard Huyck|1|f|1973|1984|72|46|0|AC
Chris Columbus (Drehbuch)|1|m|1984|1985|78|62|1958|FC
Jeffrey Boam|1|m|1978|1989|78|46|1946|A
Steven E. de Souza|1|m|1982|1988|72|54|1947|A
Jonathan Hensleigh|1|m|1991|1996|68|44|1959|A
Robert Orci|1|m|2005|2009|68|52|1973|S
David S. Goyer|1|m|1990|2008|78|66|1965|A
Alex Garland|1|m|2002|2014|90|70|1970|SH
Hampton Fancher|1|m|1982|1982|80|44|1938|S
David Webb Peoples|1|m|1981|1992|86|46|1940|WS
Randall Wallace|1|m|1995|1995|78|54|1949|D
John Logan|1|m|1999|2012|84|62|1961|DA
Peter Morgan|1|m|2003|2016|90|64|1963|D
William Monahan|1|m|2005|2006|82|48|1960|T
Dustin Lance Black|1|m|2008|2008|82|50|1974|D
Aline Brosh McKenna|1|f|1999|2006|76|52|1967|C
Linda Woolverton|1|f|1991|1994|82|52|1952|VF
Michael Arndt|1|m|2006|2010|88|54|1970|CV
Jennifer Yuh Nelson|1|f|1998|2011|80|48|1972|V
Tom Schulman|1|m|1988|1989|80|46|1951|D
Marshall Brickman|1|m|1973|1977|80|44|1939|C
Alvin Sargent|1|m|1966|2004|84|46|1927|D
Leslie Dixon|1|f|1987|1993|70|44|1954|C
Scott Rosenberg|1|m|1995|2017|72|44|1963|A
Zak Penn|1|m|1993|2012|70|50|1968|A
Rhett Reese & Paul Wernick|1|m|2009|2016|82|58|0|AC
Evan Goldberg|1|m|2007|2013|74|56|1982|C
Mark Millar|1|m|1994|2010|74|66|1969|A
Frank Miller|1|m|1979|1986|82|74|1957|AT
Garth Ennis|1|m|1989|2006|82|56|1970|A
Grant Morrison|1|m|1987|2005|84|58|1960|A
Jim Starlin|1|m|1973|1991|80|52|1949|SA
Kelly Sue DeConnick|1|f|2004|2014|78|46|1970|A
J. K. Rowling|1|f|1997|2007|86|94|1965|SF
Philip Pullman|1|m|1978|2000|88|72|1946|SF
C. S. Lewis|1|m|1938|1955|88|80|1898|SF
J. R. R. Tolkien|1|m|1937|1960|96|94|1892|S
Philip K. Dick|1|m|1955|1974|90|78|1928|S
William Gibson|1|m|1981|1988|86|68|1948|S
Orson Scott Card|1|m|1977|1986|80|62|1951|S
Liu Cixin|1|m|1999|2015|86|68|1963|S
Stanisław Lem|1|m|1951|1972|92|70|1921|S
Agatha Christie|1|f|1920|1950|92|92|1890|T
Patricia Highsmith|1|f|1950|1960|90|66|1921|T
John le Carré|1|m|1961|1979|92|78|1931|T
Ian Fleming|1|m|1953|1964|80|84|1908|A
Frederick Forsyth|1|m|1971|1975|82|72|1938|T
Stieg Larsson|1|m|2005|2009|82|74|1954|T
Jo Nesbø|1|m|1997|2012|82|66|1960|T
Peter Benchley|1|m|1974|1975|74|62|1940|TH
Thomas Harris|1|m|1975|1991|86|70|1940|TH
Lee Child|1|m|1997|2012|76|70|1954|A
James Patterson|1|m|1976|2001|68|78|1947|T
Colleen Hoover|1|f|2012|2024|68|74|1979|R
Nicholas Sparks|1|m|1996|2004|68|74|1965|R
Jojo Moyes|1|f|2002|2016|74|60|1969|R
Kazuo Ishiguro|1|m|1982|2005|92|66|1954|D
Umberto Eco|1|m|1980|1986|92|72|1932|T
Erich Kästner|1|m|1928|1949|90|76|1899|F
Janosch|1|m|1960|1980|84|72|1931|F
Noah Gordon|1|m|1986|1990|78|66|1926|D
Marc-Uwe Kling|1|m|2009|2017|82|70|1982|C
Kai Meyer|1|m|1993|2001|76|54|1969|S
Anika Decker|1|f|2007|2015|70|54|1975|C
Fred Breinersdorfer|1|m|1980|2005|78|40|1946|D
Shigeru Mizuki|1|m|1957|1968|86|58|1922|VH
Go Nagai|1|m|1968|1975|82|62|1945|VS
Leiji Matsumoto|1|m|1954|1978|86|62|1938|VS
Naoki Urasawa|1|m|1983|2001|92|66|1960|T
Tite Kubo|1|m|1999|2007|78|66|1977|VA
Yoshihiro Togashi|1|m|1987|2000|90|70|1966|VA
Hiromu Arakawa|1|f|1999|2009|90|68|1973|VS
Koyoharu Gotouge|1|f|2013|2020|82|70|1989|VA
Gege Akutami|1|m|2014|2023|80|66|1992|VA
Tatsuki Fujimoto|1|m|2014|2022|86|66|1993|VH
Todd McFarlane|1|m|1984|1992|72|66|1961|A
John Romita Jr.|1|m|1977|1993|74|52|1956|A
Kevin Eastman & Peter Laird|1|m|1984|1990|74|64|0|AC
Bill Watterson|1|m|1985|1992|92|76|1958|C
Jim Davis|1|m|1978|1988|68|72|1945|CV
René Goscinny|1|m|1951|1970|94|78|1926|CV
Hergé|1|m|1929|1958|92|82|1907|AV
John Williams|3|m|1958|1982|99|96|1932|AS
Hans Zimmer|3|m|1984|2010|96|94|1957|ASD
Ennio Morricone|3|m|1960|1986|98|88|1928|WTD
Jerry Goldsmith|3|m|1957|1979|95|74|1929|ASH
James Horner|3|m|1979|1997|94|78|1953|ASR
Alan Silvestri|3|m|1972|2012|90|76|1950|ASF
Danny Elfman|3|m|1980|1993|91|82|1953|SHCV
Howard Shore|3|m|1978|2003|95|76|1946|ST
Vangelis|3|m|1970|1982|92|78|1943|SD
Bernard Herrmann|3|m|1941|1960|97|74|1911|T
Nino Rota|3|m|1933|1972|94|68|1911|TD
John Barry|3|m|1959|1985|93|72|1933|AR
Maurice Jarre|3|m|1955|1965|91|62|1924|DR
Elmer Bernstein|3|m|1951|1962|91|64|1922|WC
Basil Poledouris|3|m|1973|1987|88|58|1945|AS
Michael Kamen|3|m|1976|1991|86|60|1948|A
Bill Conti|3|m|1969|1976|82|58|1942|AD
Giorgio Moroder|3|m|1970|1983|82|72|1940|TM
Harold Faltermeyer|3|m|1978|1986|76|64|1952|AC
Randy Newman|3|m|1968|1999|88|74|1943|VFC
Alan Menken|3|m|1979|1992|95|82|1949|MVF
Marc Shaiman|3|m|1983|1999|84|56|1959|CM
Thomas Newman|3|m|1979|1999|92|64|1955|D
Rachel Portman|3|f|1982|1996|84|50|1960|R
Gabriel Yared|3|m|1980|1996|86|50|1949|R
James Newton Howard|3|m|1985|2008|88|64|1951|TAS
Trevor Rabin|3|m|1977|1998|74|50|1954|A
Mark Mancina|3|m|1989|1996|78|46|1957|A
Harry Gregson-Williams|3|m|1993|2004|84|60|1961|AV
John Powell|3|m|1996|2010|90|62|1963|VAF
Michael Giacchino|3|m|1997|2009|92|76|1967|VAS
Klaus Badelt|3|m|1998|2003|76|50|1967|A
Ramin Djawadi|3|m|2003|2016|90|76|1974|SA
Steve Jablonsky|3|m|1997|2007|74|52|1970|A
Brian Tyler|3|m|1997|2013|78|58|1972|A
Tyler Bates|3|m|1993|2014|74|52|1965|AH
Marco Beltrami|3|m|1994|2007|80|50|1966|HA
Christopher Young|3|m|1982|2012|78|44|1958|H
Clint Mansell|3|m|1998|2008|86|58|1963|DS
Craig Armstrong|3|m|1996|2003|80|48|1959|R
Alexandre Desplat|3|m|1985|2014|93|68|1961|DF
Dario Marianelli|3|m|1994|2007|86|48|1963|R
Yann Tiersen|3|m|1995|2001|84|58|1970|R
Gustavo Santaolalla|3|m|1987|2006|90|64|1951|DH
Ludwig Göransson|3|m|2009|2023|94|76|1984|ASD
Hildur Guðnadóttir|3|f|2006|2019|91|60|1982|TD
Jóhann Jóhannsson|3|m|2002|2016|90|56|1969|S
Max Richter|3|m|2002|2017|90|60|1966|D
Nicholas Britell|3|m|2008|2018|92|60|1980|D
Trent Reznor & Atticus Ross|3|m|2010|2010|92|76|0|TS
Justin Hurwitz|3|m|2009|2016|90|62|1985|M
Tom Holkenborg|3|m|2002|2015|80|58|1967|A
Lorne Balfe|3|m|2009|2018|78|54|1976|A
Pinar Toprak|3|f|2000|2019|76|46|1979|A
Bear McCreary|3|m|2004|2018|86|58|1979|SHV
Jeff Russo|3|m|2009|2014|82|46|1969|ST
Benjamin Wallfisch|3|m|2007|2017|82|50|1979|HS
Joe Hisaishi|3|m|1974|1997|96|78|1950|VF
Yoko Kanno|3|f|1985|1998|93|66|1963|VS
Hiroyuki Sawano|3|m|2004|2013|86|64|1980|VA
Yuki Kajiura|3|f|1992|2012|86|58|1965|VS
Ryuichi Sakamoto|3|m|1978|1987|92|70|1952|D
Kenji Kawai|3|m|1986|1995|86|52|1957|VS
Akira Ifukube|3|m|1947|1954|88|56|1914|S
Tan Dun|3|m|1986|2000|88|54|1957|A
A. R. Rahman|3|m|1992|2008|92|80|1967|MR
Klaus Doldinger|3|m|1962|1981|86|62|1936|TS
Hans-Martin Majewski|3|m|1948|1959|76|34|1911|D
Tangerine Dream|3|m|1970|1981|82|58|0|ST
Nobuo Uematsu|3|m|1985|1997|92|74|1959|S
Koji Kondo|3|m|1984|1998|90|72|1961|FV
Martin O'Donnell|3|m|1997|2007|86|60|1955|S
Jeremy Soule|3|m|1995|2011|86|60|1975|S
Jesper Kyd|3|m|1995|2009|84|54|1972|A
Akira Yamaoka|3|m|1993|2001|86|56|1968|H
Gareth Coker|3|m|2009|2020|86|44|1984|VF
Volker Bertelmann|3|m|2005|2022|88|50|1966|D
Phil Collins|3|m|1981|1999|80|86|1951|VMR
Elton John|3|m|1969|1994|86|92|1947|VM
Daft Punk|3|m|1997|2010|84|82|0|S
Kathleen Kennedy|4|f|1981|2015|88|82|1953|SAF
Frank Marshall|4|m|1980|1990|86|66|1946|ASF
Jerry Bruckheimer|4|m|1980|2003|82|88|1943|AT
Don Simpson|4|m|1982|1986|76|72|1943|A
Joel Silver|4|m|1980|1999|78|78|1952|AS
Kevin Feige|4|m|2000|2019|92|90|1973|AS
Barbara Broccoli|4|f|1983|2012|84|68|1960|AT
Albert R. Broccoli|4|m|1953|1967|82|66|1909|A
Dino De Laurentiis|4|m|1946|1982|72|72|1919|AS
Richard D. Zanuck|4|m|1959|1975|84|62|1934|TD
Robert Evans|4|m|1966|1974|84|70|1930|TD
Alan Ladd Jr.|4|m|1970|1977|86|60|1937|SW
Sherry Lansing|4|f|1980|1994|82|62|1944|T
Jeffrey Katzenberg|4|m|1984|2001|84|78|1950|VFM
Michael Eisner|4|m|1976|1994|82|80|1942|FV
Frank Wells|4|m|1973|1989|84|52|1932|F
Edwin Catmull|4|m|1986|2004|92|64|1945|V
Steve Jobs|4|m|1986|1995|82|96|1955|V
Roy E. Disney|4|m|1967|1991|78|64|1930|V
Toshio Suzuki|4|m|1984|2001|90|56|1948|V
Bernd Eichinger|4|m|1979|2004|86|72|1949|DT
Günter Rohrbach|4|m|1965|1981|84|44|1928|D
Nico Hofmann|4|m|1987|2013|78|52|1959|D
Regina Ziegler|4|f|1973|1990|74|44|1944|D
Christian Becker|4|m|1996|2013|72|46|1972|CF
Quirin Berg & Max Wiedemann|4|m|2003|2017|82|50|0|DT
Brian Grazer|4|m|1982|2001|84|70|1951|DC
Gale Anne Hurd|4|f|1984|1991|82|60|1955|SHA
Lauren Shuler Donner|4|f|1983|2000|80|56|1949|A
Laura Ziskin|4|f|1984|2002|80|52|1950|AR
Avi Arad|4|m|1993|2004|72|62|1948|A
Amy Pascal|4|f|1988|2002|80|64|1958|AC
Bob Shaye|4|m|1967|2001|80|60|1939|HS
Roger Corman|4|m|1954|1964|72|74|1926|HS
Jason Blum|4|m|2000|2017|84|74|1969|H
Menahem Golan & Yoram Globus|4|m|1979|1986|46|64|0|A
Mario Kassar & Andrew Vajna|4|m|1982|1991|72|58|0|AS
Neal H. Moritz|4|m|1992|2011|70|56|1959|AF
Lorenzo di Bonaventura|4|m|1989|2007|70|56|1957|AS
Emma Thomas|4|f|1998|2010|92|60|1971|ST
Dede Gardner|4|f|2003|2013|90|50|1967|D
Megan Ellison|4|f|2010|2012|82|50|1986|D
Christine Vachon|4|f|1991|1999|82|44|1962|D
Tim Bevan & Eric Fellner|4|m|1985|1999|86|54|0|RC
David Heyman|4|m|1992|2011|88|64|1961|SF
Duncan Kenworthy|4|m|1983|1994|80|44|1949|RC
Jeremy Thomas|4|m|1976|1987|84|44|1949|D
Marv Adelson & Merv Griffin|4|m|1969|1980|70|52|0|D
Norman Lear|4|m|1959|1975|88|68|1922|C
Lorne Michaels|4|m|1968|1992|84|74|1944|C
Dick Clark|4|m|1956|1975|64|70|1929|M
Mark Burnett|4|m|1992|2004|58|66|1960|C
Arthur Cohn|4|m|1961|1975|82|44|1927|D
Raymond Chow|4|m|1970|1978|82|54|1927|A
Run Run Shaw|4|m|1927|1972|80|58|1907|A
Haruki Kadokawa|4|m|1976|1983|68|48|1942|A
Mike Richardson|4|m|1992|2004|70|42|1950|A
Christopher Meledandri|4|m|1998|2015|84|58|1959|VF
Clark Spencer|4|m|1993|2016|82|40|1963|VF
Kristine Belson|4|f|1995|2018|82|40|1964|V
Asad Qizilbash|4|m|2019|2023|72|44|1971|AD
Shigeru Miyamoto|4|m|1981|2023|90|88|1952|VF
Todd Howard|4|m|2000|2024|80|74|1970|S
";
    }
}
