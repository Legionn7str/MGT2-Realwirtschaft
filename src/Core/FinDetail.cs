using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Unterposten der Bilanz. Jede Mod-Buchung bekommt einen Schlüssel (z. B. "tax.prepay"), der zusammen mit dem
    /// Bilanzindex mitgeschrieben wird. Die Spielbilanz kennt nur feste Zeilen: Für die Anzeige werden die Mod-Indizes
    /// (40–49 / 90–99) in die passende Spielzeile einsortiert (Anleihezinsen → „Monatliche Zinsen“, Abfindungen →
    /// „Mitarbeiter“ …), der Rest landet in „Sonstiges“. Das aufklappbare Fenster zeigt die Unterposten.
    /// </summary>
    public static class FinDetail
    {
        static FinLog L => State.S?.X?.Fin;

        // ------------------------------------------------------------------ Zeilen des Spiels
        /// <summary>Kategorie-Code von <c>mainScript.Pay</c> → Index der Ausgabenzeile.</summary>
        static readonly int[] PayMap = { 0, 1, 3, 6, 2, 6, 6, 7, 9, 4, 2, 7, 5, 9, 8, 2, 5, 5, 2, 10, 11, 12, 13, 14, 4, 9, 9, 15, 16, 16, 16, 9, 14, 18, 17 };
        /// <summary>Kategorie-Code von <c>mainScript.Earn</c> → Index der Einnahmenzeile.</summary>
        static readonly int[] EarnMap = { 54, 56, 55, 50, 51, 52, 53, 57, 58, 59, 56, 60, 61, 61, 56, 62 };
        public static int PayRow(int what) => what >= 0 && what < PayMap.Length ? PayMap[what] : 9;
        public static int EarnRow(int what) => what >= 0 && what < EarnMap.Length ? EarnMap[what] : 56;

        /// <summary>Zeilen in der Reihenfolge des Spiels mit Text-ID.</summary>
        public static readonly int[] ExpenseRows = { 0, 1, 2, 3, 4, 5, 12, 17, 13, 14, 18, 6, 7, 15, 8, 10, 11, 16, 9 };
        public static readonly int[] IncomeRows = { 50, 57, 58, 62, 51, 52, 53, 59, 54, 55, 60, 61, 56 };
        static readonly Dictionary<int, int> RowText = new Dictionary<int, int>
        {
            [0] = 707, [1] = 708, [2] = 19, [3] = 20, [4] = 117, [5] = 747, [12] = 530, [17] = 531, [13] = 1656, [14] = 1655, [18] = 2382,
            [6] = 709, [7] = 570, [15] = 1842, [8] = 710, [10] = 211, [11] = 734, [16] = 1923, [9] = 163,
            [50] = 713, [57] = 1236, [58] = 1177, [62] = 1243, [51] = 714, [52] = 715, [53] = 716, [59] = 943, [54] = 708, [55] = 570, [60] = 1842, [61] = 1923, [56] = 163,
        };

        public static string RowName(int row)
        {
            if (RowText.TryGetValue(row, out int id)) { try { string t = G.Txt.GetText(id); if (!string.IsNullOrEmpty(t)) return t; } catch { } }
            return row < 50 ? Loc.T("Sonstiges", "Miscellaneous") : Loc.T("Sonstiges", "Miscellaneous");
        }

        public static bool IsModIndex(int i) => (i >= 30 && i < 50) || (i >= 80 && i < 100);

        /// <summary>Standardzeile eines Mod-Index in der Spielbilanz.</summary>
        public static int DefaultRow(int idx)
        {
            switch (idx)
            {
                case (int)Book.Interest: return 11;      // Monatliche Zinsen
                case (int)Book.Severance: return 4;      // Mitarbeiter
                case (int)Book.PassLicenses: return 7;   // Lizenzen
                case (int)Book.UpdateProjects: return 2; // Entwicklung
                case (int)Book.LiveService: return 58;   // In-App-Käufe
                case (int)Book.ChipCosts: return 12;     // Produktionskosten
                case (int)Book.ChipRnD: return 3;        // Forschung
                case (int)Book.FabOps: return 12;
                case (int)Book.ChipStaff: return 4;      // Mitarbeiter
                case (int)Book.ChipRoyalty: return 7;    // Lizenzen
                case (int)Book.ChipPenalty: return 8;    // Vertragsstrafen
                case (int)Book.ChipLicenseIncome: return 55;
                case (int)Book.OutsourceDev: return 2;   // Entwicklung
                case (int)Book.Hosting: return 17;       // Serverkosten
                case (int)Book.PartnerShare: return 6;   // ThirdParty-Produkte
                case (int)Book.IpIncome: return 55;      // Lizenzen
                case (int)Book.StoreIncome: return 56;   // Sonstiges (eigener Store)
            }
            if (idx >= 30 && idx < 40) return 9;
            if (idx >= 80 && idx < 90) return 56;
            if (idx >= 40 && idx < 50) return 9;
            if (idx >= 90 && idx < 100) return 56;
            return idx;
        }

        /// <summary>Unterposten, die in eine andere Zeile gehören als ihr Index (z. B. Vorstandsgehälter → Mitarbeiter).</summary>
        static readonly Dictionary<string, int> RowOverride = new Dictionary<string, int>
        {
            ["board.salary"] = 4, ["remote.stipend"] = 4, ["equity.payout"] = 4, ["remote.equip"] = 1,
            ["studio.idle"] = 16, ["studio.found"] = 16, ["age.cut"] = 2, ["catalog.sale"] = 5,
            ["crowd.rewards"] = 12, ["crowd.campaign"] = 5, ["platform.breach"] = 8,
            ["chip.patent"] = 9, ["chip.pitch"] = 5,
            ["help.sub"] = 16, ["ip.break"] = 8,
            // seit 1.5
            ["store.cut"] = 12, ["store.direct"] = 12, ["store.console"] = 12, ["store.mobile"] = 12, ["store.recoup"] = 12,
            ["store.team"] = 4, ["store.setup"] = 2, ["store.dev"] = 2, ["store.breach"] = 8,
            ["out.break"] = 8, ["auction.default"] = 8,
            // seit 1.6
            ["esport.salary"] = 4, ["esport.balance"] = 4, ["esport.refund"] = 8, ["esport.compendium"] = 58,
            // seit 1.7
            ["platform.extra"] = 2, ["review.refund"] = 12, ["ea.community"] = 4, ["ai.license"] = 2, ["ai.strike"] = 2,
            ["con.deposit"] = 12, ["con.venue"] = 12, ["con.production"] = 12,
        };

        public static int RowFor(int idx, string key) => RowOverride.TryGetValue(key, out int r) ? r : DefaultRow(idx);

        // ------------------------------------------------------------------ Namen der Unterposten
        static readonly Dictionary<string, string[]> Names = new Dictionary<string, string[]>
        {
            // Auftragsarbeiten je Abteilung (seit 1.18.4)
            ["contract.prod"] = new[] { "Produktionsaufträge", "Production contracts" },
            ["contract.hw"] = new[] { "Aufträge für Werkstatt und Hardware", "Workshop and hardware contracts" },
            ["contract.dev"] = new[] { "Auftragsarbeiten der Entwicklung", "Development contracts" },
            // Steuern und Gebühren
            ["tax.prepay"] = new[] { "Steuervorauszahlungen", "Tax prepayments" },
            ["tax.prepay.refund"] = new[] { "Erstattung herabgesetzter Vorauszahlungen", "Refund of reduced prepayments" },
            ["tax.interest"] = new[] { "Nachzahlungszinsen Steuern", "Interest on tax back payments" },
            ["tax.settle"] = new[] { "Steuernachzahlung (Jahresabrechnung)", "Tax back payment (annual return)" },
            ["tax.audit"] = new[] { "Nachforderung Betriebsprüfung", "Tax audit back taxes" },
            ["tax.refund"] = new[] { "Steuererstattung", "Tax refund" },
            ["tax.advisor"] = new[] { "Steuerberatung", "Tax advisors" },
            ["tax.holding"] = new[] { "Lizenz-Holding", "Licensing holding" },
            ["tax.auditfee"] = new[] { "Kosten Betriebsprüfung", "Tax audit costs" },
            ["grant.fee"] = new[] { "Antrag Spieleförderung", "Games grant application" },
            ["grant"] = new[] { "Spieleförderung", "Games grant" },
            ["age.fee"] = new[] { "Prüfgebühren Altersfreigabe", "Age rating fees" },
            ["age.cut"] = new[] { "Geschnittene Fassungen", "Cut versions" },
            // Börse und Kapital
            ["trade.fee"] = new[] { "Ordergebühren (Aktienhandel)", "Brokerage fees" },
            ["trade.tender"] = new[] { "Übernahmeangebote (Banken, Berater)", "Takeover offers (banks, advisors)" },
            ["trade.egm"] = new[] { "Außerordentliche Hauptversammlung", "Extraordinary general meeting" },
            ["trade.lobby"] = new[] { "Aktionärsbündnis", "Shareholder campaign" },
            ["ipo.fee"] = new[] { "Börsengang (Berater, Prospekt)", "IPO (advisors, prospectus)" },
            ["dividends"] = new[] { "Dividenden aus dem Depot", "Dividends from portfolio" },
            ["bond.coupon"] = new[] { "Anleihezinsen", "Bond coupons" },
            ["bond.call"] = new[] { "Kündigungsprämie Anleihen", "Bond call premium" },
            ["bond.fee"] = new[] { "Emissionsgebühren Anleihen", "Bond issuance fees" },
            ["bank.interest"] = new[] { "Zinsen Bankkredite", "Bank loan interest" },
            ["bank.fee"] = new[] { "Bearbeitungsgebühren Kredite", "Loan arrangement fees" },
            ["bank.early"] = new[] { "Vorfälligkeitsentschädigung", "Early repayment fees" },
            // Controller (seit 1.11)
            ["ctrl.sales"] = new[] { "Controller-Verkäufe", "Controller sales" },
            ["ctrl.production"] = new[] { "Controller-Herstellung", "Controller manufacturing" },
            ["ctrl.tooling"] = new[] { "Controller: Produktionsanlauf", "Controller: production ramp-up" },
            ["ctrl.dev"] = new[] { "Controller: Prototypen & Zertifizierung", "Controller: prototypes & certification" },
            ["ctrl.license"] = new[] { "Controller-Lizenzen an Plattformhalter", "Controller licences to platform holders" },
            ["ctrl.marketing"] = new[] { "Controller-Werbung", "Controller advertising" },
            ["bond.refi"] = new[] { "Refinanzierung Anleihen", "Bond refinancing" },
            ["round.costs"] = new[] { "Finanzierungsrunde (Anwälte, Due Diligence)", "Funding round (lawyers, due diligence)" },
            ["round.revshare"] = new[] { "Umsatzbeteiligung an Investoren", "Revenue share to investors" },
            ["loan.interest"] = new[] { "Zinsen aus vergebenen Darlehen", "Interest from loans granted" },
            ["round.interest"] = new[] { "Zinsen auf Investoren-Darlehen", "Interest on investor loans" },
            ["invest.revshare"] = new[] { "Umsatzbeteiligung aus Investments", "Revenue share from investments" },
            // Projekte
            ["crowd.campaign"] = new[] { "Crowdfunding-Kampagne (Video, Werbung)", "Crowdfunding campaign (video, ads)" },
            ["crowd.net"] = new[] { "Crowdfunding (nach Gebühren)", "Crowdfunding (after fees)" },
            ["crowd.rewards"] = new[] { "Dankeschöns für Unterstützer", "Backer rewards" },
            ["pub.advance"] = new[] { "Publishing-Vorschüsse", "Publishing advances" },
            ["pub.share"] = new[] { "Erlösanteil an Publisher", "Revenue share to publisher" },
            ["platform.deal"] = new[] { "Plattform- und Abo-Deals", "Platform and subscription deals" },
            ["platform.breach"] = new[] { "Rückforderung nach Vertragsbruch", "Clawback after breach" },
            ["pass.license"] = new[] { "Gamepass-Lizenzen", "Game pass licences" },
            ["season.cost"] = new[] { "Season-Teams", "Season teams" },
            ["season.rev"] = new[] { "Season- und Battle-Pass-Verkäufe", "Season and battle pass sales" },
            ["catalog.sale"] = new[] { "Sale-Aktionen", "Sale campaigns" },
            ["catalog.rev"] = new[] { "Katalogverkäufe", "Catalogue sales" },
            ["catalog.update"] = new[] { "Updates für Katalogspiele", "Catalogue game updates" },
            ["shitstorm"] = new[] { "Rückerstattungen nach Shitstorm", "Refunds after backlash" },
            ["order.budget"] = new[] { "Auftragsbudgets der Töchter", "Subsidiary order budgets" },
            ["order.extra"] = new[] { "Zusatzbudget (Ereignisse)", "Extra budget (events)" },
            ["order.marketing"] = new[] { "Marketing für Tochter-Aufträge", "Marketing for subsidiary orders" },
            ["sub.lead"] = new[] { "Antrittsprämie Studioleitung", "Studio head signing bonus" },
            ["sub.sale"] = new[] { "Verkauf von Tochterfirmen", "Sale of subsidiaries" },
            ["studio.found"] = new[] { "Studiogründungen", "Studio founding" },
            ["studio.idle"] = new[] { "Studios ohne Auftrag", "Idle studios" },
            ["studio.subsidy"] = new[] { "Standortförderung", "Location incentives" },
            // Personal
            ["board.salary"] = new[] { "Vorstandsgehälter", "Executive salaries" },
            ["board.severance"] = new[] { "Abfindungen Vorstand", "Executive severance" },
            ["board.signing"] = new[] { "Antrittsprämien Vorstand", "Executive signing bonuses" },
            ["board.retain"] = new[] { "Halteprämien Vorstand", "Executive retention" },
            ["layoff"] = new[] { "Abfindungen und Kündigungsfristen", "Severance and notice pay" },
            ["remote.equip"] = new[] { "Ausstattung Homeoffice", "Home office equipment" },
            ["remote.stipend"] = new[] { "Homeoffice-Pauschale", "Remote work stipend" },
            ["equity.payout"] = new[] { "Auszahlung Mitarbeiterbeteiligung", "Employee equity payout" },
            ["staff.payroll"] = new[] { "Lohnnebenkosten", "Payroll taxes" },
            ["staff.profit"] = new[] { "Tarif-Gewinnbeteiligung", "Collective profit sharing" },
            ["staff.debt"] = new[] { "Einlösung Besserungsscheine", "Repaid salary waivers" },
            ["staff.bonus"] = new[] { "Boni", "Bonuses" },
            // Recht
            ["legal.fees"] = new[] { "Anwaltskosten", "Legal fees" },
            ["legal.settle"] = new[] { "Vergleiche", "Settlements" },
            ["legal.damages"] = new[] { "Schadensersatz (verloren)", "Damages (lost)" },
            ["legal.costs"] = new[] { "Prozesskosten der Gegenseite", "Opponent's court costs" },
            ["legal.award"] = new[] { "Schadensersatz (gewonnen)", "Damages (won)" },
            // Halbleiter
            ["chip.wafers"] = new[] { "Wafer beim Auftragsfertiger", "Foundry wafers" },
            ["chip.fabvar"] = new[] { "Wafer aus eigener Fabrik (variabel)", "Own fab wafers (variable)" },
            ["chip.pack"] = new[] { "Verpackung und Test", "Packaging and test" },
            ["chip.spot"] = new[] { "Spotmarkt bei Engpässen", "Spot market during shortages" },
            ["chip.design"] = new[] { "Chip-Entwürfe", "Chip designs" },
            ["chip.staff"] = new[] { "Grundteam Halbleitersparte", "Semiconductor core team" },
            ["chip.found"] = new[] { "Gründung Halbleitersparte", "Semiconductor division founding" },
            ["chip.x86"] = new[] { "x86-Lizenzgebühren", "x86 royalties" },
            ["chip.penalty"] = new[] { "Vertragsstrafen Lieferausfall", "Supply shortfall penalties" },
            ["chip.patent"] = new[] { "Patentstreit Chips", "Chip patent dispute" },
            ["chip.oem"] = new[] { "Chiplieferungen an PC-Hersteller", "Chip supply to PC makers" },
            ["chip.pitch"] = new[] { "Halbleiter: Kundenansprache", "Semiconductors: approaching customers" },
            ["chip.chief"] = new[] { "Chefentwickler Halbleiter", "Chief chip architect" },
            ["chip.lineup"] = new[] { "Halbleiter: Modellreihen", "Semiconductors: model ranges" },
            ["chip.pc"] = new[] { "Chipverkäufe PC-Markt", "Chip sales PC market" },
            ["chip.mobile"] = new[] { "Chipverkäufe Mobil/Handheld", "Chip sales mobile/handheld" },
            ["chip.console"] = new[] { "Chiplieferungen an Konsolenhersteller", "Chip supply to console makers" },
            ["chip.license"] = new[] { "Lizenzgebühren eigener Designs", "Royalties on own designs" },
            ["chip.upfront"] = new[] { "Lizenz-Einmalzahlungen", "Upfront licence fees" },
            ["fab.ops"] = new[] { "Fixkosten eigener Fabriken", "Own fab fixed costs" },
            ["fab.depr"] = new[] { "Abschreibung Fabriken", "Fab depreciation" },
            ["fab.close"] = new[] { "Stilllegung Fabrik", "Fab closure" },
            ["fab.foundry"] = new[] { "Fremdaufträge eigener Fabriken", "Third-party wafers in own fabs" },
            ["fab.spin"] = new[] { "Ausgliederung Fabrik (Buchgewinn)", "Fab spin-off (book gain)" },
            ["fab.spinloss"] = new[] { "Ausgliederung Fabrik (Buchverlust)", "Fab spin-off (book loss)" },
            ["fab.dividend"] = new[] { "Dividende ausgegliederter Fabriken", "Dividends from spun-off fabs" },
            // Auslagerung
            ["out.gfx"] = new[] { "Grafik extern", "External art" },
            ["out.sfx"] = new[] { "Sound und Musik extern", "External sound and music" },
            ["out.mocap"] = new[] { "Motion Capture extern", "External motion capture" },
            ["out.qa"] = new[] { "Qualitätssicherung extern", "External QA" },
            ["out.rework"] = new[] { "Nacharbeit Dienstleister", "Vendor rework" },
            ["help.sub"] = new[] { "Tochterstudios helfen bei eigenen Spielen", "Subsidiaries helping own games" },
            ["host.dc"] = new[] { "Server im Rechenzentrum (Miete)", "Data centre servers (rent)" },
            ["host.cloud"] = new[] { "Cloud-Server", "Cloud servers" },
            ["host.setup"] = new[] { "Einrichtung Mietserver", "Hosting setup" },
            ["host.sla"] = new[] { "SLA-Gutschrift nach Serverausfall", "SLA credit after outage" },
            ["liveops.share"] = new[] { "Umsatzanteil Live-Betreiber", "Live-ops partner revenue share" },
            ["liveops.fee"] = new[] { "Gebühr Live-Betreiber", "Live-ops partner fee" },
            ["liveops.buyout"] = new[] { "Rückkauf von Betriebsrechten", "Buy-back of operating rights" },
            ["pubx.advance"] = new[] { "Publishing: Vorschüsse und Garantien an Studios", "Publishing: advances and guarantees to studios" },
            ["pubx.dev"] = new[] { "Publishing: Entwicklungsbudget für Pitches", "Publishing: development budget for pitches" },
            ["pubx.royalty"] = new[] { "Publishing: Beteiligung der Studios", "Publishing: studio royalties" },
            ["pubx.brand"] = new[] { "Publishing: Markenkauf", "Publishing: brand purchases" },
            ["pubx.port"] = new[] { "Publishing: bestellte Ports", "Publishing: ordered ports" },
            ["pubx.appraisal"] = new[] { "Publishing: Gutachten", "Publishing: appraisals" },
            ["pubx.rerelease"] = new[] { "Publishing: Rechte für Neuauflagen", "Publishing: re-release rights" },
            ["pubx.renew"] = new[] { "Publishing: Verlängerung von Vertriebsrechten", "Publishing: renewed distribution rights" },
            ["pubx.kill"] = new[] { "Publishing: Ausfallhonorare", "Publishing: kill fees" },
            ["pubx.marketing"] = new[] { "Publishing: Marketing-Zusagen", "Publishing: marketing commitments" },
            ["pubx.studio"] = new[] { "Publishing: Kauf von Partnerstudios", "Publishing: partner studio acquisitions" },
            ["pubx.label"] = new[] { "Gründung des Indie-Labels", "Founding the indie label" },
            ["sport.fee"] = new[] { "Sportlizenzen: Pauschalen", "Sports licenses: flat fees" },
            ["sport.royalty"] = new[] { "Sportlizenzen: Umsatzbeteiligung", "Sports licenses: royalties" },
            ["sport.mg"] = new[] { "Sportlizenzen: Mindestgarantie", "Sports licenses: minimum guarantee" },
            ["sport.roster"] = new[] { "Kader-Updates", "Roster updates" },
            ["loc.text"] = new[] { "Lokalisierung: Übersetzungen", "Localization: translations" },
            ["loc.dub"] = new[] { "Lokalisierung: Synchronisation", "Localization: dubbing" },
            ["mmo.patch"] = new[] { "MMO-Patches (Live-Team)", "MMO patches (live team)" },
            ["f2p.iap"] = new[] { "F2P: Käufe im Spiel", "F2P: in-game purchases" },
            ["f2p.ads"] = new[] { "F2P: Werbung", "F2P: advertising" },
            ["f2p.ua"] = new[] { "F2P: Spieler kaufen", "F2P: user acquisition" },
            ["f2p.codes"] = new[] { "F2P: Creator-Codes", "F2P: creator codes" },
            ["f2p.patch"] = new[] { "F2P-Patches (Live-Team)", "F2P patches (live team)" },
            ["f2p.banner"] = new[] { "F2P: Banner", "F2P: banners" },
            ["f2p.collab"] = new[] { "F2P: Kollaborationen", "F2P: collaborations" },
            ["f2p.kidsafe"] = new[] { "F2P: Kinderschutz", "F2P: child purchase controls" },
            ["f2p.china"] = new[] { "F2P: China-Partner", "F2P: China partner" },
            ["f2p.servers"] = new[] { "F2P: regionale Server", "F2P: regional servers" },
            ["f2p.offline"] = new[] { "F2P: Offline-Version", "F2P: offline version" },
            ["f2p.refund"] = new[] { "F2P: Erstattung Spielwährung", "F2P: currency refunds" },
            ["f2p.jpfine"] = new[] { "F2P: Bußgeld Japan", "F2P: Japan fine" },
            ["f2p.whale"] = new[] { "F2P: Entschädigung großer Zahler", "F2P: big spender compensation" },
            ["f2p.kids"] = new[] { "F2P: Kinderkäufe (Erstattungen, Vergleiche)", "F2P: children's purchases (refunds, settlements)" },
            ["pubx.press"] = new[] { "Externe Fertigung (Presswerk)", "External manufacturing (pressing plant)" },
            ["ip.advance"] = new[] { "Vorschüsse an Fremdentwickler", "Advances to external developers" },
            ["ip.inhouse"] = new[] { "Eigene Fertigstellung übernommener IP-Projekte", "In-house completion of taken-over IP projects" },
            ["ip.extra"] = new[] { "Nachforderungen Fremdentwickler", "External developer overruns" },
            ["ip.royalty"] = new[] { "Tantiemen an Fremdentwickler", "Royalties to external developers" },
            ["ip.break"] = new[] { "Vertragsauflösung Fremdentwickler", "External developer contract termination" },
            ["ip.upfront"] = new[] { "IP-Lizenzen: Einmalzahlungen", "IP licences: upfront fees" },
            ["ip.license"] = new[] { "IP-Lizenzen: Umsatzbeteiligung", "IP licences: revenue share" },
            // Auslagerung II (seit 1.5)
            ["out.support"] = new[] { "Support-Callcenter", "Support call centre" },
            ["out.support.fee"] = new[] { "Kostenpflichtige Hotline (extern)", "Paid hotline (external)" },
            ["out.marketing"] = new[] { "Marketing-Agenturen", "Marketing agencies" },
            ["out.merch"] = new[] { "Merchandising-Partner (Logistik)", "Merchandising partner (logistics)" },
            ["out.merch.margin"] = new[] { "Merchandising über Partner (Marge)", "Merchandise via partner (margin)" },
            ["out.merch.royalty"] = new[] { "Merchandising-Lizenzgebühren", "Merchandise royalties" },
            ["out.break"] = new[] { "Vorzeitige Kündigung Dienstleister", "Early vendor termination" },
            // Stores
            ["store.cut"] = new[] { "Store-Gebühren PC (Steam, Epic …)", "PC store fees (Steam, Epic …)" },
            ["store.direct"] = new[] { "Direktvertrieb: Zahlungen und Key-Händler", "Direct sales: payments and key resellers" },
            ["store.console"] = new[] { "Konsolen-Stores (PlayStation, Xbox, Nintendo)", "Console stores (PlayStation, Xbox, Nintendo)" },
            ["store.mobile"] = new[] { "App Store und Google Play", "App Store and Google Play" },
            ["store.recoup"] = new[] { "Verrechnung Exklusiv-Garantien", "Exclusivity guarantee recoup" },
            ["store.guarantee"] = new[] { "Exklusiv-Garantien von Stores", "Store exclusivity guarantees" },
            ["store.breach"] = new[] { "Rückzahlung geplatzter Store-Deals", "Repayment of broken store deals" },
            ["store.commission"] = new[] { "Eigener Store: Provisionen", "Own store: commissions" },
            ["corp.marketing"] = new[] { "Konzernmarketing: Personal", "Corporate marketing: staff" },
            ["corp.brand"] = new[] { "Konzernmarketing: Markenkampagnen", "Corporate marketing: brand campaigns" },
            ["corp.crisis"] = new[] { "Konzernmarketing: Krisen-PR", "Corporate marketing: crisis PR" },
            ["corp.fyc"] = new[] { "Konzernmarketing: Award-Kampagnen", "Corporate marketing: award campaigns" },
            ["corp.legal"] = new[] { "Rechtsabteilung: Personal", "Legal department: staff" },
            ["corp.setup"] = new[] { "Aufbau von Konzernabteilungen", "Setting up corporate departments" },
            ["corp.severance"] = new[] { "Abbau von Konzernabteilungen (Abfindungen)", "Downsizing corporate departments (severance)" },
            ["store.listing"] = new[] { "Eigener Store: Einstellgebühren", "Own store: listing fees" },
            ["store.ads"] = new[] { "Eigener Store: bezahlte Platzierungen", "Own store: paid placements" },
            ["store.mods"] = new[] { "Eigener Store: Mod-Verkäufe", "Own store: mod sales" },
            ["store.affiliate"] = new[] { "Eigener Store: Partnerprogramm", "Own store: affiliate programme" },
            ["store.hosting"] = new[] { "Eigener Store: Server und Bandbreite", "Own store: servers and bandwidth" },
            ["store.payment"] = new[] { "Eigener Store: Zahlungsabwicklung und Support", "Own store: payment processing and support" },
            ["store.team"] = new[] { "Eigener Store: Team", "Own store: team" },
            ["store.setup"] = new[] { "Eigener Store: Aufbau", "Own store: setup" },
            ["store.dev"] = new[] { "Eigener Store: Funktionen", "Own store: features" },
            ["store.marketing"] = new[] { "Eigener Store: Marketing", "Own store: marketing" },
            ["store.freegames"] = new[] { "Eigener Store: Gratisspiele", "Own store: free games" },
            ["store.exclusive"] = new[] { "Eigener Store: Exklusivtitel", "Own store: exclusive titles" },
            // Messen, Streamer, Auktionen, Boni
            ["fair.press"] = new[] { "Ankündigungen (Pressemeldung, Trailer)", "Announcements (press release, trailer)" },
            ["fair.showcase"] = new[] { "Weltpremieren bei Showcases", "World premieres at showcases" },
            ["stream.keys"] = new[] { "Keys für Streamer", "Keys for streamers" },
            ["stream.sponsor"] = new[] { "Gesponserte Streams", "Sponsored streams" },
            ["stream.program"] = new[] { "Creator-Programm", "Creator programme" },
            ["auction.ip"] = new[] { "Insolvenzauktionen: IPs", "Insolvency auctions: IPs" },
            ["auction.company"] = new[] { "Insolvenzauktionen: Firmen", "Insolvency auctions: companies" },
            ["auction.default"] = new[] { "Strafgebühr geplatzter Gebote", "Penalty for defaulted bids" },
            ["pub.reviewbonus"] = new[] { "Wertungsboni von Publishern", "Rating bonuses from publishers" },
            ["ip.reviewbonus"] = new[] { "Wertungsboni an Fremdentwickler", "Rating bonuses to external developers" },
            // E-Sport (seit 1.6)
            ["esport.prize"] = new[] { "E-Sport: Preisgelder", "Esports: prize pools" },
            ["esport.production"] = new[] { "E-Sport: Turnierproduktion", "Esports: event production" },
            ["esport.league"] = new[] { "E-Sport: Ligabetrieb", "Esports: league operations" },
            ["esport.teamshare"] = new[] { "E-Sport: Anteile und Zuschüsse an Teams", "Esports: team shares and stipends" },
            ["esport.refund"] = new[] { "E-Sport: Entschädigungen", "Esports: compensation" },
            ["esport.balance"] = new[] { "E-Sport: Balancing & Anti-Cheat", "Esports: balancing & anti-cheat" },
            ["esport.salary"] = new[] { "E-Sport: Gehälter der Profis", "Esports: pro player salaries" },
            ["esport.training"] = new[] { "E-Sport: Trainer & Bootcamps", "Esports: coaches & bootcamps" },
            ["esport.transfer"] = new[] { "E-Sport: Handgelder & Verlängerungen", "Esports: signing fees & renewals" },
            ["esport.found"] = new[] { "E-Sport: Gründung der Organisation", "Esports: founding the organisation" },
            ["esport.severance"] = new[] { "E-Sport: Abfindungen", "Esports: severance" },
            ["esport.sponsor"] = new[] { "E-Sport: Sponsoren", "Esports: sponsors" },
            ["esport.media"] = new[] { "E-Sport: Übertragungsrechte", "Esports: media rights" },
            ["esport.tickets"] = new[] { "E-Sport: Tickets", "Esports: tickets" },
            ["esport.merch"] = new[] { "E-Sport: Merchandise", "Esports: merchandise" },
            ["esport.compendium"] = new[] { "E-Sport: Turnier-Battle-Pass", "Esports: tournament battle pass" },
            ["esport.franchise"] = new[] { "E-Sport: Franchise-Gebühren", "Esports: franchise fees" },
            ["esport.license"] = new[] { "E-Sport: Turnierlizenzen", "Esports: tournament licences" },
            ["esport.prizewin"] = new[] { "E-Sport: Preisgelder des eigenen Teams", "Esports: own team prize money" },
            ["esport.teamsponsor"] = new[] { "E-Sport: Sponsoren des eigenen Teams", "Esports: own team sponsors" },
            ["esport.transferin"] = new[] { "E-Sport: Ablösen", "Esports: transfer fees received" },
            // seit 1.7
            ["short.fee"] = new[] { "Leihgebühren für Leerverkäufe", "Borrow fees for short sales" },
            ["short.dividend"] = new[] { "Dividendenausgleich für Leerverkäufe", "Dividend compensation on short sales" },
            ["short.margin"] = new[] { "Nachschuss bei Leerverkäufen", "Margin calls on short sales" },
            ["buyback.interest"] = new[] { "Zinsen auf Rückkauf-Raten", "Interest on buyback instalments" },
            ["sub.minority"] = new[] { "Gewinnanteil der Minderheitsaktionäre (Töchter)", "Minority shareholders' profit share (subsidiaries)" },
            ["ipo.sub"] = new[] { "Bankgebühren Tochter-Börsengang", "Bank fees for subsidiary IPOs" },
            ["mod.tools"] = new[] { "Mod-Tools & Workshop", "Mod tools & workshop" },
            ["mod.community"] = new[] { "Mod-Community & Support", "Mod community & support" },
            ["mod.hit"] = new[] { "Fan-Mod unter Vertrag", "Fan mod signed" },
            ["platform.extra"] = new[] { "Plattformen 5–16: Devkit-Lizenzen", "Platforms 5–16: devkit licences" },
            ["adapt.fee"] = new[] { "Verfilmungen: Lizenzgebühren", "Adaptations: licence fees" },
            ["adapt.backend"] = new[] { "Verfilmungen: Beteiligung & Boni", "Adaptations: backend & bonuses" },
            ["adapt.cofinance"] = new[] { "Verfilmungen: Mitfinanzierung", "Adaptations: co-financing" },
            // Film & Serien (seit 1.12)
            ["adapt.campaign"] = new[] { "Verfilmungen: Begleitkampagnen", "Adaptations: tie-in campaigns" },
            ["adapt.merch"] = new[] { "Merch zu Verfilmungen", "Adaptation merchandise" },
            ["adapt.soundtrack"] = new[] { "Soundtracks zu Verfilmungen", "Adaptation soundtracks" },
            ["film.studio.buy"] = new[] { "Filmstudio: Gründung, Kauf, Ausbau", "Film studio: founding, purchase, expansion" },
            // Großes Filmstudio (seit 1.18)
            ["film.scripts"] = new[] { "Filmstudio: Drehbücher", "Film studio: scripts" },
            ["film.boss"] = new[] { "Filmstudio: Studiochef", "Film studio: studio head" },
            ["film.dept.build"] = new[] { "Filmstudio: Ausbau der Abteilungen", "Film studio: department expansion" },
            ["film.dept"] = new[] { "Filmstudio: Animation, Effekte, Verleih", "Film studio: animation, effects, distribution" },
            ["film.jobs"] = new[] { "Filmstudio: Aufträge anderer Studios", "Film studio: work for other studios" },
            ["film.library"] = new[] { "Filmbibliothek", "Film library" },
            ["film.library.buy"] = new[] { "Filmbibliotheken: Kauf und Verkauf", "Film libraries: purchase and sale" },
            ["film.rights.sale"] = new[] { "Verkauf von Filmrechten", "Sale of film rights" },
            ["film.placement"] = new[] { "Filmstudio: Produktplatzierung, Förderung", "Film studio: product placement, subsidies" },
            ["film.awards"] = new[] { "Filmstudio: Preiskampagnen", "Film studio: awards campaigns" },
            ["film.outlet"] = new[] { "Sender und Streaming: Aufbau, Verkauf", "Channel and streaming: setup, sale" },
            ["film.tv"] = new[] { "Eigener Fernsehsender", "Own TV channel" },
            ["film.stream"] = new[] { "Eigener Streamingdienst", "Own streaming service" },
            ["film.gamelic"] = new[] { "Lizenzen: Spiele zu Filmen", "Licences: games based on films" },
            ["film.studio"] = new[] { "Filmstudio: Gemeinkosten", "Film studio: overhead" },
            ["film.talent"] = new[] { "Filmstudio: Gagen", "Film studio: talent fees" },
            ["film.budget"] = new[] { "Filmstudio: Produktionsbudgets", "Film studio: production budgets" },
            ["film.marketing"] = new[] { "Filmstudio: Kinowerbung", "Film studio: film marketing" },
            ["film.rights"] = new[] { "Filmrechte an fremden Marken", "Film rights to other brands" },
            ["film.tiein.star"] = new[] { "Stars in Spielen zum Film", "Stars in tie-in games" },
            ["film.boxoffice"] = new[] { "Filmstudio: Kinoeinnahmen", "Film studio: box office" },
            ["film.ancillary"] = new[] { "Filmstudio: Heimkino, TV, Streaming", "Film studio: home video, TV, streaming" },
            ["film.license"] = new[] { "Filmstudio: Serienverkäufe", "Film studio: series sales" },
            ["film.park"] = new[] { "Freizeitpark-Lizenzen", "Theme park licences" },
            ["review.refund"] = new[] { "Rückerstattungen an Spieler", "Player refunds" },
            ["ea.sales"] = new[] { "Early-Access-Verkäufe", "Early access sales" },
            ["ea.community"] = new[] { "Early Access: Community-Team", "Early access: community team" },
            ["ai.license"] = new[] { "KI-Werkzeuge: Lizenzen", "AI tools: licences" },
            ["ai.strike"] = new[] { "KI: Vereinbarung mit Synchronsprechern", "AI: voice actor agreement" },
            ["con.deposit"] = new[] { "Fan-Convention: Anzahlung", "Fan convention: deposit" },
            ["con.venue"] = new[] { "Fan-Convention: Halle & Technik", "Fan convention: venue & tech" },
            ["con.production"] = new[] { "Fan-Convention: Programm & Produktion", "Fan convention: programme & production" },
            ["con.tickets"] = new[] { "Fan-Convention: Tickets", "Fan convention: tickets" },
            ["con.virtual"] = new[] { "Fan-Convention: virtuelle Tickets", "Fan convention: virtual tickets" },
            ["con.merch"] = new[] { "Fan-Convention: Merchandise", "Fan convention: merchandise" },
            ["con.sponsor"] = new[] { "Fan-Convention: Sponsoren", "Fan convention: sponsors" },
        };

        /// <summary>Namen der alten Sammelkategorien (Buchungen ohne Unterposten).</summary>
        public static string BookName(int idx)
        {
            switch ((Book)idx)
            {
                case Book.Taxes: return Loc.T("Steuern", "Taxes");
                case Book.Fees: return Loc.T("Gebühren", "Fees");
                case Book.PassLicenses: return Loc.T("Gamepass-Lizenzen", "Game pass licences");
                case Book.RevenueSharePaid: return Loc.T("Umsatzbeteiligungen (gezahlt)", "Revenue shares paid");
                case Book.FundingCosts: return Loc.T("Finanzierungskosten", "Funding costs");
                case Book.UpdateProjects: return Loc.T("Updates und Seasons", "Updates and seasons");
                case Book.MiscExpense: return Loc.T("Sonstige Mod-Ausgaben", "Other mod expenses");
                case Book.Interest: return Loc.T("Anleihezinsen", "Bond interest");
                case Book.Severance: return Loc.T("Abfindungen", "Severance");
                case Book.Legal: return Loc.T("Recht", "Legal");
                case Book.DividendIncome: return Loc.T("Dividenden", "Dividends");
                case Book.RevenueShareIncome: return Loc.T("Umsatzbeteiligungen (erhalten)", "Revenue shares received");
                case Book.TaxRefund: return Loc.T("Steuererstattungen", "Tax refunds");
                case Book.MiscIncome: return Loc.T("Förderungen und Sonstiges", "Grants and misc.");
                case Book.InterestIncome: return Loc.T("Zinserträge", "Interest income");
                case Book.Subsidy: return Loc.T("Standortförderung", "Location incentives");
                case Book.Crowdfunding: return Loc.T("Crowdfunding", "Crowdfunding");
                case Book.DealIncome: return Loc.T("Deals und Verkäufe", "Deals and sales");
                case Book.LiveService: return Loc.T("Live-Service", "Live service");
                case Book.ChipCosts: return Loc.T("Chipfertigung", "Chip manufacturing");
                case Book.ChipRnD: return Loc.T("Chip-Entwicklung", "Chip design");
                case Book.FabOps: return Loc.T("Betrieb eigener Fabriken", "Own fab operations");
                case Book.FabDepreciation: return Loc.T("Abschreibung Fabriken", "Fab depreciation");
                case Book.ChipStaff: return Loc.T("Halbleitersparte (Grundteam)", "Semiconductor division (core team)");
                case Book.ChipRoyalty: return Loc.T("Chip-Lizenzgebühren", "Chip royalties");
                case Book.ChipPenalty: return Loc.T("Lieferausfälle und Patente", "Supply shortfalls and patents");
                case Book.ChipSales: return Loc.T("Chipverkäufe", "Chip sales");
                case Book.ChipLicenseIncome: return Loc.T("Chip-Lizenzen", "Chip licensing");
                case Book.FoundryIncome: return Loc.T("Auftragsfertigung", "Foundry services");
                case Book.ChipDeals: return Loc.T("Fabrik-Beteiligungen", "Fab holdings");
                case Book.OutsourceDev: return Loc.T("Auslagerung (Entwicklung)", "Outsourcing (development)");
                case Book.Hosting: return Loc.T("Gemietete Server", "Rented servers");
                case Book.PartnerShare: return Loc.T("Partner-Anteile", "Partner shares");
                case Book.IpIncome: return Loc.T("IP-Lizenzen", "IP licensing");
                case Book.StoreIncome: return Loc.T("Eigener Store", "Own store");
                case Book.Esports: return Loc.T("E-Sport", "Esports");
                case Book.Events: return Loc.T("Fan-Convention", "Fan convention");
                case Book.OutsourceRefund: return Loc.T("Gutschriften Dienstleister", "Vendor credits");
            }
            return Loc.T("Sonstiges", "Miscellaneous");
        }

        public static string Name(int idx, string key)
        {
            if (key != null && Names.TryGetValue(key, out var n)) return Loc.T(n[0], n[1]);
            return BookName(idx);
        }

        // ------------------------------------------------------------------ Erfassen und Rollen
        public static void Record(int idx, string key, long amount)
        {
            var l = L;
            if (l == null || amount == 0) return;
            string k = idx + "|" + key;
            Add(l.Month, k, amount);
            Add(l.Year, k, amount);
        }

        static void Add(Dictionary<string, double> d, string k, double v) => d[k] = (d.TryGetValue(k, out var o) ? o : 0) + v;

        /// <summary>Gleichzeitig mit <c>mainScript.ResetMonatsbilanz</c>.</summary>
        public static void RollMonth()
        {
            var l = L; if (l == null) return;
            l.MonthLast = l.Month; l.Month = new Dictionary<string, double>();
        }

        /// <summary>Gleichzeitig mit <c>mainScript.ResetJahresbilanz</c>.</summary>
        public static void RollYear()
        {
            var l = L; if (l == null) return;
            l.YearLast = l.Year; l.Year = new Dictionary<string, double>();
            l.Wages = new Dictionary<string, double>(); l.Heads = new Dictionary<string, double>(); l.WageMonths = 0;
        }

        public struct Item { public int Idx; public string Key; public double Value; }

        public static IEnumerable<Item> Items(Dictionary<string, double> d)
        {
            if (d == null) yield break;
            foreach (var kv in d)
            {
                int bar = kv.Key.IndexOf('|');
                if (bar <= 0 || !int.TryParse(kv.Key.Substring(0, bar), out int idx)) continue;
                yield return new Item { Idx = idx, Key = kv.Key.Substring(bar + 1), Value = kv.Value };
            }
        }

        /// <summary>0 = aktueller Monat, 1 = Vormonat, 2 = aktuelles Jahr, 3 = Vorjahr (wie die Spielarrays).</summary>
        public static Dictionary<string, double> Log(int period)
        {
            var l = L; if (l == null) return null;
            return period == 0 ? l.Month : period == 1 ? l.MonthLast : period == 2 ? l.Year : l.YearLast;
        }

        public static long[] Array(int period)
        {
            if (!G.M) return null;
            return period == 0 ? G.M.finanzenMonat : period == 1 ? G.M.finanzenMonatLast : period == 2 ? G.M.finanzenJahr : G.M.finanzenJahrLast;
        }

        // ------------------------------------------------------------------ Aufschlüsselung je Spielzeile
        public class Part { public string Name; public double Value; public bool Game, Unknown; }

        /// <summary>
        /// Bestandteile einer Anzeigezeile: Spielanteil, Mod-Unterposten und nicht zugeordnete ältere Mod-Buchungen.
        /// Die Summe entspricht genau dem Wert, den die Spielbilanz nach dem Einsortieren zeigt.
        /// </summary>
        public static List<Part> Parts(int row, int period) => Parts(row, Array(period), Log(period));

        /// <summary>Wie oben, für beliebige Arrays (z. B. archivierte Jahresbilanzen, seit 1.8).</summary>
        public static List<Part> Parts(int row, long[] arr, Dictionary<string, double> log)
        {
            var res = new List<Part>();
            if (arr == null || arr.Length < 100) return res;
            var items = Items(log).ToList();
            // 1) Spielzeile selbst (abzüglich der Mod-Buchungen, die über die Spielfunktion gebucht wurden)
            if (!IsModIndex(row))
            {
                double native = arr[row];
                foreach (var it in items.Where(i => i.Idx == row))
                {
                    native -= it.Value;
                    res.Add(new Part { Name = Name(it.Idx, it.Key), Value = it.Value });
                }
                if (Math.Abs(native) >= 1) res.Insert(0, new Part { Name = GamePartName(row), Value = native, Game = true });
            }
            // 2) Mod-Indizes, die in diese Zeile einsortiert werden
            for (int idx = 0; idx < 100; idx++)
            {
                if (!IsModIndex(idx) || arr[idx] == 0) continue;
                double accounted = 0;
                foreach (var it in items.Where(i => i.Idx == idx))
                {
                    accounted += it.Value;
                    if (RowFor(idx, it.Key) == row) res.Add(new Part { Name = Name(idx, it.Key), Value = it.Value });
                }
                double rest = arr[idx] - accounted;
                if (Math.Abs(rest) >= 1 && DefaultRow(idx) == row)
                    res.Add(new Part { Name = BookName(idx) + Loc.T(" (ohne Unterposten)", " (no detail)"), Value = rest, Unknown = true });
            }
            // gleiche Namen zusammenfassen
            return res.GroupBy(p => p.Name).Select(g => new Part { Name = g.Key, Value = g.Sum(x => x.Value), Game = g.Any(x => x.Game), Unknown = g.All(x => x.Unknown) })
                      .Where(p => Math.Abs(p.Value) >= 1).OrderByDescending(p => p.Game).ThenByDescending(p => Math.Abs(p.Value)).ToList();
        }

        static string GamePartName(int row)
        {
            switch (row)
            {
                case 9: return Loc.T("Laufender Betrieb (Spiel)", "Running costs (game)");
                case 56: return Loc.T("Sonstige Einnahmen (Spiel)", "Other income (game)");
                default: return Loc.T("Spiel", "Game");
            }
        }

        /// <summary>Zeilen, die Mod-Anteile enthalten (für die Liste unter „Sonstiges“).</summary>
        public static IEnumerable<int> RowsWithModParts(int period)
        {
            var arr = Array(period); if (arr == null || arr.Length < 100) yield break;
            var set = new HashSet<int>();
            foreach (var it in Items(Log(period))) set.Add(IsModIndex(it.Idx) ? RowFor(it.Idx, it.Key) : it.Idx);
            for (int i = 0; i < 100; i++) if (IsModIndex(i) && arr[i] != 0) set.Add(DefaultRow(i));
            foreach (int r in ExpenseRows.Concat(IncomeRows)) if (set.Contains(r)) yield return r;
        }

        // ------------------------------------------------------------------ Einsortieren für die Spielfenster
        /// <summary>Rechnet die Mod-Indizes eines Spielarrays in die Anzeigezeilen ein (das Array wird verändert).</summary>
        public static void FoldInto(long[] arr, int period) => FoldInto(arr, Log(period));

        public static void FoldInto(long[] arr, Dictionary<string, double> log)
        {
            if (arr == null || arr.Length < 100) return;
            var items = Items(log).Where(i => IsModIndex(i.Idx)).ToList();
            for (int idx = 0; idx < 100; idx++)
            {
                if (!IsModIndex(idx)) continue;
                long total = arr[idx];
                if (total == 0) continue;
                long accounted = 0;
                var mine = items.Where(i => i.Idx == idx).ToList();
                long sum = (long)Math.Round(mine.Sum(i => i.Value));
                // Unstimmige Unterposten (z. B. alter Spielstand) ignorieren
                if (sum <= total + 1)
                    foreach (var it in mine)
                    {
                        long v = (long)Math.Round(it.Value);
                        arr[RowFor(idx, it.Key)] += v; accounted += v;
                    }
                arr[DefaultRow(idx)] += total - accounted;
                arr[idx] = 0;
            }
        }
    }
}
