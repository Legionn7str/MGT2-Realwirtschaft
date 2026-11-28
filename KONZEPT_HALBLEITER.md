# Konzept „Halbleiter“ – eigene Chip- und Hardwaresparte

Stand: 29.11.2026 · Status: **in Version 1.3.0 umgesetzt** (Phasen 1–3 bis auf echte Chipfirmen an der Börse und den Bonus durch ein Hardware-Labor) · Idee des Nutzers: selbst zum Chip-/Hardwarehersteller werden, Chips erforschen und dann selbst bauen oder fremdfertigen lassen.

## Ausgangslage im Spiel (aus dem dekompilierten Code)
- **Komponenten** (`hardware.cs`) werden aus `Mad Games Tycoon 2_Data/RealismMod/Text/DATA/Hardware.txt` geladen (UTF-8 mit BOM, CRLF). Der Realism Mod hat **221 Einträge** mit den Feldern `[ID] [TYP] [NAME xx] [DATE] [RES POINTS] [PRICE] [DEV COSTS] [TECHLEVEL]`.
  - Typen: 0 CPU (22), 1 Grafik (22), 2 RAM (22), 3 Speicher (31), 4 Sound (22), 5 Kühlung (13), 6 Laufwerk (19), 7 Controller (13), 8 Gehäuse (44), 9 Bildschirm (13).
  - Beispiele CPU: Intel 8085 (Jan 1976, Tech 1), Intel Pentium (1991, Tech 4), AMD Zen 3 (2020, Tech 8), Intel Arrow Lake (2030, Tech 10), erfundene Generationen bis 2043 (Tech 11).
  - `PRICE` = Forschungskosten (Zahlung beim Forschungsstart, `hardware.Pay`), `DEV COSTS` = einmalige Kosten je Komponente bei der Konsolenentwicklung (`Menu_Dev_Konsole.GetDevCosts`).
- Der Spieler erforscht nur **fremde Chips** und schaltet sie damit frei. Eine Chipindustrie gibt es nicht.
- **Stückkosten einer Konsole**: `platformScript.CalcStartProductionsCosts()` (Techstufe der Konsole gegenüber dem Marktdurchschnitt plus Hardware-Features), danach `GetAktuellProductionsCosts()` (mit Kostenreduktion, Grenzen 59–2000). Abgerechnet wird in `SellPlayer`: `costs_production += Einheiten × GetAktuellProductionsCosts()`.
- **NPC-Konsolen** verkaufen wöchentlich über `platformScript.SellNPC` (`units += …`). Aufrufkette: `platforms.UpdatePlatformSells` → `platformScript.Sell`.
- Felder der Konsole: `tech`, `performancePoints`, `component_cpu/gfx/ram/…` (Index in `hardware`), `ownerID`, `units`, `verkaufspreis`, `kostenreduktion`.

## Konzept

### 1. Chipsparte und Entwurf
- Chipsparte gründen: eigene Ingenieure (abstrakt, Gehälter über den Lohnindex). Ein Hardware-Labor im Studio gibt einen Bonus, nimmt der normalen Forschung aber nichts weg.
- Chip-Entwurf wie ein Tochterfirmen-Auftrag: **Typ** (CPU, Grafik, Sound bis ca. 2000, ab ca. 2010 SoC/APU), **Ziel-Leistung** gegenüber dem besten Chip am Markt (Referenz: neuester Eintrag desselben Typs aus `Hardware.txt` bis zum aktuellen Datum), **Fertigungsknoten**, **Budget**, **Zeit**.
- Prognose im Formular, **Tape-out** als Meilenstein, Risiko eines Designfehlers (Respin kostet Zeit und Geld).
- Fertigungsknoten nach Jahr (ca.): 3 µm 1976 · 1,5 µm 1982 · 1 µm 1987 · 350 nm 1995 · 180 nm 1999 · 90 nm 2004 · 45 nm 2007 · 22 nm 2012 · 14 nm 2014 · 7 nm 2018 · 5 nm 2020 · 3 nm 2022 · 2 nm 2025. Feiner = schneller und sparsamer, aber teurer und anfangs schlechtere Ausbeute.
- Stückkosten: Chips pro Wafer aus der Chipfläche, Ausbeute nach Fehlerdichte (z. B. Y = e^(−D·A)), Waferpreis.

### 2. Fertigung: selbst bauen oder auslagern
- **Auftragsfertiger (Foundry)**: Waferpreis je Knoten und Jahr (ca. 28 nm 3.000 $, 7 nm 9.000–10.000 $, 5 nm 16.000 $, 3 nm 20.000 $, 2 nm 30.000 $), zugeteilte Kapazität, bei Engpässen (Chipkrise 2020–2022) weniger. Echte Foundrys erst ab 1987 (TSMC), davor nur teure Restkapazität großer Hersteller.
- **Eigene Fabrik**: Investition ca. 100 Mio. $ (1980), ca. 3 Mrd. $ (2000), ca. 20 Mrd. $ (heute), 2–3 Jahre Bauzeit, hohe Fixkosten, Auslastung zählt. Freie Kapazität an andere verkaufen.
- **Ausgliedern**: Fabrik als eigene Firma abspalten (wie AMD → GlobalFoundries 2009), Anteil behalten, Erlös kassieren, weiter dort fertigen lassen.

### 3. Absatz
- **Eigene Konsolen**: Eigener Chip senkt die Stückkosten (keine Lieferantenmarge) und hebt die Leistung. Risiko: Lieferengpass bremst den Konsolenverkauf.
  Umsetzung: Postfix auf `platformScript.GetAktuellProductionsCosts` für eigene Konsolen mit eigenem Chip.
- **NPC-Konsolenhersteller**: Ausschreibung bei neuen Konsolen, Erlös je verkaufter Einheit. Ohne Gebot gewinnt der historische Lieferant (z. B. ATI für Xbox 360, AMD für PS4/PS5, NVIDIA für Switch).
  Umsetzung: Einheitenzuwachs der NPC-Konsole pro Woche messen (Prefix/Postfix um `platformScript.Sell` oder Vergleich von `units` im Wochentakt).
- **PC-Markt**: Grafikkarten und CPUs gegen die echten Chipgenerationen aus `Hardware.txt`, Marktgröße nach Jahr.
- **Lizenzen**: Befehlssatz (x86 braucht Lizenz), eigene Designs nach ARM-Art gegen Gebühr pro Chip lizenzieren.

### 4. Börse und Ereignisse
- Echte Chipfirmen an der Börse (Intel, AMD, NVIDIA, TSMC, ATI bis 2006, 3dfx bis 2000). **Vorher prüfen**, ob das Börsenmodell (`Market.cs`, `Company`) Firmen ohne `publisherScript` verträgt.
- Ereignisse: Chipkrise, Erdbeben, Exportbeschränkungen, Verzögerung neuer Knoten, Patentstreit.

## Reihenfolge
- **Phase 1**: Chipsparte, Entwurf, Fertigung beim Auftragsfertiger, Einsatz in eigenen Konsolen, Lieferverträge mit NPC-Konsolen.
- **Phase 2**: eigene Fabrik, PC-Markt, Lizenzen.
- **Phase 3**: Ausgliederung, Chipfirmen an der Börse, Ereignisse.

## Vorgeschlagene Grundsatzentscheidungen (vom Nutzer noch nicht bestätigt)
- **Abstrakte Chipsparte** statt der Hardware-Räume des Spiels: robuster, kollidiert nicht mit der Vanilla-Forschung.
- **Dritter Reiter „Halbleiter“** in der unteren Leiste.
- **Eigene Chips nur in den Mod-Daten** (`ModState`), nicht als neue Einträge in den `hardware`-Arrays. So bleiben Spielstände auch ohne Mod ladbar.
- Vor dem Start der Umsetzung sollten die bestehenden Fenster im Spiel geprüft sein (Screenshots), weil die neuen Fenster dieselben Bausteine aus `UiKit` nutzen.
