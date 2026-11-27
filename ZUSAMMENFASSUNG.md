# Zusammenfassung – Realwirtschaft-Mod für Mad Games Tycoon 2 (Stand 27.11.2026)

## Ziel (Wünsche des Nutzers)
Großer Mod, der die Sandbox realistischer macht. Die UI soll sich nahtlos ins Spiel einfügen, **ohne F-Tasten**, als neue Reiter in der unteren Leiste.
Gewünscht: Aktiensystem mit Graphen, Beteiligungen, CEOs (echte Personen) und Abwahl durch Aktionäre, Tochterfirmen nur auf Auftrag (Genre, Thema, Größe, Zeit, Budget, Marketing, Prognose, Qualitätsmodell), Finanzierungsrunden in beide Richtungen, besserer Gamepass (Fremdspiele lizenzieren), Katalog statt Marktende inklusive Comeback-Updates und Konsequenzen schlechter Releases, Steuersystem, Tarifverträge, Gehaltsverzicht und Boni.
Kosten sollen sich realistisch über die Jahre entwickeln.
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
Rund 8.800 Zeilen C#. Alle Texte laufen über `Loc.T("Deutsch", "English")`.

| Datei | Inhalt |
|---|---|
| `src/Plugin.cs` | BepInEx-Plugin, Patchen pro Klasse mit try/catch, Config (`Cfg`) |
| `src/Core/G.cs` | Spielzugriff, Zeit (`G.Now` = absoluter Wochenindex), Geldformat, Buchungen (`Book`-Enum: Ausgaben 40–49, Einnahmen 90–99) |
| `src/Core/ModData.cs` | Komplettes Datenmodell (`ModState`, `Company`, `Ceo`, `Order`, `FundingRound`, `Contract`, `PassDeal`, `CatalogEntry`, `TaxState`, `PersonnelState` …) |
| `src/Core/State.cs` | Speichern/Laden als JSON pro Slot: `persistentDataPath/Realwirtschaft/savegameN.json` |
| `src/Core/Sim.cs` | Taktgeber Woche/Monat/Jahr, `EnsureInit` (Weltaufbau im ersten Frame im Spiel), `Runtime.Update` |
| `src/Core/Hooks.cs` | Alle Harmony-Patches (21) |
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
| `src/UI/UiKit.cs` | Klont Original-UI-Vorlagen (Fenster, Tabs, Buttons, Dropdown, Input, Slider, Toggle, Zeilen, Scroll, Balken) und entfernt Spiellogik (`Strip`); Liniendiagramm |
| `src/UI/Windows.cs` | `ModWindow`-Basis (Rahmen, Tabs, `Notify`, `Result`), Fensterverwaltung, `EventDialog` |
| `src/UI/MainBar.cs` | Zwei neue Reiter neben „Statistics“ (Klon von ButtonStatistics samt Dropdown) |
| `src/UI/*.cs` | Fenster: Stock (Markt/Depot/Meine Firma/CEOs/News), CompanyDetail, Subs + Order, Funding, Pass, Catalog, Tax, Staff |
| `KONZEPT_HALBLEITER.md` | Konzept „Chip- und Hardwarehersteller“ (Wunsch des Nutzers) mit Spielcode-Ansatzpunkten, Phasen 1–3, noch nicht umgesetzt |
| `IDEEN.md` | Weitere Feature-Ideen mit empfohlener Reihenfolge, noch nicht umgesetzt |

**Versionsverwaltung**: Git-Repository in diesem Ordner (Branch `main`, `bin/` und `obj/` ignoriert, lokale Identität `legionl <legionl@localhost>`, kein Remote). Der Ordner `../Referenz/` mit dem dekompilierten Spielcode liegt bewusst **außerhalb** des Repos, damit er nie versehentlich veröffentlicht wird.

## Wichtige Erkenntnisse aus dem Spielcode (für Korrekturen)
- **Zeit**: 48 Wochen pro Jahr. `mainScript.WochenUpdates` erhöht `week` (2–5), bei `week>=5` folgt `MonatlicheUpdates` (setzt `week=1`, `month++`). Deshalb gilt `G.Week = clamp(week-1, 1, 4)`.
- **Gehälter** werden *während* `MonatlicheUpdates` gebucht. Monats- und Jahreswerte deshalb im Postfix aus `finanzenMonatLast`/`finanzenJahrLast` lesen.
- **Finanzen**: `finanzenMonat/Jahr[100]`, Index 0–49 Ausgaben, 50–99 Einnahmen. Die Mod-Indizes werden in den Bilanzfenstern unter „Sonstiges“ (9/56) eingeblendet.
- **NPC-Firmen** (`publisherScript`) haben kein Geld. `firmenwert`/`GetFirmenwert()` ist der Kaufpreis im Spiel. Tochterfirma: `ownerID == myID`, Verwaltungskosten pro Monat bleiben.
- **NPC-Spiele** entstehen in `publisherScript.CreateNewGame2` (wöchentlich). Unser Prefix blockiert kontrollierte Töchter. Freigabe über das private `ReleaseGameInDevelopment` (öffnet `Menu_Dev_TochterfirmaGameComplete`).
- **Wertung**: `gameScript.CalcReview` – Kategorie = Punkte / (14000·ReviewCurve/100) für NPC. Prognose über `CalcReview(true)` + `ClearReview()`.
- **Verkauf**: `gameScript.SellGame` – Nachfrage sinkt quadratisch, bei 0 folgt `RemoveFromMarket` (unser Hook schickt das Spiel in den Katalog).
- **Gamepass**: nur eigene IPs (`CanBeInGamePass`, unser Postfix erlaubt lizenzierte Spiele). Abos über `VerteileAbosAufServer`.
- **UI**: Menüs sind direkte Kinder von `CanvasInGameMenu` (`GUI_Main`, `uiObjects[]`). Untere Leiste: `GUI_Main.guiMainButtons_` (HorizontalLayoutGroup). `setText` überschreibt Texte (wird entfernt), Tooltip-Komponente `tooltip.c`.
- Szenendaten wurden mit UnityPy ausgelesen (level2 = Spielszene, Prefabs in sharedassets2). Dekompilieren: `ilspycmd -p -o <ziel> -r <Managed> <Assembly-CSharp.dll>` (Rollforward: `DOTNET_ROLL_FORWARD=Major`).
- **Referenzmaterial** liegt in `~/Dokumente/MGT2-Mods/Referenz/`: `Spielcode_Realism/` und `Spielcode_Vanilla/` (dekompiliertes Assembly-CSharp), `UI-Szene/` (UI-Baum `tree_canvas.txt` samt JSON-Rohdaten, `prefabs.txt`, `sprites.txt`) und `Skripte/` (UnityPy-Auswerteskripte). Nicht mitgesichert, weil jederzeit neu installierbar: ilspycmd (`dotnet tool install --tool-path <ordner> ilspycmd`) und die Python-venv mit UnityPy (`pip install UnityPy`).

## Status
- Kompiliert ohne Fehler. Alle Hook-Ziele existieren in Vanilla und Realism.
- **Erster Spielstart (Log)**: 21 Patches aktiv, 0 fehlgeschlagen, UI-Vorlagen alle gefunden, Reiter eingefügt, Welt aufgebaut (126 Firmen, 125 CEOs, 582 Katalogspiele), keine Exceptions.
- Wie die Fenster tatsächlich aussehen, ist **noch nicht geprüft**. Screenshots vom Nutzer stehen aus.

## Offene Punkte / mögliche nächste Schritte
- Rückmeldung des Nutzers zum Aussehen der Fenster und zum Balancing einarbeiten.
- Lohnindex (Standard 0,45) und Steuern verändern bestehende Spielstände spürbar. Ggf. nachjustieren.
- Mögliche Erweiterungen: NPC-Übernahmen nach 2026, weitere Auftragsarten (Add-ons, Ports, GOTY), Tooltips/Hilfe.
- Behoben (27.11., 17:32): Im Lade-/Neues-Spiel-Menü ist `uiObjects[151]` (Startmenü) schon aus, deshalb baute `Runtime.Update` per `State.Ensure()` eine leere Welt („1 Firmen“). Jetzt entsteht der Zustand nur noch über `savegameScript.Load`, `mainScript.InitNewGame` (nur aus `Menu_NewGameSettings` aufgerufen) oder den ersten Wochentakt.
- Zweiter Testlauf (17:11–17:31): Slot 3 ohne Mod-Daten geladen (100 Firmen), danach neues Spiel (110 Firmen). Keine Fehler im Log.
