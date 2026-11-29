# Realwirtschaft – Mod für Mad Games Tycoon 2

Ein großer Wirtschafts-Mod (BepInEx 5), der die Sandbox näher an die Realität bringt. Er läuft mit dem Spiel **und** mit dem Realism Mod.
Alle Fenster bestehen aus Original-Bauteilen des Spiels (geklonte Fensterrahmen, Tabs, Knöpfe, Listenzeilen, Dropdowns, Schieberegler). Geöffnet werden sie über **neue Reiter in der unteren Leiste** rechts neben „Statistik“, nicht über F-Tasten.

| Reiter | Inhalt |
|---|---|
| **Börse & Finanzen** (Aktien-Symbol) | Aktienmarkt · Mein Depot · Meine Firma an der Börse · CEOs & Vorstände · Prognose, Rating & Anleihen · Finanzierungsrunden · Crowdfunding & Publishing · Steuern · Branchenranking & Konjunktur · Wirtschaftsnachrichten |
| **Halbleiter** (CPU-Symbol) | Übersicht der Chipsparte · Meine Chips · Neuer Chip-Entwurf · Fertigung & Fabriken · Absatz, Konsolen & Verträge · Lizenzen |
| **Auslagerung** (Grafikstudio-Symbol) | Übersicht & Kosten · Dienstleister: Grafik, Sound, Mocap, QA · Laufende Aufträge · Server mieten & Live-Betrieb · Tochterstudios helfen mit · IP-Aufträge an Fremdstudios |
| **Konzern** (Tochterfirmen-Symbol) | Tochterfirmen-Aufträge · Studios gründen · Releasekalender · Vorstand & Führungskräfte · Gamepass-Lizenzen · Plattform-Deals & Abodienste · Katalog & Updates · Live-Service & Seasons · Personal & Tarif · Belegschaft · Recht & Jugendschutz |

Entscheidungen (Meilensteine, Shitstorms, Gewerkschaft, Betriebsprüfung …) erscheinen als Ereignisfenster im Spielstil.

**Bilanz**: Mod-Buchungen stehen in der passenden Zeile der Spielbilanz (Anleihezinsen unter „Monatliche Zinsen“, Abfindungen, Vorstandsgehälter und Homeoffice-Pauschale unter „Mitarbeiter“, Gamepass-Lizenzen unter „Lizenzen“, Season-Teams unter „Entwicklung“, Battle Pass unter „In-App-Käufe“, Studios unter „Tochterfirmen“ …). Der Rest landet in „Sonstiges“. In Monatsbilanz, Jahresbilanz und Jahresabschluss lässt sich **„Sonstiges [+]“ anklicken**: Daneben klappt eine Aufschlüsselung mit allen Unterposten auf (Steuervorauszahlungen, Anwaltskosten, Dividenden, Crowdfunding …). Jede Zeile darin lässt sich einzeln auf- und zuklappen.

---

## 1. Realistische Kosten über die Jahre
- **Branchen-Richtwerte je Jahr und Spielgröße** (nominale US-Dollar), z. B. AAA: 1990 ≈ 0,8 Mio., 2000 ≈ 8 Mio., 2010 ≈ 45 Mio., 2020 ≈ 130 Mio., 2030 ≈ 300 Mio. Kleine Spiele sind früher relativ teurer, später relativ günstiger.
- **Richtwerte für die Entwicklungszeit** (AAA: 1990 ≈ 40 Wochen, 2020 ≈ 100 Wochen).
- **Lohnindex**: Gehaltsforderungen steigen mit der Inflation (gedämpft, einstellbar). Früher sind Mitarbeitende günstiger, später teurer.
- **Lohnnebenkosten** je nach Firmensitz (z. B. Deutschland 21 %, USA 7,65 %, Frankreich 40 %).
- Echte **Inflationskurve** (Verbraucherpreise), **Zinsniveau** und **Spielpreise** (20 $ 1976 → 70 $ 2022) für die Simulation.

## 2. Börse
- **Alle Firmen** (auch nicht börsennotierte) haben eine Schattenbilanz: Umsatz aus den echten Verkäufen ihrer Spiele (und Katalogspiele), Personalkosten nach Studiogröße und Jahr, Marketing, Schulden, Steuern, Dividenden.
- **Bewertung**: Gewinn × Markt-KGV × Qualität (Studiostärke, CEO, Hits/Flops, Kundenvertrauen) × Wachstum, plus Barmittel, IP-Werte und Projekte in Entwicklung.
- **Kursbildung jede Woche**: Marktbewegung (Beta), Rückkehr zum fairen Wert, Rauschen und Ereignisse:
  - Releases: Wertung gegenüber der Erwartung bewegt den Kurs (Entwickler stärker als Publisher)
  - Verkaufsstart: erster Monat gegenüber früheren Launches
  - Quartalszahlen gegenüber dem Analystenkonsens
  - CEO-Wechsel, Finanzprobleme, Übernahmen
- **Echte Börsengeschichte**: Videospiel-Crash 1983, Schwarzer Montag 1987, Dotcom-Boom und -Crash, Finanzkrise 2008, Corona-Crash und Gaming-Boom 2020, Tech-Bärenmarkt 2022. Ab 2026 simulierte Bullen- und Bärenmärkte mit seltenen Crashs.
- **Echte Börsengänge** (z. B. Activision 1983, EA 1989, Capcom 1990, Ubisoft 1996, Take-Two 1997, Tencent 2004, CD Projekt 2010, Paradox 2016 …) und **echte Übernahmen und Pleiten** (Maxis → EA 1997, Acclaim 2004, Midway 2009, THQ 2013, King → Activision 2016, Zynga → Take-Two 2022, Activision → Microsoft 2023 …). Hältst du über 50 %, verläuft die Geschichte anders.
- **Handeln**: Kaufen und Verkaufen mit Kurseinfluss großer Orders und Gebühren. Kursgewinne sind steuerpflichtig.
- **Mitspracherechte**: Stimmrechtsmitteilungen ab 3 %, Hauptversammlung ab 5 %, Sperrminorität ab 25 %, **Pflichtangebot ab 30 %** (außer bei US-Firmen), **Kontrolle ab 50 %** (die Firma wird deine Tochterfirma), Squeeze-out ab 90 %.
- **Übernahmeangebote** an alle Aktionäre mit wählbarer Prämie und Mindestannahme von 50 %. Streubesitz, Fonds, Gründer und Firmen reagieren unterschiedlich.
- Ein **Kauf börsennotierter Firmen über das Spielmenü** läuft automatisch über ein Übernahmeangebot.
- **Depot** mit Einstandswert, Gewinn/Verlust und Dividenden.

## 3. CEOs
- **Echte Personen zu ihren echten Amtszeiten** bei über 90 Firmen des Realism Mods (z. B. Trip Hawkins → Larry Probst → John Riccitiello → Andrew Wilson bei EA, Yamauchi → Iwata → Kimishima → Furukawa bei Nintendo). Danach folgen erfundene Nachfolger.
- Eigenschaften: **Vision** (Spielqualität), **Management** (Kosten, Bugs, Planbarkeit), **Finanzen** (Budgeteffizienz), **Charisma** (Hype, Investoren).
- **Druck** steigt durch Flops und verfehlte Quartalszahlen. Hoher Druck kann zum Rauswurf durch den Aufsichtsrat führen.
- **CEO abwählen**: Ab 5 % rufst du eine außerordentliche Hauptversammlung ein. Mit einem Budget für ein Aktionärsbündnis gewinnst du Unterstützer, ab 25 % schlägst du Nachfolger vor. Die erwartete Zustimmung wird vorher angezeigt.
- Erfundene CEOs können zurücktreten. Negative Zufallsereignisse betreffen keine echten Personen.

## 4. Die eigene Firma an der Börse
- **Börsengang (IPO)** mit Voraussetzungen: Mindestwert, 3 Jahre Bestehen, Gewinn oder ein euphorischer Markt, Ruf. Dazu kommen Free Float (10–49 %), Preisspanne, 4 Wochen Bookbuilding und erster Kurs mit Zeichnungsgewinn oder -verlust.
- **Quartalszahlen** gegenüber dem Konsens, **Aktionärszufriedenheit**, **Dividendenpolitik** (Ausschüttungsquote), **Aktienrückkauf**, **Kapitalerhöhung**, **Delisting**.
- **Hauptversammlung**: Unzufriedene Aktionäre (mit über 50 % extern) verweigern die Entlastung und fordern Sonderdividende oder Sparprogramm. **Aktivistische Investoren** steigen ein und stellen Forderungen.

## 5. Tochterfirmen nur noch auf Auftrag
- Kontrollierte Tochterfirmen **starten keine eigenen Spiele mehr**. Das lässt sich pro Firma umschalten.
- **Auftrag**: Art (Neue IP, Fortsetzung, Spin-off, Remaster, **Add-on**, **Port**, **GOTY-Edition**, **Season**), Basis-IP, Titel, Genre und Subgenre, Thema und Nebenthema, Zielgruppe, Größe, Plattformen, **kreative Ausrichtung**, **Entwicklungszeit**, **Entwicklungsbudget**, **Marketingbudget**, Auto-Release, Day-One im Gamepass.
- Das **Budget wird wöchentlich gezahlt**, zusätzlich zu den Verwaltungskosten des Spiels. Das Marketing läuft in den letzten 40 % der Entwicklung und baut Hype auf.
- **Qualitätsmodell**:
  - Studiofähigkeit (Sterne, Studioleitung, Genre-Erfahrung, Moral)
  - Budgetkurve mit abnehmendem Nutzen (ab ~2× Richtwert kaum Mehrwert, Feature-Creep)
  - Zeitkurve (zu kurz = Crunch und Bugs, zu lang = Entwicklungshölle)
  - Ineffizienz bei zu viel Geld für zu wenig Zeit
  - **Größenobergrenze** je Studiostärke
  - Ereignisse
  - Die Endwertung berechnet das Spiel selbst (Genre/Thema/Designpassung).
- **Prognose** schon im Auftragsformular (Spanne und Hinweise des Produzenten). An den Meilensteinen **Vertical Slice** und **Alpha** gibt es eine neue Prognose mit Entscheidung: weiter, Politur, mehr Budget, Umfang kürzen, Abbruch.
- **Ereignisse**: Schlüsselentwickler will gehen, Engine-Probleme, Feature-Idee, Crunch droht, Fokustests, Hype-Chance, Konkurrenz kündigt Ähnliches an.
- **Studioleitung austauschen** (Kandidaten mit Profil und Gehalt), Historie mit Kosten, Prognose, Wertung, Umsatz und ROI.

## 6. Finanzierungsrunden
- **Eigene Runde**: Zielsumme, Phase (Seed bis Pre-IPO, Projektfinanzierung), erlaubte Instrumente, optional projektbezogen.
  - Angebote kommen von Fonds (VC, Private Equity, Staatsfonds, Business Angels, Pensionsfonds, Kreditgeber) und **großen NPC-Publishern**.
  - Instrumente: **Eigenkapital** (Verwässerung, Aufsichtsratssitz), **Umsatzbeteiligung mit Deckel**, **Wandeldarlehen** (Wandlung beim Börsengang mit Rabatt), **Darlehen**.
  - Du kannst annehmen, nachverhandeln oder ablehnen.
- **Investoren wollen nach Jahren aussteigen**: Rückkauf, Börsengang versprechen oder Weiterverkauf.
- **NPC-Studios suchen Geld**, besonders in Schwierigkeiten. Du bietest Eigenkapital (wird zur Beteiligung, bei Börsengang zu Aktien), Umsatzbeteiligung (wöchentliche Auszahlung aus deren Spielumsätzen), Wandeldarlehen oder Darlehen. Bei einer Pleite droht ein Ausfall.
- **Spieleförderung** je Land und Jahr (z. B. Games-Förderung des Bundes ab 2019).

## 7. Gamepass-Lizenzen
- Spiele anderer Firmen **lizenzieren**: bereits veröffentlicht (im Handel oder im Katalog) oder **angekündigt als Day-One-Deal**.
- Laufzeit 6, 12, 24 oder 36 Monate oder unbegrenzt. Abrechnung per **Einmalzahlung**, **pro Spieler** (monatlich nach Nutzung) oder als **monatliche Pauschale** bis zur Kündigung.
- Die Forderung des Publishers richtet sich nach dem entgangenen Umsatz (Kannibalisierung), der Qualität, dem Alter und eurer Beziehung. Plattformhersteller lehnen ab. Mit dem Angebotsregler verhandelst du.
- **Interesse**: Neuzugänge geben einen Abonnenten-Schub (Day-One am stärksten). Die **Attraktivität** der Bibliothek beeinflusst das Abo-Wachstum. Spiele im Pass verkaufen sich schlechter.

## 8. Katalog (Backlist) und Comeback-Updates
- Spiele fliegen nicht mehr einfach vom Markt: Sie **wechseln in den Katalog** und verkaufen langfristig weiter.
  - Gute Spiele halten länger (Halbwertszeit bis 4 Jahre).
  - Fortsetzungen beleben Vorgänger, im Juli und Dezember gibt es Sales-Effekte.
  - Plattformen am Ende ihres Lebens bremsen den Verkauf.
- **Preisstufen** (Vollpreis, Reduziert, Budget), **Sale-Aktionen**, zurückziehen und wieder anbieten.
- Auch **NPC-Spiele** verkaufen weiter. Das finanziert NPC-Firmen realistisch.
- **Große Updates** (Patch-Paket, Großes Update, Komplette Überarbeitung 2.0): Nutzerwertungen steigen, Bugs verschwinden, Hype und Verkäufe ziehen an, der Ruf erholt sich. Eine Überarbeitung kann eine Neubewertung bringen.

## 9. Kundenvertrauen und Konsequenzen
- Schwache oder verbuggte Releases lösen einen **Shitstorm** aus. Deine Reaktion entscheidet: Entschuldigung plus Update-Versprechen (wird in 24 Wochen geprüft), Rückerstattungen, Preissenkung oder Ignorieren.
- Vertrauen sinkt durch Vollpreis für schwache Spiele, Mikrotransaktionen, gebrochene Versprechen, zurückgezogene Spiele, Streiks und Steuerskandale.
- Wirkung: **Hype neuer Spiele**, Katalogverkäufe, Aktienbewertung, Förderchancen, Börsengang.

## 10. Steuern
- **Unternehmenssteuer je Firmensitz und Jahr** mit echten Reformen (USA 51 % → 39 % → 26 % ab 2018, Deutschland ≈ 60 % → 38,6 % (2001) → 29,8 % (2008), Großbritannien, Frankreich, Japan, Kanada, Irland …).
- **Vorauszahlungen** im März, Juni, September und Dezember, **Jahresabrechnung** mit Nachzahlung oder Erstattung, **Verlustvortrag** (in Deutschland mit Mindestbesteuerung), **Forschungszulage**, Kursgewinne sind steuerpflichtig.
- **Steuerberatung** (Kanzlei oder Big Four), **Lizenz-Holding** im Niedrigsteuerland (im Stil von „Double Irish“, ab 2020 schwächer, ab 2024 globale Mindeststeuer von 15 %), **Betriebsprüfungen** mit Nachforderung, Einspruch und Skandalrisiko.
- Alle Mod-Buchungen stehen in einer eigenen Übersicht mit aufklappbaren Unterposten. In der Spielbilanz stehen sie in der passenden Zeile oder unter „Sonstiges“ (aufklappbar).

## 11. Personal und Tarif
- **Gehaltsniveau** allgemein und je Beruf.
- **Tarifverträge** mit der Gewerkschaft: jährliche Erhöhung, **Zuschlag je Dienstjahr** mit Obergrenze, Gewinnbeteiligung, Zusatzleistungen und Laufzeit. Die Einigungschance wird angezeigt. Bei schlechten Angeboten drohen **Warnstreik und Streik**.
- **Gehaltsverzicht** in der Krise: Jede Person entscheidet selbst, je nach Motivation, Vertrauen, Dienstjahren und echter Krise. Ein **Besserungsschein** (Nachzahlungsversprechen) muss später eingelöst werden, sonst schwindet das Vertrauen.
- **Boni**, **Kurzarbeit** (nur in der Krise), Gewerkschaftsdruck und Vertrauen der Belegschaft.

## 12. Bewertung mit Augenmaß
- Die Bewertung rechnet mit einem **normalisierten Gewinn** (Mischung aus letzten 12 Monaten, Vorjahr und branchenüblicher Marge von 12 % auf den Umsatz). Ein einzelnes Hitjahr bläht den Wert nicht mehr auf.
- **KGV zwischen 5 und 40**, Unternehmenswert zwischen dem 0,25- und 6-Fachen des Umsatzes. Verlustfirmen werden über den Umsatz bewertet.
- Projekte in Entwicklung zählen nur zu 30 % (Barwert mit Risiko), IP-Werte höchstens bis zum 1,5-Fachen des Umsatzes. Anleihen zählen als Schulden.
- Zum Jahreswechsel schreibt der Mod einen **Bewertungs-Check** der zwölf größten Firmen ins Log (Wert, Umsatz, Gewinn, KGV, EV/Umsatz).

## 13. Konjunktur wirkt auf Spieleverkäufe
- Ein Nachfragefaktor wirkt auf **alle Verkäufe** (deine und die der Konkurrenz): Boom 1980–83, Videospiel-Crash 1983–85 (bis −26 %), Golfkrise 1990/91, Dotcom-Crash, Finanzkrise 2008–10 (−8 %), Pandemie-Boom 2020 (+18 %), Normalisierung 2022.
- Ab 2026 simulierte Aufschwünge und Rezessionen. Die Stärke ist einstellbar (`KonjunkturStaerke`).
- Weitere Faktoren pro Spiel (Releasekalender, Plattform-Deals, Jugendschutz, Seasons, Klagen, CMO) erscheinen mit Begründung in den Fenstern.

## 14. Jahresprognose, Kreditrating und Anleihen
- **Guidance**: Zu Jahresbeginn gibst du als börsennotierte Firma eine Umsatzprognose aus (vorsichtig, realistisch, ehrgeizig). Ein Verfehlen kostet Kurs und Glaubwürdigkeit, eine rechtzeitige **Gewinnwarnung** mildert das. Läuft es besser, kannst du die Prognose anheben.
- **Kreditrating** (AAA bis D) nach Verschuldung im Verhältnis zum EBITDA, Größe, Marge, Zinsdeckung, Flops und CFO. Quartalsweise Überprüfung mit Herauf- und Herabstufungen. Auch NPC-Firmen haben ein Rating.
- **Unternehmensanleihen** mit 3 bis 10 Jahren Laufzeit. Der Kupon ergibt sich aus Leitzins plus Risikoaufschlag. Ab „CCC“ gibt es keinen Marktzugang. Kündigung zu 102 %, bei Fälligkeit Rückzahlung, Refinanzierung oder Zahlungsausfall.

## 15. Vorstand und Manager
- **Eigener Vorstand**: CFO (Steuern, Investor Relations, bessere Anleihekonditionen), CTO (Arbeitstempo, weniger Bugs), CMO (bis +5 % Nachfrage), COO (Bürokosten, Studiofähigkeit der Töchter).
- Gehälter nach Firmengröße und Können, **Abfindung bei Entlassung** (in Deutschland höchstens 24 Monatsgehälter), Vertragsverlängerung als Entscheidung, Rivalen versuchen deine Leute abzuwerben.
- **Manager abwerben**: erfundene CEOs anderer Firmen für deinen Vorstand oder als Leitung einer Tochter (mit Antrittsprämie). Echte Personen lassen sich nicht abwerben.

## 16. Neue Auftragsarten und Co-Development
- **Add-on** (nur für eigene, veröffentlichte Spiele), **Port** auf weitere Plattformen (Handy ab 2008), **GOTY-Edition** (ab Wertung 70 und 30 Wochen am Markt, einmal pro Spiel), **Season** für Live-Service.
- Kosten und Dauer richten sich nach der Art: Add-on etwa 30 %, Port 12–20 %, GOTY 6 % des Richtwerts eines neuen Spiels.
- **Co-Development**: Ein Hauptstudio und freie Support-Studios arbeiten gemeinsam an einem großen Spiel. Das bringt mehr Kapazität und etwas Zeitersparnis, aber Abstimmungsaufwand.

## 17. Studios an echten Standorten
- 38 Städte (u. a. Montréal, Toronto, Vancouver, Austin, Seattle, Los Angeles, London, Guildford, Dundee, Paris, Lyon, Berlin, Hamburg, München, Frankfurt, Stockholm, Helsinki, Warschau, Krakau, Tokio, Osaka, Seoul, Shanghai …) mit **Lohnniveau im Verhältnis zu den USA** im Wandel der Jahre.
- **Echte Förderungen**: Québec ab 1996, Ontario ab 1998, British Columbia ab 2010, Texas ab 2007, Georgia ab 2008, Frankreich ab 2008, Großbritannien ab 2014, Deutschland ab 2019, Italien ab 2021, Irland ab 2022, Polen (GameINN 2016–2023).
- Günstige Standorte holen mehr aus dem Budget heraus. Ein Studio ohne Auftrag kostet weiter etwa 70 % seiner Lohnkosten.

## 18. Releasekalender, Crowdfunding und Publishing-Vorschuss
- **Releasekalender**: Eigene Projekte und große Konkurrenztitel der nächsten Monate. Releases im gleichen Genre kannibalisieren sich (eigene −8 %, großer Rivale −6 %). Verschieben um 4 oder 8 Wochen kostet Budget, bringt aber etwas Politur.
- **Crowdfunding** ab 2009 mit Boom 2012/13: Potenzial nach Bekanntheit, Hype und Projektgröße, typische Kampagnenkurve, Alles-oder-nichts, Plattformgebühr, Kosten für Belohnungen beim Release und Ruf bei gebrochenen Versprechen.
- **Publishing-Vorschuss**: Publisher zahlen 15–30 % des erwarteten Umsatzes vorab und behalten danach einen Anteil, bis der Vorschuss wieder eingespielt ist (Recoup). Dazu kommt ein Marketingschub.

## 19. Plattformen, Abodienste und Seasons
- **Plattform-Deals**: Co-Marketing (ab 1985), Exklusivinhalte (ab 1995), PC-Store-Exklusivität (ab 2019, verkauft weniger, kostet Ansehen) und Day-One-Deals für fremde Abodienste.
- **Konkurrierende Abodienste**: EA Play, PlayStation Now/Plus Extra, Xbox Game Pass (15 Mio. Abos 2020, 34 Mio. 2024), Ubisoft+, Apple Arcade, Stadia. Sie werben dir Abonnenten ab und bieten mit, wenn du Spiele lizenzierst.
- **Seasons und Live-Service** ab 2010, Battle Pass ab 2017: Teamgröße und laufende Kosten wählen. Aktive Spieler, Kaufquote und Einnahmen hängen von Alter, Qualität und Spieltyp ab (MMO und Free-to-Play stärker). Seasons halten auch Katalogspiele am Leben.

## 20. Jugendschutz, Recht und Belegschaft
- **Jugendschutz je Land**: Indizierung in Deutschland (BPjS/BPjM/BzKJ), „Adults Only“ in den USA ab 1994, Verbote in Australien (bis 2013) und China, Lootbox-Verbote in Belgien und den Niederlanden ab 2018. Eine geschnittene Fassung kostet Geld, öffnet aber Märkte.
- **Rechtsstreitigkeiten**: Klagen gegen Klone, Klon-Vorwürfe, Markenstreit, Sammelklagen, Patentklagen (2005–2018) und Kündigungsschutzklagen. Vergleich oder Prozess mit Anwaltskosten, einstweiliger Verfügung und Urteil.
- **Entlassungen** mit Abfindung je Land: Deutschland (Kündigungsschutz, Sozialplan), Frankreich, Japan, Schweden … gegenüber den USA („at will“). Massenentlassungen kosten Ansehen, Moral, Vertrauen und bewegen den Kurs. In den Entlassungswellen 2023/24 fällt der Ansehensverlust geringer aus.
- **Remote-Arbeit** ab 2020: Hybrid (−15 % Bürokosten) oder komplett remote (−35 %), mit Ausstattungskosten und leicht geringerem Tempo. Die Rückkehr ins Büro drückt die Moral.
- **Mitarbeiteraktien und Optionen**: Beteiligungsprogramm mit 1 Jahr Cliff und 4 Jahren Vesting. Bei börsennotierten Firmen verwässern neue Aktien, sonst entsteht ein virtuelles Programm (VSOP), das beim Börsengang umgewandelt wird. Beteiligung senkt die Gehaltsforderungen und hebt die Motivation.

## 21. Aktivere Rivalen, Branchenranking und Jahresbericht
- Ab 2026 übernehmen NPC-Konzerne andere Firmen (abhängig von Börsenstimmung und Zinsen). Hältst du Anteile am Ziel, kannst du andienen, mit einem Gegenangebot kontern oder abwarten. Zweimal im Jahr kommen Kaufangebote für deine Töchter.
- Zum Jahreswechsel erscheint das **Branchenranking** (Top 25 nach Umsatz, dein Konzern samt Töchtern) und dein **Jahresbericht**.

---

## 22. Halbleiter: eigene Chips entwerfen, fertigen und verkaufen
- **Chipsparte gründen** (abstrakt, ohne Räume im Studio): Gründungskosten und ein Grundteam, das monatlich bezahlt wird. Das Team sammelt mit jedem fertigen Chip Erfahrung.
- **Entwurf** wie ein Auftrag: Typ (CPU ab 1976, Grafik ab 1982, Sound 1980–2011, System-on-Chip ab 2005), **Fertigungsknoten** (3 µm 1976 … 1,5 µm 1982 … 350 nm 1995 … 90 nm 2004 … 7 nm 2018 … 2 nm 2025), **Zielleistung** gegenüber der Marktspitze, Budget und Zeit. Die Prognose zeigt Leistung, Chipfläche, Ausbeute, Stückkosten, Marktpreis, Bruttomarge und Respin-Risiko.
- **Tape-out** bei 85 %: Ein Designfehler erzwingt einen Respin (8–16 Wochen, neue Masken). Neueste Knoten, kurze Zeitpläne und hohe Ziele erhöhen das Risiko.
- **Echte Größenordnungen**: Entwurfskosten von unter 1 Mio. $ (3 µm) über 50 Mio. $ (32 nm) bis über 500 Mio. $ (5 nm), Waferpreise der Auftragsfertiger (28 nm ≈ 3.000 $, 7 nm ≈ 9.300 $, 5 nm ≈ 16.000 $), Ausbeute nach dem Poisson-Modell (große Chips auf neuen Knoten sind teuer).
- **Konkurrenz nach dem Mooreschen Gesetz**: Die Marktspitze wird alle ein bis zwei Jahre doppelt so schnell. Ein Chip veraltet also, du brauchst regelmäßig neue Generationen. Die echten Spitzenmodelle aus der Hardware-Liste (Intel, AMD, NVIDIA, ATI, 3dfx …) werden als Vergleich angezeigt.
- **Fertigung**: beim Auftragsfertiger (ab 1987, davor nur teure Restkapazität) mit einer Zuteilung, die mit deinen Ausgaben wächst, oder in **eigenen Fabriken** (2–3 Jahre Bauzeit, 1980 ≈ 100 Mio. $, 2000 ≈ 2,5 Mrd. $, 2020 ≈ 15 Mrd. $). Eigene Wafer kosten nur die variablen Kosten, dafür laufen Fixkosten und Abschreibung über fünf Jahre. Freie Kapazität verkaufst du an Fremdkunden.
- **Ausgliedern** (wie AMD → GlobalFoundries 2009): 49 % oder 85 % der Fabrik an Investoren verkaufen, Buchgewinn oder -verlust, weiter dort fertigen lassen und Dividenden aus dem Restanteil kassieren.
- **Absatz**:
  - **PC-Markt** mit echten Marktgrößen (z. B. 135 Mio. PC-Prozessoren im Jahr 2000, 45 Mio. Grafikchips 2020) und Durchschnittspreisen. Der Marktanteil hängt stark an der Leistung, dazu Preisstufe und Bekanntheit.
  - **Eigene Konsolen**: Ein eigener Chip ersetzt den zugekauften und ändert die Stückkosten der Konsole (Ersparnis oder Aufpreis wird angezeigt). Ein starker Chip bringt Hype.
  - **NPC-Konsolen**: 6–18 Monate vor dem Start einer Konsole gibt es eine Ausschreibung gegen den historischen Lieferanten (z. B. AMD bei PS4/PS5, NVIDIA bei der Switch, ATI bei Xbox 360 und Wii). Bezahlt wird je verkaufter Konsole, Lieferausfälle kosten Vertragsstrafe.
  - **Lizenzen** nach ARM-Art ab 1990: Einmalzahlung plus Gebühr je Chip. PC-Prozessoren zahlen 5 % x86-Lizenzgebühr.
- **Ereignisse**: Erdbeben in Taiwan 1999, Tōhoku 2011, Chipkrise 2020–2022 (Zuteilung −30 %, Waferpreise +15 %), Exportkontrollen für chinesische Firmen ab 2020, Patentklagen der Platzhirsche bei hohem Marktanteil.
- **Bilanz**: Chipfertigung unter „Produktionskosten“, Entwürfe unter „Forschung“, Grundteam unter „Mitarbeiter“, Lizenzgebühren unter „Lizenzen“, Lieferausfälle unter „Vertragsstrafen“, Chipverkäufe und Auftragsfertigung unter „Sonstiges“ (aufklappbar). Fabrikbau ist eine Investition und wird abgeschrieben. In der Bewertung zählen Fabriken im Bau voll, laufende Fabriken anteilig.

## 23. Auslagerung: Dienstleister, Server, Live-Betrieb, Tochter-Hilfe und IP-Aufträge
- **Dienstleister** für Grafik (ab 1982), Sound & Musik (ab 1985), Motion Capture (sobald freigeschaltet) und Qualitätssicherung (ab 1988). Sie erledigen genau die Arbeitspakete, die sonst dein Grafik-, Sound-, Mocap- oder QA-Raum macht: gleiche sechs Pakete je Bereich, gleiche Wirkung auf die Wertung (fehlende Pakete kosten Punkte), Punkte in Grafik, Sound, Technik bzw. Gameplay. QA kann zusätzlich Bugs suchen. Du brauchst dafür keinen Raum und kein Personal.
- **Markt**: fiktive Firmen an echten Standorten (Los Angeles, London, Montréal, Tokio … ab den 90ern Warschau, Krakau, Bukarest, ab 2002 Shanghai, später Chengdu, Bangalore, Kuala Lumpur, Manila). Jede Firma hat Qualität, Preisaufschlag, Termintreue und begrenzte Kapazität. Niedriglohnstandorte sind günstig, holen bei der Qualität aber erst über etwa 15 Jahre auf und arbeiten in anderen Zeitzonen (+20 % Zeit). Jedes Jahr schließen Firmen und neue entstehen; deine Erfahrungen mit einer Firma machen sie besser oder schlechter (und teurer).
- **Preis** = Sachkosten deines eigenen Raums für dieselben Pakete × Aufschlag (etwa ×0,7 in Niedriglohnländern bis ×2,2 bei Spitzenstudios in teuren Städten). 25 % sofort, der Rest wöchentlich. Risiken: Verzug, schwankende Qualität, Nacharbeit (zahlen, beenden oder hinnehmen). Erscheint das Spiel vorher, endet der Auftrag mit dem bis dahin Gelieferten.
- **Server mieten**: Rechenzentrum ab 1995 (12 Monate fest, Einrichtung ein Monatspreis) oder Cloud ab 2006 (monatlich kündbar, 30 % teurer). Pakete von 10.000 bis 5 Mio. Serverplätzen, Preise je 1.000 Plätze von etwa 2.600 $ (1995) bis 260 $ (2025) im Monat. Die Kapazität wird in einen eigenen Serverraum eingerechnet (einer muss vorhanden sein). Seltene Störungen halbieren die Mietkapazität für eine Woche, dafür gibt es eine SLA-Gutschrift. Die Kosten werden auf deine Online-Spiele verteilt.
- **Live-Betrieb abgeben** (ab 2000): Ein Betreiber übernimmt ein eigenes MMO oder F2P-Spiel nach dem Release (wie Broadsword bei Ultima Online). Er pflegt das Interesse jeden Monat und bringt alle 3–5 Monate Content-Updates. Bezahlt wird mit 25–45 % vom Abo- und In-App-Umsatz oder einer festen Monatsgebühr. Zurückholen kostet etwa drei Monatszahlungen.
- **Tochterstudios helfen bei deinem Spiel**: Ein freies Tochterstudio arbeitet mit 25–100 % seiner Kapazität an einem deiner Spiele mit. Es verkürzt die Entwicklung, bringt Punkte und hilft am Ende beim Bugfixen. Du zahlst die Gehälter des Studios (gehen in die Kosten des Spiels). Jedes weitere Studio am selben Spiel bringt weniger (Abstimmung: 2. Studio 80 %, 3. Studio 60 %), fremde Projekte drücken leicht auf die Stimmung. Mehrere Töchter an einem Tochter-Auftrag gibt es weiterhin über „Co-Development“.
- **IP-Aufträge an Fremdstudios**: Ein unabhängiges Studio entwickelt eine Fortsetzung, ein Spin-off, ein Remaster oder einen Port (auch Handy-Port ab 2008) deiner IP.
  - **Publisher-Modell** (Vorschuss gegen Tantiemen): Du legst Budget und Zeit fest und zahlst in vier Raten (Vertrag, Vertical Slice, Alpha, Gold). Bei den Meilensteinen entscheidest du über Politur, mehr Budget oder Abbruch (Ausfallhonorar). Ist das Spiel fertig, veröffentlichst du es selbst über den normalen Verpackungs- und Release-Dialog. Das Studio bekommt 10–25 % vom Umsatz, aber erst, wenn dein Vorschuss eingespielt ist.
  - **Lizenzmodell**: Das Studio finanziert und veröffentlicht selbst. Du bekommst eine Einmalzahlung (je nach Stärke der IP) und 5–13 % vom Umsatz. Bei schwachen IPs lehnen Studios ab.
  - Die Qualität hängt an Sternen, Genre-Erfahrung, Kenntnis der IP, Budget und Zeit; die Streuung ist größer als bei eigenen Töchtern. Ereignisse: Nachverhandlung, Verzug, Insolvenz des Studios (Übergabe an ein anderes Studio oder Abbruch). Die IP bleibt immer bei dir.
- **Bilanz**: Dienstleister, Tochter-Hilfe und Vorschüsse unter „Entwicklung“ bzw. „Tochterfirmen“, Mietserver unter „Serverkosten“, Tantiemen und Live-Betreiber unter „ThirdParty-Produkte“, Ausfallhonorare unter „Vertragsstrafen“, Lizenzeinnahmen unter „Lizenzen“. Alles mit Unterposten zum Aufklappen. Das Fenster zeigt die Ausgaben je Bereich (Jahr, Vorjahr, gesamt) und den Aufpreis gegenüber dem eigenen Raum.

## Balancing (Version 1.2)
- **Seasons und Battle Pass**: Einnahmen nach Abzug der Store-Gebühr (30 %). Für reine Einzelspieler-Titel lohnen sich Seasons selten, für MMOs und Free-to-Play deutlich mehr.
- **Crowdfunding**: Bekanntheit wirkt logarithmisch, Rekorde liegen wie in echt bei einigen Millionen Dollar (weiche Obergrenze etwa 7 Mio. $ in heutigen Preisen).
- **Publishing-Vorschuss**: Der Publisher behält je nach Vorschuss etwa 30–55 % (vorher bis 72 %), der Vertrag läuft fünf Jahre ab Release.
- **PC-Store-Exklusivität**: ab 2022 deutlich weniger Geld (wie bei Epic nach 2021).
- **Klon-Vorwürfe** nur noch bei gleichem Genre, Subgenre und Thema, seltener und mit kleinerer Forderung.
- **Kündigungsschutz in Deutschland** erst ab mehr als 10 Beschäftigten (1999–2003 und vor Oktober 1996: mehr als 5). Kleinbetriebe zahlen nur die Kündigungsfrist. Japan mit realistischeren Abfindungen.
- **Studio-Standorte**: Der Lohnvorteil günstiger Städte wirkt etwas schwächer (höchstens +50 % Budgeteffizienz).
- **Konjunktur ab 2026** ausgeglichener: Rezessionen und Aufschwünge gleich wahrscheinlich, Ausschläge −3 bis −9 % bzw. +2 bis +6 %.
- **Abodienste** werben weniger Abonnenten ab, Kaufangebote für Tochterfirmen kommen seltener.

## Installation
1. BepInEx 5 muss installiert sein (ist bei dir vorhanden).
2. `MGT2Realwirtschaft.dll` nach `Mad Games Tycoon 2/BepInEx/plugins/` kopieren.
3. Den alten „Tochterfirmen-Aufträge“-Mod (`MGT2Auftragsmod.dll`) entfernen. Er überschneidet sich mit diesem Mod.

**Bestehende Spielstände** funktionieren. Beim ersten Laden baut der Mod die Börse, die CEOs und den Katalog aus dem aktuellen Spielstand auf.
Die Mod-Daten liegen pro Speicherplatz neben den Spielständen in `…/Mad Games Tycoon 2/Realwirtschaft/savegameN.json` (unter Proton im Prefix unter `AppData/LocalLow`).
Im **Mehrspielermodus** ist der Mod inaktiv.

## Einstellungen
`BepInEx/config/de.mgt2.realwirtschaft.cfg` (entsteht beim ersten Start):
- Sprache (Auto/Deutsch/English). Auto richtet sich nach der Spielsprache.
- Jedes System einzeln an- und ausschaltbar.
- Lohnindex an/aus und Stärke, Budget- und Zeitskalierung, Börsenvolatilität, Katalogverkäufe.
- Konjunkturstärke (0 = aus, 1 = historisch, 2 = doppelt).
- `Systeme/Halbleiter` schaltet die Chipsparte samt ihrem Reiter ab.
- `Systeme/Auslagerung` schaltet Dienstleister, Server-Miete, Live-Betrieb, Tochter-Hilfe und IP-Aufträge samt Reiter ab.

## Selbst bauen
```bash
dotnet build -c Release
```
Liegt das Spiel woanders: `dotnet build -c Release -p:GameDir="/pfad/zum/Spiel"`
