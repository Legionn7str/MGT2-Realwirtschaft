# Zusammenfassung – Realwirtschaft-Mod für Mad Games Tycoon 2 (Stand 29.11.2026)

## Ziel (Wünsche des Nutzers)
Großer Mod, der die Sandbox realistischer macht. Die UI soll sich nahtlos ins Spiel einfügen, **ohne F-Tasten**, als neue Reiter in der unteren Leiste.
Gewünscht: Aktiensystem mit Graphen, Beteiligungen, CEOs (echte Personen) und Abwahl durch Aktionäre, Tochterfirmen nur auf Auftrag (Genre, Thema, Größe, Zeit, Budget, Marketing, Prognose, Qualitätsmodell), Finanzierungsrunden in beide Richtungen, besserer Gamepass (Fremdspiele lizenzieren), Katalog statt Marktende inklusive Comeback-Updates und Konsequenzen schlechter Releases, Steuersystem, Tarifverträge, Gehaltsverzicht und Boni.
Kosten sollen sich realistisch über die Jahre entwickeln.
Zweite Ausbaustufe (Version 1.1.0, 27.11.): Jahresprognose, Kreditrating und Anleihen, eigener Vorstand, Manager abwerben, Auftragsarten Add-on/Port/GOTY/Season, Co-Development, Studios an echten Standorten, Releasekalender, Crowdfunding, Publishing-Vorschuss, konkurrierende Abodienste, Seasons für Katalogspiele, Jugendschutz je Land, Mitarbeiteraktien, Entlassungen mit Abfindung je Land, Remote-Arbeit, Konjunktur auf Verkäufe, Plattform-Deals, aktivere Rivalen, Rechtsstreitigkeiten, Branchenranking und Jahresbericht. Ausdrücklicher Wunsch: Alles soll sich ins Spiel einfügen, **die Zahlen sollen realistisch sein und keine Firma eine unsinnige Bewertung bekommen.**
Der Chiphersteller ([KONZEPT_HALBLEITER.md](KONZEPT_HALBLEITER.md)) ist auf später verschoben.
Version 1.7.0 (29.11.): auf Wunsch des Nutzers **Lieblingsmarken reservieren** (vor dem Spielstart aus allen NPC-Marken des Realism Mods, danach entwickelt sie keine andere Firma), **Verfilmungen und Serien** eigener Marken (selbst bei Netflix, HBO, Universal & Co. vorschlagen oder Angebote annehmen), **Reviews, Embargos und Early Access** (Spielerwertungen, Review-Bombing, Rückerstattungen), **KI-Werkzeuge ab 2021/2023** und eine **eigene Fan-Convention**. Neuer Reiter „Medien & Fans“.
Version 1.6.0 (29.11.): auf Wunsch des Nutzers **Kostendeckel** (AAAA nie über 2 Mrd. $), **Fenster-Layout** repariert (nichts läuft mehr aus dem Fenster, keine überlagerten Texte), **viele Einstellungen für den eigenen Store**, IP-Aufträge mit **frei eingebbarem Wertungsbonus und Mindestwertung** samt Optionen bei Verfehlung (verlängern, neu starten, anderes Studio, selbst übernehmen, einstellen, trotzdem veröffentlichen), **Konzern-Marketing- und Rechtsabteilung**, **echte Streamer** (rund 125, viele deutsche, große und kleine), **E-Sport als großes System** (Turniere, Ligen inkl. Franchise, Lizenzen an echte Veranstalter, eigene Organisation gegen echte Teams) und **alle Features vor dem Spielstart an-/abschaltbar**, danach im Spielstand fest.
Version 1.5.0 (29.11.): auf Wunsch des Nutzers **Support, Marketing und Fanshop auslagern** plus eine Seite „Alle Verträge“ zum Steuern; dazu der fünfte Reiter **„Branche“**: echte PC-Stores (Steam, GOG, Epic, Battle.net, Microsoft, Origin, Uplay …) mit Gebühren, Exklusivdeals und **eigenem Store** mit frei wählbarer Gebühr, Konsolen- und Mobile-Store-Gebühren, **Steam gehört zu Valve** (Realism-Firma Steam wird eingegliedert), **Messen ihrer Zeit** statt Mad Games Convention (Summer CES, E3, Games Convention, Gamescom, Showcases) mit Ankündigungspflicht, **Game Awards mit allen Kategorien** im Dezember statt Mad Games Awards, **Streamer ab 2011**, **Insolvenzauktionen** statt einfacher Pleiten, **Wertungsboni** in Verträgen. Besonders gewünscht: Alles soll zusammenpassen, **vor allem die Steuern**.
Version 1.4.0 (29.11.): **Auslagerung** auf Wunsch des Nutzers („mehr Sachen auslagern, für mehr Kosten, sinnvoll in den Statistiken“): Dienstleister für Grafik, Sound, Motion Capture und QA (gleiche Arbeitspakete und Flags wie die Räume des Spiels), Server-Miete (Rechenzentrum/Cloud), Live-Betrieb von MMO/F2P durch Partner, Tochterstudios helfen bei eigenen Spielen, IP-Aufträge an unabhängige Studios (Publisher-Modell mit Vorschuss gegen Tantiemen oder Lizenzmodell). Vierter Reiter „Auslagerung“. Co-Development zwischen Töchtern gab es schon seit 1.1.
Version 1.3.0 (29.11.): **Halbleitersparte** nach [KONZEPT_HALBLEITER.md](KONZEPT_HALBLEITER.md), Phasen 1–3 weitgehend (ohne echte Chipfirmen an der Börse). Entscheidungen ohne Rückfrage getroffen: abstrakte Sparte, dritter Reiter „Halbleiter“, eigene Chips nur in den Mod-Daten.
Version 1.2.0 (29.11.): Balancing-Durchsicht (Ziel: realistisch, auf Dauer weder zu schwer noch zu leicht) und bessere Eingliederung: aufklappbare Aufschlüsselung von „Sonstiges“ in den Bilanzfenstern, Mod-Buchungen in den passenden Spielzeilen.
**Der Mod soll auf Deutsch sein.**

## Umgebung
- Linux (CachyOS), Steam/Proton. Spiel: `~/.local/share/Steam/steamapps/common/Mad Games Tycoon 2`
- BepInEx 5.4.23.6, Unity 2022.3.2 (Mono), .NET SDK 10 (Build-Ziel net472)
- **Realism Mod installiert** (aus `~/Dokumente/Realism Mod - Windows.rar`). Er ersetzt Assembly-CSharp(-firstpass).dll und sharedassets1/2.assets und bringt `RealismMod/` sowie `RealismMod.resource` mit.
  Die Vanilla-Originale liegen bitgenau in `Mad Games Tycoon 2/_Backup_Vanilla/`. Die Realism-Assets sind ID-kompatibel (7.915 GameObjects und 951 Sprites identisch).
- Der alte eigene Mod `MGT2Auftragsmod.dll` (F8/F9) wurde nach `BepInEx/plugins_deaktiviert/` verschoben.
- Spielsprache des Nutzers: Englisch. Die Mod-Config steht auf `Sprache = Deutsch` (`BepInEx/config/de.mgt2.realwirtschaft.cfg`, CRLF-Zeilenenden).

## Projekt
Quellcode: `~/Dokumente/MGT2-Mods/MGT2_Realwirtschaft/` (seit 27.11. dauerhaft gesichert). Build: `dotnet build -c Release` → `bin/Release/net472/MGT2Realwirtschaft.dll` → nach `BepInEx/plugins/` kopieren.
Rund 27.100 Zeilen C# (Version 1.7.0). Alle Texte laufen über `Loc.T("Deutsch", "English")`.

| Datei | Inhalt |
|---|---|
| `src/Plugin.cs` | BepInEx-Plugin, Patchen pro Klasse mit try/catch, Config (`Cfg`) |
| `src/Core/G.cs` | Spielzugriff, Zeit (`G.Now` = absoluter Wochenindex), Geldformat, Buchungen (`Book`-Enum: Ausgaben 40–49, Einnahmen 90–99) |
| `src/Core/ModData.cs` | Komplettes Datenmodell (`ModState`, `Company`, `Ceo`, `Order`, `FundingRound`, `Contract`, `PassDeal`, `CatalogEntry`, `TaxState`, `PersonnelState` …), `ModState.X` verweist auf die Erweiterung |
| `src/Core/ModData2.cs` | `ExtState` (Version 1.1): Konjunktur, Guidance, Rating/Anleihen, Vorstand, Standorte, Kampagnen, Publishing-Deals, Abodienste, Plattform-Deals, Seasons, Jugendschutz, Beteiligungsprogramm, Remote, Entlassungen, Klagen, Rankings, Jahresberichte. Neue Felder immer mit Standardwert (alte Spielstände bleiben ladbar) |
| `src/Core/State.cs` | Speichern/Laden als JSON pro Slot: `persistentDataPath/Realwirtschaft/savegameN.json` |
| `src/Core/Sim.cs` | Taktgeber Woche/Monat/Jahr, `EnsureInit` (Weltaufbau im ersten Frame im Spiel), `Runtime.Update` |
| `src/Core/Hooks.cs` | Harmony-Patches der ersten Ausbaustufe (21) |
| `src/Core/ModData3.cs` | `ChipState` (in `ExtState.Chip`): Sparte, `ChipDesign`, `Fab`, `ChipContract`, `OwnConsoleChip`, `ChipLicense` |
| `src/Systems/ChipTech.cs` | Knoten und Einführungsjahre, Waferpreise, Fehlerdichte und Ausbeute (Poisson), Chipfläche, Entwurfskosten, Fabrikkosten, Marktspitze (Moore), Marktgrößen und Durchschnittspreise, Krisen, historische Konsolen-Lieferanten, Spitzenmodell aus `hardware`-Arrays |
| `src/Systems/Chips.cs` | Sparte, Entwürfe (Tape-out/Respin), Produktion je Woche (Kapazität: Verträge vor eigenen Konsolen vor PC-Markt), Fabrikbau/-betrieb/Ausgliederung/Stilllegung, Ausschreibungen für NPC-Konsolen, Lizenzen, Patente, Ereignisse, `AssetValue` für die Bewertung, `AdjustProductionCost` |
| `src/UI/ChipWindow.cs` | Fenster mit Gründung, Übersicht, Chips, Neuer Entwurf (Live-Prognose), Fertigung, Absatz & Konsolen, Lizenzen |
| `src/Core/ModData4.cs` | `OutState` (in `ExtState.Out`): `Vendor`, `OutJob`, `HostingContract`, `LiveOpsDeal`, `SubHelp`, `IpCommission` (mit `Order` als Spezifikation), Ausgabenstatistik |
| `src/Systems/Outsource.cs` | Dienstleister-Markt (24 Standorte, Qualitätsrückstand neuer Standorte, jährliche Erneuerung), Arbeitspakete über die Spielmenüs (`GetCosts`, `pointsInPercent`), Flags `grafikStudio`/`soundStudio`/`motionCaptureStudio`/`gameplayStudio`, Nacharbeit/Verzug, Server-Miete (Kapazität im privaten Feld `roomScript.serverplatz` des angebundenen Serverraums), Live-Betrieb (`AddMMOInteresse`/`AddF2PInteresse`), Tochter-Hilfe (`devPoints`/`devPoints_Gesamt`) |
| `src/Systems/Commissions.cs` | IP-Aufträge an NPC-Studios: Spielobjekt über `Subsidiaries.BuildGame` mit `ownerID` = Spieler, Raten, Meilensteine, Insolvenz/Übergabe, Veröffentlichung über `Menu_Packung` (wie `Menu_Dev_TochterfirmaGameComplete`, `pubOffer`, Garantiesumme = gezahlte Vorschüsse), Lizenzmodell über `SetGameOnMarket`, Tantiemen mit Recoup |
| `src/Core/Hooks3.cs` | `ReleaseGameInDevelopment` (beauftragte Spiele kurz als „im Handel“ markieren), `FindGameInDevelopment` (beauftragtes Spiel ausblenden), `roomScript.UpdateListInventar` (Mietkapazität nach Neuzählung wieder einrechnen, nur äußerster Aufruf) |
| `src/UI/OutsourceWindow.cs` | Fenster Auslagerung: Übersicht, Dienstleister, Aufträge, Server & Live, Tochterstudios, IP-Aufträge (mit Wertungsbonus), Support & Shop, Marketing, Alle Verträge |
| `src/Core/ModData5.cs` | `ServiceContract` (in `OutState.Services`) und `IndustryState` (in `ExtState.Ind`): Stores, `OwnStore`, `GameStore`, Ankündigungen, Messen, Awards, Streamer, Auktionen, Wertungsklauseln |
| `src/Systems/OutServices.cs` | Support (zieht `mainScript.anrufe` ab), Agentur-Kampagnen (Preise/Hype aus `Menu_Marketing_GameKampagne`, `uiObjects[89]`), Merchandising (Hook nach `gameScript.SellMerchandise`, Fanshop-Menü `uiObjects[367]`), Pause/Kapazität/Kündigung |
| `src/Systems/Stores.cs` | Store-Definitionen und Marktanteile, Gebühren beim Verkauf (Hook um `SellGame`: Zuwachs von `sellsTotalOnline`/`umsatzInApp`), Exklusivdeals mit Garantie/Recoup, eigener Store, Eingliederung Steam → Valve, `TakeUnclaimed` für Vertragsanteile |
| `src/Systems/Fairs.cs` | Messe- und Showcase-Kalender je Jahr, Ankündigungen (`gameScript.angekuendigt`), NPC-Ankündigungen bündeln (`publisherScript.NewsAnkuendigung`), Teaser-Regel, Umbenennen der Spieltexte |
| `src/Systems/Awards.cs` | Verleihung im Dezember mit bis zu 28 Kategorien, Wirkung auf Fans/Hype/Ansehen, Zähler und `AddAwards` des Spiels |
| `src/Systems/Streamers.cs` | Streamer-Szene ab 2011, Nachfragefaktor, Keys, Sponsoring, Creator-Programm |
| `src/Systems/Auctions.cs` | `CloseNpcStudio` abfangen, Aufschub/Sanierung/Übernahme/Versteigerung, Lose mit Bietern, Zuschlag |
| `src/Systems/ReviewBonus.cs` | Wertungsklauseln (Partner zahlt bzw. du zahlst), Auswertung nach Release |
| `src/Core/Hooks4.cs` | 11 Patches der Version 1.5 (Stores, Merch, Messe, Awards, Ankündigungen, Teaser, Texte, Firmenschließung) |
| `src/UI/IndustryWindow.cs` | Fenster Branche: PC-Stores, Meine Spiele, Eigener Store, Messen, Awards, Streamer, Insolvenzen, Wertungsboni |
| `src/Core/Feat.cs` | Features je Spielstand (1.6): `BOpt`/`FOpt` um die Config-Einträge, Auswahl im Menü „Neues Spiel“ (`PendingB/F`), `Snapshot` schreibt `ModState.FeatB/FeatF` fest, Namen und Gruppen für die Anzeige |
| `src/Core/Hooks5.cs` | 3 Patches der Version 1.6: Knopf „Features“ in `Menu_NewGameSettings.OnEnable`, Abbrechen und OK |
| `src/UI/FeatureWindow.cs` | Fenster der Features (vor dem Start editierbar, im Spiel nur Ansicht) |
| `src/Systems/Departments.cs` + `src/UI/DeptWindow.cs` | Konzern-Marketing und Rechtsabteilung (`ExtState.Dept`), Wirkungen in Legal, Catalog/Reputation, Awards, Auctions, Streamers, Fairs, OutServices, Stores |
| `src/Core/RealStreamers.cs` | Echte Creator: Land, Stil, Start- und Spitzenjahr, Reichweite, Plattform; Reichweitenkurve |
| `src/Core/EsportData.cs` + `src/Core/ModData6.cs` | E-Sport: echte Organisationen und Veranstalter mit Jahren, Meilensteine, Namenspools; Datenmodell `EsportState` (in `ExtState.Es`) |
| `src/Systems/Esports.cs` | E-Sport: Weltmarkt/Publikum, Eignung je Spiel (Genre, Features 9/21/23/27/31/79/84, Wertung, Spieler, Alter), Turniere, Ligen, Lizenzen, Szene, eigene Organisation, Nachfrage, Award „Bestes E-Sport-Team“; Einnahmen über `Book.Esports` (87) |
| `src/UI/EsportWindow.cs` | Fenster E-Sport: Übersicht, Turniere, Ligen, Szene & Lizenzen, Eigenes Team |
| `src/Systems/Brands.cs` | Markenreservierung (1.7): liest `RealismMod/Text/DATA/NpcIPs.txt` (UTF-16, Tags `<Р…>`, `<G…>`, `<Y>` …), Prefix auf `textScript.GetRandomNpcIP`/`GetRandomNpcGame` markiert reservierte Namen als belegt (`npcIPsInUse`/`npcGameNameInUse`), Freigabe, Erinnerung im Erscheinungsjahr; Auswahl in `Feat.PendingIps` → `ModState.ReservedIps` |
| `src/Core/ModData7.cs` | `MediaState` (in `ExtState.Media`): `Adaptation`, `GameReview`, `EarlyAccess`, `Convention`, KI-Stufe |
| `src/Systems/Adaptations.cs` | Verfilmungen: Partner mit Jahren, Formate, Marken-Score, Vorschlag → Antwort nach 6 Wochen (Entscheidung `adapt_offer`), Angebote, Produktion, Qualität nach Ära, Einspielergebnis/Staffeln, Wirkung auf IP-Punkte, Nachfrage (`IpBoostF`), Katalog, Hype, Fans |
| `src/Systems/Reviews.cs` | Embargo, Spielerwertung beim Release (Hook in `Market.OnRelease`), Review-Bombing, Nachfrage, Rückerstattungen, Early Access (Verkäufe über `EarnGame(…, 3)`, Store-Anteil, Feedback auf `points_*`, Stimmung) |
| `src/Systems/AiTools.cs` | KI-Stufen, Tempo über `devPoints`/`devPoints_Gesamt` (wie Tochter-Hilfe), Bugs, Lizenzen, Gegenwind, Aufdeckung, Streik der Synchronsprecher (`ai_strike`) |
| `src/Systems/Conventions.cs` | Fan-Convention: Städte, Hallen, Programm, Ankündigungen über `Fairs.Announce`, Prognose, Ergebnis (Einnahmen über `Book.Events` = 88) |
| `src/UI/MediaWindow.cs` | Fenster Medien & Fans: Verfilmungen, Reviews & Early Access, KI-Werkzeuge, Fan-Convention |
| `src/Core/FinDetail.cs` | Unterposten aller Mod-Buchungen (`G.Pay/Earn(..., detail)`), Zuordnung zu Spielzeilen (`DefaultRow`, `RowOverride`), Rollen mit `ResetMonatsbilanz`/`ResetJahresbilanz`, `FoldInto` für die Bilanzanzeige |
| `src/UI/FinancePanel.cs` | Klickfläche „Sonstiges [+]“ in Monats-/Jahresbilanz und Jahresabschluss, aufklappbares Seitenfenster mit Unterposten |
| `src/Core/Hooks2.cs` | Transpiler auf `gameScript.SellGame` (hängt an das erste `ldc.r4 0.07` den Faktor `Macro.SellFactor` an, warnt im Log, wenn die Stelle fehlt), Bürokosten-Faktor auf `objectScript.Monatskosten`, Abfindung bei `characterScript.Entlassen` |
| `src/Core/Econ.cs` | Inflation, Lohnindex, AAA-Budget- und Zeit-Richtwerte, Preise, KGV, historische Börsenphasen, Steuersätze je Land |
| `src/Core/RealData.cs` | Echte CEOs mit Amtszeiten und Skills, IPO-Jahre, historische Übernahmen und Pleiten, Namen, Fonds |
| `src/Core/News.cs` | Nachrichtenarchiv, Entscheidungen (Typ-Schlüssel und Handler-Registry) |
| `src/Systems/Market.cs` + `Trading.cs` | Schattenbilanzen, Bewertung, Kurse, Releases/Quartale/Dividenden, Handel, Schwellen, Pflichtangebot, Tender, Squeeze-out, Hauptversammlung |
| `src/Systems/Ceos.cs` | CEO-Zuweisung, Nachfolge, Druck, Kandidaten, CEO-Einfluss auf NPC-Spiele |
| `src/Systems/OwnCorp.cs` | Eigener Börsengang, Quartalszahlen, Dividenden, Rückkauf, Kapitalerhöhung, Delisting, Hauptversammlung, Aktivisten |
| `src/Systems/Subsidiaries.cs` | Auftragssystem, Spielerzeugung per Reflection auf private publisherScript-Methoden, Qualitätsmodell, Meilensteine, Ereignisse |
| `src/Systems/Funding.cs` | Finanzierungsrunden (Spieler und NPC), Verträge, Umsatzbeteiligung, Darlehen, Exit-Wünsche |
| `src/Systems/PassDeals.cs` | Gamepass-Lizenzen, Attraktivität, Abo-Effekt |
| `src/Systems/Catalog.cs` | Katalog/Backlist, Preisstufen, Sales, Comeback-Updates, Shitstorm, `Reputation` |
| `src/Systems/Taxes.cs` | Steuern, Vorauszahlungen, Jahresabrechnung (im Januar aus `finanzenJahrLast`), Holding, Prüfung, Förderung |
| `src/Systems/Staff.cs` | Gehaltsniveau, Tarif, Streik, Gehaltsverzicht, Besserungsschein, Boni, Kurzarbeit |
| `src/Systems/Macro.cs` | Konjunktur (historische Phasen bis 2025, danach Zyklen) und Nachfragefaktoren pro Spiel (`Mul`, `RebuildMods` am Ende jedes Wochentakts) |
| `src/Systems/Guidance.cs` | Jahresprognose, Gewinnwarnung, Anhebung, Glaubwürdigkeit |
| `src/Systems/Credit.cs` | Kreditrating (22 Stufen, Spreads), Anleihen (Ausgabe, Kupon, Kündigung, Fälligkeit, Ausfall), NPC-Ratings |
| `src/Systems/Board.cs` | Vorstand CFO/CTO/CMO/COO, Gehälter, Abfindung, Abwerben in beide Richtungen |
| `src/Systems/Workforce.cs` | Abfindung je Land, Entlassungswellen, Remote-Arbeit, Mitarbeiteraktien/VSOP |
| `src/Systems/Studios.cs` | 38 echte Standorte mit Lohnniveau und Förderungen, Studiogründung als Tochterfirma |
| `src/Systems/Calendar.cs` | Releasekalender, Kannibalisierung, Verschieben |
| `src/Systems/ProjectFinance.cs` | Crowdfunding und Publishing-Vorschuss (Recoup) |
| `src/Systems/Platforms.cs` | Konkurrierende Abodienste (`Services`) und Plattform-Deals (`PlatformDeals`) |
| `src/Systems/Seasons.cs` | Seasons/Live-Service für Spiele im Handel und im Katalog |
| `src/Systems/AgeRating.cs` | Jugendschutz je Land und Jahr |
| `src/Systems/Legal.cs` | Rechtsstreitigkeiten |
| `src/Systems/Rivals.cs` | NPC-Übernahmen ab 2026, Bietergefechte, Kaufangebote für Töchter |
| `src/Systems/Ranking.cs` | Branchenranking und Jahresbericht (setzt auch die Vorjahresumsätze für Bewertung und Prognose) |
| `src/UI/UiKit.cs` | Klont Original-UI-Vorlagen (Fenster, Tabs, Buttons, Dropdown, Input, Slider, Toggle, Zeilen, Scroll, Balken) und entfernt Spiellogik (`Strip`); Liniendiagramm |
| `src/UI/Windows.cs` | `ModWindow`-Basis (Rahmen, Tabs, `Notify`, `Result`), Fensterverwaltung, `EventDialog` |
| `src/UI/MainBar.cs` | Neue Reiter neben „Statistics“ (Klon von ButtonStatistics samt Dropdown): Börse & Finanzen, Konzern, Halbleiter, Auslagerung |
| `src/UI/*.cs` | Fenster: Stock (Markt/Depot/Meine Firma/CEOs/News), CompanyDetail, Subs + Order, Funding, Pass, Catalog, Tax, Staff |
| `src/UI/ExtWindows1.cs` / `ExtWindows2.cs` | Neue Fenster: Kapitalmarkt, Projektfinanzierung, Ranking, Vorstand bzw. Studios, Kalender, Plattformen, Seasons, Belegschaft, Recht |
| `KONZEPT_HALBLEITER.md` | Konzept „Chip- und Hardwarehersteller“ (Wunsch des Nutzers) mit Spielcode-Ansatzpunkten, Phasen 1–3, noch nicht umgesetzt |
| `IDEEN.md` | Weitere Feature-Ideen mit empfohlener Reihenfolge, noch nicht umgesetzt |

**Versionsverwaltung**: Git-Repository in diesem Ordner (Branch `main`, `bin/` und `obj/` ignoriert, lokale Identität `legionl <legionl@localhost>`, Remote `origin` = öffentliches Repo https://github.com/Legionn7str/MGT2-Realwirtschaft, Anmeldung über `gh` mit HTTPS). Der Ordner `../Referenz/` mit dem dekompilierten Spielcode liegt bewusst **außerhalb** des Repos, damit er nie versehentlich veröffentlicht wird.

## Wichtige Erkenntnisse aus dem Spielcode (für Korrekturen)
- **Zeit**: 48 Wochen pro Jahr. `mainScript.WochenUpdates` erhöht `week` (2–5), bei `week>=5` folgt `MonatlicheUpdates` (setzt `week=1`, `month++`). Deshalb gilt `G.Week = clamp(week-1, 1, 4)`.
- **Gehälter** werden *während* `MonatlicheUpdates` gebucht. Monats- und Jahreswerte deshalb im Postfix aus `finanzenMonatLast`/`finanzenJahrLast` lesen.
- **Finanzen**: `finanzenMonat/Jahr[100]`, Index 0–49 Ausgaben, 50–99 Einnahmen. Das Spiel nutzt 0–18 und 50–62. Zeilen der Bilanz (Text-ID): 0 Baukosten (707), 1 Inventar (708), 2 Entwicklung (19), 3 Forschung (20), 4 Mitarbeiter (117), 5 Marketing (747), 12 Produktion (530), 17 Server (531), 13/14 Konsolen, 18 Fördermittel (2382), 6 Third Party (709), 7 Lizenzen (570), 15 Merchandise, 8 Vertragsstrafen (710), 10 Immobilien (211), 11 Monatliche Zinsen (734), 16 Tochterfirmen (1923), 9 Sonstiges (163); Einnahmen 50 Spiele, 57 Abos, 58 In-App, 62 Game Pass, 51 Engine, 52/53 Aufträge, 59 Konsolen, 54 Inventar, 55 Lizenzen, 60 Merch, 61 Töchter, 56 Sonstiges. `mainScript.Pay(what)`/`Earn(what)` bilden Codes auf diese Zeilen ab (Tabelle in `FinDetail`). Die Bilanzfenster bauen ihre Zeilen als einen Text (`uiObjects[0]` Beschriftungen, `[1]`/`[3]` Werte). Texte stehen zeilenweise in `Extern/Text/GE/Text_GE.txt` (ID = Zeilennummer − 1).
- **NPC-Firmen** (`publisherScript`) haben kein Geld. `firmenwert`/`GetFirmenwert()` ist der Kaufpreis im Spiel. Tochterfirma: `ownerID == myID`, Verwaltungskosten pro Monat bleiben.
- **NPC-Spiele** entstehen in `publisherScript.CreateNewGame2` (wöchentlich). Unser Prefix blockiert kontrollierte Töchter. Freigabe über das private `ReleaseGameInDevelopment` (öffnet `Menu_Dev_TochterfirmaGameComplete`).
- **Wertung**: `gameScript.CalcReview` – Kategorie = Punkte / (14000·ReviewCurve/100) für NPC. Prognose über `CalcReview(true)` + `ClearReview()`.
- **Verkauf**: `gameScript.SellGame` – Nachfrage sinkt quadratisch, bei 0 folgt `RemoveFromMarket` (unser Hook schickt das Spiel in den Katalog).
- **Gamepass**: nur eigene IPs (`CanBeInGamePass`, unser Postfix erlaubt lizenzierte Spiele). Abos über `VerteileAbosAufServer`.
- **Konsolen**: `platformScript.GetAktuellProductionsCosts()` (Stückkosten, Grenzen 59–2000; unser Postfix zieht die Chip-Ersparnis ab), `SellPlayer` bucht `units × Kosten` (Pay 23) und `units × verkaufspreis` (Earn 9). NPC-Konsolen erhöhen `units` in `SellNPC`. Komponenten: `component_cpu/gfx/…` (Index in `hardware`). Release: `date_year/date_month`, vorher `isUnlocked == false`. `GetManufacturer()`, `OwnerIsNPC()`.
- **Hardware-Liste**: `mainScript.hardware_` mit `hardware_TYP` (0 CPU, 1 GPU, 4 Sound …), `hardware_TECH`, `hardware_DATE_YEAR/MONTH`, `GetName(i)`.
- **Bilanz-Indizes der Chipsparte**: Ausgaben 30–36, Einnahmen 80–83 (vom Spiel ungenutzt), eingeordnet über `FinDetail.DefaultRow`. `G.BookNonCash` bucht Abschreibungen ohne Geldfluss, Fabrikbau läuft über `G.CapitalFlow`.
- **Bilanz-Indizes der Auslagerung**: Ausgaben 37 (Entwicklung), 38 (Serverkosten), 39 (ThirdParty-Produkte), Einnahmen 84 (Lizenzen), 85 (Sonstiges). Tochter-Hilfe läuft wie Auftragsbudgets über `Pay(29)` → Tochterfirmen.
- **Räume des Spiels**: Grafik `uiObjects[174]` (`Menu_GFX_GrafikVerbessern`), Sound 176, Mocap 178, QA-Gameplay 172; je 6 Pakete mit `costs[]`, `pointsInPercent[]` (Arbeitseinheiten = `GetGesamtDevPoints() × Anteil`), `GetCosts(i, spiel)`. Paket 5 bei Grafik braucht Gameplay-Feature 40, bei Sound 41. Fehlende Pakete senken die Wertung (Grafik ab 1982, Sound ab 1985 doppelt, Mocap mit `unlock_.Get(8)`, Gameplay ab 1979). Ein Mitarbeiter bringt je Einheit `Random(0,1; Skill·0,1) × Ausstattung`.
- **Server**: 1 Platz = 1 Abonnent. `games.freeServerPlatz` wird wöchentlich aus den Räumen (Typ 15) summiert; volle Server: MMO-Neukunden ×0,05 und überzählige Abos fallen weg. `serverplatz` wird nicht gespeichert, sondern beim Laden über `UpdateListInventar` neu gezählt.
- **Publisher-Angebote**: `pubOffer`, `pubAngebot_Garantiesumme`, `pubAngebot_Gewinnbeteiligung × VerhandlungProzent` (Auszahlung über `Pay(26)` → Sonstiges). Veröffentlichen eines Fremdspiels: `Menu_Packung.Init(spiel, null, true, true)` → `Menu_ReleaseDate` setzt den Publisher und `SetOnMarket`.
- **Bewertung** (`Market.OperatingValue`): normalisierter Gewinn (TTM/Vorjahr/12 % Marge), KGV 5–40, EV/Umsatz 0,25–6, Pipeline ×0,3, IP höchstens 1,5× Umsatz. Jährlicher Log-Eintrag „Bewertungs-Check“.
- **Altersfreigabe**: `usk` 0–5 (5 = drastisch). `portExist[0]` PC-Port, `[1]` Handy, `[2]` Arcade. `CalcReview` bricht ab, wenn `reviewTotal > 0` (GOTY übernimmt die Wertung). `publisher_` in `mainScript` ist privat (Traverse).
- **UI**: Menüs sind direkte Kinder von `CanvasInGameMenu` (`GUI_Main`, `uiObjects[]`). Untere Leiste: `GUI_Main.guiMainButtons_` (HorizontalLayoutGroup). `setText` überschreibt Texte (wird entfernt), Tooltip-Komponente `tooltip.c`.
- Szenendaten wurden mit UnityPy ausgelesen (level2 = Spielszene, Prefabs in sharedassets2). Dekompilieren: `ilspycmd -p -o <ziel> -r <Managed> <Assembly-CSharp.dll>` (Rollforward: `DOTNET_ROLL_FORWARD=Major`).
- **Referenzmaterial** liegt in `~/Dokumente/MGT2-Mods/Referenz/`: `Spielcode_Realism/` und `Spielcode_Vanilla/` (dekompiliertes Assembly-CSharp), `UI-Szene/` (UI-Baum `tree_canvas.txt` samt JSON-Rohdaten, `prefabs.txt`, `sprites.txt`) und `Skripte/` (UnityPy-Auswerteskripte). Nicht mitgesichert, weil jederzeit neu installierbar: ilspycmd (`dotnet tool install --tool-path <ordner> ilspycmd`) und die Python-venv mit UnityPy (`pip install UnityPy`).

## Status
- **Version 1.7.0** (29.11.): Markenreservierung, Verfilmungen und Serien (mit eigenen Vorschlägen), Reviews/Embargo/Spielerwertungen/Rückerstattungen/Early Access, KI-Werkzeuge, Fan-Convention, Reiter „Medien & Fans“. Build mit 0 Fehlern und 0 Warnungen, **im Spiel noch nicht getestet**. Erwartet im Log: 46 Patches aktiv; beim Start eines neuen Spiels mit Reservierungen die Zeilen „Markenreservierung: … für dich reserviert“ und „… für NPC-Firmen gesperrt“. Steuern: alle neuen Geldflüsse über `G.Pay/Earn/EarnGame` (Lizenzen 84, Convention 88, Rückerstattungen und Convention-Kosten unter Marketing & Support, KI-Lizenzen unter Entwicklung).
- **Version 1.6.1** (29.11.): Ligen ohne Ablaufdatum (mehrere Disziplinen, Titelwechsel per Entscheidung `es_migrate`, Tradition, Nachrücker, neue Organisationen ab 2026 in `EsportState.NewOrgs`/`EsportData.Extra`), Katalogspiele gelten im E-Sport als verfügbar (`Esports.Available`), straffreies Erhöhen von Liga-Budget, Teamunterstützung, Preisgeld, Spielergehältern und Turnierpreisgeld. Build mit 0 Fehlern, **im Spiel noch nicht getestet**.
- **Version 1.6.0** (29.11.): Kostendeckel, Layout-Reparatur (`UiKit.ScrollCol`, Labels ohne Vorzugsbreite), eigener Store mit vielen Einstellungen, Mindestwertung bei IP-Aufträgen, Konzernabteilungen, echte Streamer, E-Sport, Features je Spielstand. Build mit 0 Fehlern und 0 Warnungen, **im Spiel noch nicht getestet**. Erwartet im Log: 44 Patches aktiv und beim Laden/Starten eine Zeile „Features für diesen Spielstand festgeschrieben …“. Steuern: alle neuen Geldflüsse über `G.Pay/Earn/PayGame/EarnGame` (E-Sport-Einnahmen in Index 87, Ausgaben über Marketing & Support bzw. `MiscExpense`/`Severance`), also im Gewinn vor Steuern.
- **Version 1.5.0** (29.11.): Auslagerung Teil 2 und Branche. Build mit 0 Fehlern und 0 Warnungen, **im Spiel noch nicht getestet**. Erwartet im Log: 41 Patches aktiv. Steuern geprüft: Alle neuen Geldflüsse laufen über `G.Pay/Earn/PayGame/EarnGame` und damit über `finanzenJahr` (0–49 Ausgaben, 50–99 Einnahmen), also in den Gewinn vor Steuern; Store-Gebühren als Ausgabe (Nettoerlös versteuert), Exklusiv-Garantie beim Eingang als Einnahme und danach per „store.recoup“ verrechnet, Konsolengebühr nur auf fremden Konsolen. Vanilla zieht bei Eigenveröffentlichung keine Plattformgebühr ab (`SellGame` bucht `Earn(…, 3)` brutto) – keine Doppelbelastung.
- **Version 1.4.0** (29.11.): Auslagerung. Build mit 0 Fehlern und 0 Warnungen, **im Spiel noch nicht getestet**. Erwartet im Log: 30 Patches aktiv. Beim Start jedes Auftrags steht eine Zeile „[Auslagerung] …“ mit Sachkosten, Preis, Arbeitseinheiten und den Punkten des Spiels im Log: damit lassen sich Preise und Punkte nach dem ersten Test kalibrieren (die `costs[]`/`pointsInPercent[]` der Spielmenüs liegen nur in den Szenendaten). Nebenbei behoben: `Chips.AfterLoad` lief beim Laden eines Spielstands nicht (Konsolen-Ersparnis erst nach dem nächsten Takt).
- **Version 1.3.0** (29.11.): Halbleitersparte. Build ohne Fehler, DLL installiert, **im Spiel noch nicht getestet**. Erwartet im Log: 27 Patches aktiv. Stückkosten und Margen außerhalb des Spiels nachgerechnet (Bruttomargen 40–74 % am Marktpreis, neuester Knoten weniger profitabel als der vorletzte).
- **Version 1.2.0** (29.11.): Balancing-Patch und aufklappbare Bilanz-Aufschlüsselung. Build ohne Fehler, DLL installiert, **im Spiel noch nicht getestet** (die Klickfläche über „Sonstiges“ wird aus den Zeilen des Textgenerators berechnet, Position im Spiel prüfen). Erwartet im Log: 26 Patches aktiv.
- **Version 1.1.0** (27.11., abends): alle Wünsche der zweiten Ausbaustufe umgesetzt, Build mit 0 Fehlern und 0 Warnungen, DLL bei geschlossenem Spiel installiert. **Im Spiel noch nicht getestet.** Erwartet im Log: 24 Patches aktiv, Zeilen „Bewertungs-Check“ zum Jahreswechsel, keine Warnung zum SellGame-Faktor.
- Kompiliert ohne Fehler. Alle Hook-Ziele existieren in Vanilla und Realism.
- **Erster Spielstart (Log)**: 21 Patches aktiv, 0 fehlgeschlagen, UI-Vorlagen alle gefunden, Reiter eingefügt, Welt aufgebaut (126 Firmen, 125 CEOs, 582 Katalogspiele), keine Exceptions.
- Wie die Fenster tatsächlich aussehen, ist **noch nicht geprüft**. Screenshots vom Nutzer stehen aus.

## Offene Punkte / mögliche nächste Schritte
- Rückmeldung des Nutzers zum Aussehen der Fenster und zum Balancing einarbeiten.
- Lohnindex (Standard 0,45) und Steuern verändern bestehende Spielstände spürbar. Ggf. nachjustieren.
- Version 1.1.0 im Spiel testen: neue Menüpunkte (Börse & Finanzen 10, Konzern 11), Auftragsformular mit neuen Arten und Co-Development, Konjunkturfaktor in den Verkäufen, Bewertungs-Check im Log.
- Version 1.4.0 im Spiel testen: Reiter „Auslagerung“, ein Grafik- und ein QA-Auftrag an einem Spiel in Entwicklung (Punkte und Pakete im Grafikraum prüfen), Server mieten mit Serverraum, IP-Auftrag im Publisher-Modell bis zur Veröffentlichung (Verpackungsdialog).
- Version 1.6.0 im Spiel testen: Knopf „Realwirtschaft-Features“ im Menü „Neues Spiel“ (Position in der Titelleiste prüfen), Reiter „E-Sport“, Streamer-Liste mit echten Namen, Konzernabteilungen, Mindestwertung bei einem IP-Auftrag, Fenster auf Überlauf prüfen (vor allem Server & Live und Übersicht der Auslagerung).
- Version 1.5.0 im Spiel testen: Reiter „Branche“ (Stores, eigener Store, Messen, Awards im Dezember, Streamer ab 2011, Insolvenzen), Auslagerung „Support & Shop“, „Marketing“, „Alle Verträge“; prüfen, dass Steam beim Laden in Valve eingegliedert wird, dass die Messe im Sommer und die Awards im Dezember statt der Mad-Games-Varianten laufen und dass Store-Gebühren in der Bilanz unter Produktionskosten stehen.
- Halbleiter offen: echte Chipfirmen (Intel, AMD, NVIDIA, TSMC …) als handelbare Firmen an der Börse, Hardware-Labor im Studio als Bonus.
- Version 1.7.0 im Spiel testen: Reiter „Marken reservieren“ im Menü „Neues Spiel“ (Liste lädt, Reservierung greift: Marke taucht nicht bei NPC-Firmen auf), Reiter „Medien & Fans“, Verfilmungs-Vorschlag bis zur Antwort, Early Access an einem eigenen PC-Spiel, Spielerwertung nach einem Release, Convention-Prognose und Ergebnis.
- Später: feindliche Übernahme gegen den Spieler, Leerverkäufe, Tooltips/Hilfe.
- Behoben (27.11., 17:32): Im Lade-/Neues-Spiel-Menü ist `uiObjects[151]` (Startmenü) schon aus, deshalb baute `Runtime.Update` per `State.Ensure()` eine leere Welt („1 Firmen“). Jetzt entsteht der Zustand nur noch über `savegameScript.Load`, `mainScript.InitNewGame` (nur aus `Menu_NewGameSettings` aufgerufen) oder den ersten Wochentakt.
- Zweiter Testlauf (17:11–17:31): Slot 3 ohne Mod-Daten geladen (100 Firmen), danach neues Spiel (110 Firmen). Keine Fehler im Log.
