# PBCodeTool – Umsetzungsdokumentation

Stand: 11.12.2026 · Version 0.1.0.0 (Grundgerüst)

Dieses Dokument beschreibt, was im Projekt **PBCodeTool** umgesetzt wurde: die
Anforderungen, die technischen Entscheidungen, die Architektur, die einzelnen
Komponenten, die Verifikation und die offenen Punkte.

---

## 1. Kurzfassung

Aus dem leeren WinForms-Template (`Form1`) ist ein Analyse-Werkzeug für
PowerBuilder-Quellcode entstanden:

* Oberfläche im Visual-Studio-Stil mit Menüleiste, Statusleiste und
  **andockbaren, abkoppelbaren Fenstern** (DockPanelSuite + VS2015-Theme).
* **Source Explorer**: Baum aller Quelldateien eines PowerBuilder-Projekts,
  Filterfeld, Icons je Objektart, Einzelklick öffnet die Datei.
* **Code-Fenster** mit Zeilennummern, PowerScript-Syntaxhervorhebung und einem
  **Dropdown am oberen Rand**, das alle Funktionen/Subroutinen/Events der Datei
  auflistet und zur jeweiligen Zeile springt.
* Eigener, zeilenbasierter **PowerBuilder-Parser** inklusive Prototyp-Erkennung.
* Öffnen von Projektordnern, `.pbsln`/`.pbproj`/`.pbt`/`.pbw`, Drag & Drop und
  Kommandozeilenübergabe; Kodierungserkennung beim Lesen und Speichern.

Umfang: **3.134 Zeilen C#** in 13 neuen/überarbeiteten Dateien (ohne generierte
Ressourcen und Designer-Infrastruktur des Templates).
Getestet mit dem realen WinEV-Projekt (21.437 Quelldateien in 63 `.pbl`-Ordnern).

---

## 2. Ausgangslage und Anforderungen

Ausgangslage war ein klassisches .NET-Framework-4.7.2-WinForms-Projekt
(old-style `.csproj`, `Form1.cs` + `Form1.Designer.cs`, `PBCodeTool.slnx`).
Das Verzeichnis ist **kein Git-Repository**, Änderungen erfolgen also direkt.

Anforderungen aus der Aufgabenstellung:

| Anforderung | Umsetzung |
| --- | --- |
| Design wie Visual Studio, Menüleiste | `MainForm` mit `MenuStrip` (Datei/Ansicht/Extras/Hilfe), Statusleiste, VS-Farbpalette, eigenes Icon |
| Mehrere andockbare Fenster, aus der Anwendung herausziehbar | `DockPanel` mit `VS2015LightTheme`; Source Explorer als Tool-Fenster (Dock left/right/bottom, Float, Auto-Hide), Code-Fenster als Dokument-Tab (auch als Float-Fenster) |
| Gestandenes PB-Projekt öffnen | `PbProject.Open(...)` für Ordner, `.pbsln`, `.pbproj`, `.pbt`, `.pbw`; optionaler Startparameter |
| Quelldateien im Tree anzeigen (Source Explorer) | `SourceExplorerPanel` mit hierarchischem Verzeichnis-/Bibliotheksbaum, Icons, Filter, Kontextmenü |
| Klick auf Datei → Code im zweiten Fenster | Einzelklick (oder Enter, Doppelklick, Kontextmenü) öffnet ein `EditorPanel`-Dokument; bereits offene Dateien werden aktiviert statt doppelt geöffnet |
| Dropdown oben mit den Funktionen der Datei, Sprung zur Stelle | `ToolStripComboBox` im `EditorPanel`, gefüllt aus dem Parser (Name, Art, Zeilennummer); Auswahl setzt Cursor und Selektion auf die Definitionszeile |
| Grundgerüst für spätere Erweiterungen (z. B. Objekt-Explorer) | Klare Trennung Modell/Parser (`PowerBuilder/`) von UI (`UI/`), Kontroll-Deklarationen werden vom Parser bereits eingesammelt |

---

## 3. Technische Entscheidungen

| Entscheidung | Begründung |
| --- | --- |
| **.NET Framework 4.7.2 beibehalten** | War bereits konfiguriert, Targeting-Pack vorhanden, passende Docking-/Editor-Bibliotheken lokal verfügbar (kein Umbau der Projektdatei nötig). |
| **Quellen als Dateien im Ordner** (statt binäre `.pbl` zu parsen) | Das WinEV-Projekt liegt als PB-„unversioned source“-Layout vor: `pbls\<bib>.pbl\*.srw` usw. Ein PBL-Binärparser wäre aufwendig und riskant; exportierte Quellen sind die belastbare Grundlage. `.pbl`-Ordner werden als Bibliotheksgruppen im Baum genutzt. |
| **DockPanelSuite 3.1.1 + `DockPanelSuite.ThemeVS2015` 3.1.1** | Liefert echtes Docking inkl. Tear-Off/Floating und ein VS-artiges Erscheinungsbild (Tabs, Dock-Hinweise). Die im NuGet-Cache vorhandene 2.9.0 hat noch keine VS-Themes (nur altes Skin-System), daher 3.1.1 (net40) von nuget.org geholt. |
| **FastColoredTextBox 2.16.24** | Zeilennummern, Syntaxhervorhebung mit Regex-Styles, Suchen/Ersetzen/Gehe-zu-Dialoge „out of the box“, Umgang mit großen Dateien; war lokal vorhanden. |
| **DLLs unter `PBCodeTool\lib` statt `packages.config`** | Deterministischer Build ohne NuGet-Restore; Referenzen über `HintPath` + `Private=true`. |
| **Eigene Themes/Farben nur für Randbereiche** (Menü, Status, Toolbars) | DockPanelSuite übernimmt bereits den Fenster-/Tab-Look; ein eigener `ToolStripProfessionalRenderer` verhindert das veraltete Office-Blau. |
| **Layout-Persistenz zunächst nicht implementiert** | Hätte das Laden von XML-Layouts mit dynamischen Dokumenten erfordert; für das Grundgerüst bewusst zurückgestellt (siehe Abschnitt 12). |

Zum Umfeld: gebaut mit MSBuild aus Visual Studio 18 (Community), `csc` mit
`/langversion:7.3`, `/codepage:65001`.

---

## 4. Architektur

```
MainForm (Menü, DockPanel, Statusleiste, Dokumentverwaltung)
 ├─ SourceExplorerPanel : DockContent        (Tool-Fenster, links)
 │    └─ TreeView + Filterzeile + Toolbar
 └─ EditorPanel : DockContent                (Dokument-Tab)
      ├─ ToolStrip: „Funktion“-Dropdown, Marker-Schaltfläche, Infozeile
      └─ PbCodeEditor (FastColoredTextBox) + PbSyntaxHighlighter

PowerBuilder/  (UI-unabhängig, wiederverwendbar)
  PbProject      Projekt öffnen + Verzeichnis scannen
  PbSourceFile   eine Quelldatei (Pfad, Art, Bibliothek, Größe, Datum)
  PbSourceKind   Dateityp-Enum + Zuordnung Endung → Typ
  PbParser       Dateiinhalt → PbDocument (Members, Controls)
  PbFileIO       Kodierungserkennung beim Lesen/Schreiben

AppSettings       zuletzt geöffnete Projekte (%APPDATA%\PBCodeTool)
UI/VsPalette      Farben, ColorTable/Renderer, Icons, App-Icon
```

### Dateien und Umfang

| Datei | Zeilen | Zweck |
| --- | ---: | --- |
| `PowerBuilder/PbParser.cs` | 337 | Parser + `PbMember`/`PbControl`/`PbDocument` |
| `PowerBuilder/PbProject.cs` | 278 | Projektdateien lesen, Quellen scannen |
| `PowerBuilder/PbSourceKind.cs` | 98 | Typ-Enum, Endungs-Mapping, Anzeigenamen, Icon-Kürzel |
| `PowerBuilder/PbSourceFile.cs` | 90 | Dateimodell, Bibliotheksname, relativer Pfad |
| `PowerBuilder/PbFileIO.cs` | 62 | Kodierung erkennen/schreiben |
| `UI/SourceExplorerPanel.cs` | 789 | Source Explorer (Regex-Filter, Verzeichnisbaum der Treffer, Typfilter-Chips) |
| `UI/EditorPanel.cs` | 1160 | Code-Fenster, Funktions-Dropdown, Worthervorhebung, Marker, Vorkommen-Markierungen, Speichern |
| `UI/PbCodeEditor.cs` | 101 | Editor-Steuerelement mit Randspalten- und Rechtsklickbehandlung |
| `UI/MarkerStyles.cs` | 81 | Markerfarben und Toolbar-Symbole |
| `UI/HighlightStyles.cs` | 68 | Fünf Hintergrundfarben für Vorkommen-Markierungen |
| `UI/ColorSwatch.cs` | 46 | Gemeinsame 16×16-Farbquadrate für Menüs/Toolbar |
| `UI/ModernLightTheme.cs` | 108 | Flaches VS2022-Farbschema für das DockPanel |
| `UI/VsPalette.cs` | 260 | Farben, Renderer, Typ-Icons, App-Icon |
| `UI/PbSyntaxHighlighter.cs` | 87 | PowerScript-Highlighting |
| `MainForm.cs` | 589 | Anwendungslogik des Hauptfensters |
| `MainForm.Designer.cs` | 342 | Menü-/Status-/Dock-Layout (designerfähig) |
| `AppSettings.cs` | 95 | Recent-Liste |
| `Program.cs` | 43 | Einstieg, Startparameter, globales Fehler-Handling |

---

## 5. Komponenten im Detail

### 5.1 Projekt öffnen und scannen (`PbProject`)

* **Eingaben**: Verzeichnis, `.pbsln`, `.pbproj`, `.pbt`, `.pbw` (auch als
  Kommandozeilenargument oder per Drag & Drop).
* **`.pbproj`**: wird als XML gelesen, `<Library Path="..."/>` füllt die
  Bibliotheksliste, `<Application Name="..."/>` den Application-Namen
  (z. B. `durchltg`, 61 Bibliotheken in `winevn.pbproj`).
* **`.pbsln`**: `<Projects Default="...">` + `<Project Path="..."/>`; das
  Default-Projekt wird aufgelöst und dessen Verzeichnis als Projektwurzel
  verwendet (dadurch zeigt der Baum direkt die Bibliotheken statt des
  gesamten Repository-Ordners).
* **Scan**: iterative Tiefensuche. Übersprungen werden Verzeichnisse, die mit
  `.` beginnen (`.git`, `.vs`, `.workfolder` …), sowie `bin`, `obj`, `packages`,
  `node_modules`, `deployment` und Reparse-Points (Junctions/Symlinks).
* **Erkannte Endungen**: `.sra .srw .sru .srf .srs .srm .srd .srq .srp .srj .sry`
* **Bibliothekszuordnung**: letzter Pfadbestandteil mit Endung `.pbl`
  (z. B. `winevn\winevhw.pbl` → `winevhw.pbl`).
* **Reihenfolge**: nach relativem Pfad sortiert, damit der Baum stabil ist.

### 5.2 Parser (`PbParser`)

Zeilenbasierter Parser; jede Zeile wird getrimmt und gegen kompilierte Regexe
geprüft (Reihenfolge ist wichtig):

| Regel | Beispiel | Ergebnis |
| --- | --- | --- |
| `[access] function [Rückgabetyp] name(` | `global function blob f_pbus_getbinarydata (...)` | Funktion |
| `[access] subroutine name(` | `public subroutine of_foo()` | Subroutine |
| `event [owner::]name` | `event open;call super::open;…` | Event |
| `event owner::name` | `event dw_1::ue_getlookuprestriction;…` | Kontrollevent |
| `on owner.name` | `on w_abgang.create` | Kontrollevent |
| `type x from y within owner` | `type dw_1 from w_sys_dw_update_winevh` … `dw_1 within w_abgang` | Kontrolldeklaration |
| `global type X from Y` | `global type w_abgang from w_sys_dw_update_winevh` | Objektname + Vererbung |
| `global X X` | `global w_abgang w_abgang` | Objektname (Fallback) |

Weitere Eigenschaften:

* **Blöcke**: `forward … end forward` und `forward prototypes … end prototypes`
  markieren Einträge als `IsPrototype`.
* **Deduplizierung**: gleicher Name (inkl. Owner) wird nur einmal geführt;
  existiert zusätzlich eine echte Implementierung, ersetzt sie den Prototyp
  (dadurch springt `.srf` auf die Implementierung, nicht auf den Prototyp).
* **Sprungziel**: `PbDocument.FindMemberAtLine` liefert das Member, in dessen
  Bereich der Cursor steht (Grundlage für die automatische Dropdown-Auswahl).
* **Performance**: 2,14 MB / >44.000 Zeilen (`n_sys_bp.sru`) → 360 Members in
  **34 ms**.

### 5.3 Kodierung (`PbFileIO`)

1. UTF-8 mit BOM (`EF BB BF`) → UTF-8 mit BOM
2. UTF-16 LE/BE per BOM
3. sonst: strikte UTF-8-Prüfung (`throwOnInvalidBytes`) → UTF-8 ohne BOM
4. sonst: Windows-1252 (ANSI)

Beim Speichern wird die erkannte Kodierung wieder verwendet, BOM-Status bleibt
also erhalten. Gelesen/geschrieben wird über `File.ReadAllBytes`/`WriteAllText`.

### 5.4 Hauptfenster (`MainForm`)

* **Menü**
  * *Datei*: Projektordner öffnen… (Ctrl+O),
    Projektdatei öffnen (.pbsln/.pbproj)… (Ctrl+Shift+O),
    Einzelne Quelldatei öffnen…, Speichern (Ctrl+S),
    Alle speichern (Ctrl+Shift+S), Zuletzt geöffnet, Beenden
  * *Ansicht*: Source Explorer (F4), Fensterlayout zurücksetzen
  * *Extras*: Suchen… (Ctrl+F), Ersetzen… (Ctrl+H), Gehe zu Zeile… (Ctrl+G),
    Marker (setzen/entfernen, nächster/vorheriger, alle entfernen)
  * *Hilfe*: Über PBCodeTool… (zeigt Version und aktuelles Projekt)
* **Docking**: `Theme = VS2015LightTheme`, Dokument-Tabs oben,
  linke Spalte 340 px; Source Explorer wird beim Öffnen eines Projekts
  automatisch eingeblendet.
* **Dokumentverwaltung**: `Dictionary<string, EditorPanel>` nach vollem Pfad;
  erneutes Öffnen aktiviert den vorhandenen Tab. Beim Schließen eines Tabs
  wird aus dem Verzeichnis entfernt.
* **Statusleiste**: links „x Quelldateien · y Bibliotheken“, Mitte Pfad bzw.
  Meldung, rechts „Zeile n, Spalte m“ (wird auch beim Tab-Wechsel aktualisiert).
* **Schließen**: Bei ungespeicherten Änderungen Nachfrage (Ja/Nein/Abbrechen) –
  sowohl beim Schließen eines Tabs als auch der Anwendung.
* **Drag & Drop**: Ordner/Projektdatei öffnen Projekt, `.sr*`-Datei öffnet das
  Dokument (Formular und DockPanel als Drop-Ziele).
* **Fehlerbehandlung**: globaler Handler für UI-Thread- und AppDomain-Ausnahmen
  mit Meldungsdialog, damit das Werkzeug bei unerwarteten Fehlern nicht
  kommentarlos verschwindet.
* **Start**: `PBCodeTool.exe "<pfad>" [<pfad> …]` öffnet Projekt und/oder Dateien.

### 5.5 Source Explorer (`SourceExplorerPanel`)

* Tool-Fenster (`DockAreas = DockLeft | DockRight | DockBottom | Float`,
  `HideOnClose = true`, also Schließen = Ausblenden, wieder über *Ansicht*).
* Aufbau: Toolbar („Aktualisieren“, „Zuklappen“) → Filterzeile → `TreeView`.
* Filterfeld mit Cue-Banner („Nach Dateiname oder Pfad filtern…“, via
  `EM_SETCUEBANNER`); bei Eingabe wird eine Trefferliste aufgebaut (max.
  3.000 Treffer, gezählt werden alle, angezeigt die ersten 3.000), sonst der
  Verzeichnisbaum.
* **Regex-Umschalter**: Kleiner Button „*“ rechts im Suchfeld schaltet
  reguläre Ausdrücke an/ab (aktiv: Akzentblau mit weißem Stern, Tooltip
  erklärt den Zustand). Im Regex-Modus wird der Filter als `Regex`
  (IgnoreCase) auf den relativen Pfad angewendet; ungültige Muster meldet
  die Wurzelzeile als „ungültiger regulärer Ausdruck“, ohne abzustürzen.
  Der Cue-Banner wechselt mit dem Modus.
* **Treffer als Baum**: Die Trefferliste nutzt denselben Verzeichnisbaum wie
  die Normalansicht – Dateien in einem Verzeichnis sind Kindknoten des
  Verzeichnisknotens (Parent-Verzeichnisse verschachtelt). Nach dem Filtern
  werden alle Verzeichnisknoten automatisch aufgeklappt, damit die Treffer
  sichtbar bleiben.
* **Typfilter-Chips**: Unter dem Suchfeld liegt eine Leiste mit kleinen
  Quadern für die Objektarten (A, W, U, F, S, M, D, Q, P, J in den
  Icon-Farben) plus „Alle“-Zurücksetzen. Aktive Chips haben einen grünen
  Hintergrund mit kräftigerem Rand (Zustand auf einen Blick erkennbar),
  ausgeblendete Typen sind grau. Klick blendet eine Art aus/ein
  (Wurzelzeile zeigt „x von y Dateien“); Rechtsklick auf einen Chip bietet
  „Nur diesen Typ anzeigen“ und „Alle Typen anzeigen“.
  Die Leiste bricht bei schmalem Explorer um (zweizeilig) statt zu scrollen.
* Baum: Wurzelknoten „&lt;Projekt&gt; (n Dateien)“, darunter Verzeichnisse und
  Dateien; Ordner vor Dateien, jeweils alphabetisch (`TreeViewNodeSorter`).
* Icons werden zur Laufzeit gezeichnet: farbiges Kürzel je Objektart
  (A/W/U/F/S/M/D/Q/P/J/?) und Ordner-Icons; kein Ressourcenaufwand.
* Interaktion: Einzelklick öffnet (wie gewünscht), Enter und Doppelklick
  ebenfalls; Kontextmenü: Öffnen, Pfad kopieren, Im Explorer anzeigen,
  Aktualisieren. Tooltip je Datei: relativer Pfad, Objektart, Größe.

### 5.6 Code-Fenster (`EditorPanel`)

* Dokument-Tab (`DockAreas = Document | Float`, `HideOnClose = false`).
* Toolbar: Label „Funktion:“, Dropdown (380 px), Button „Neu analysieren“,
  rechts eine Infozeile „Objekt · Objektart · n Funktionen · n Events“.
* **Dropdown-Logik**
  * Befüllung aus `PbDocument.Parse` mit `Name · Art, Zeile n`
    (Kontrollevents als `owner.event`).
  * Auswahl → `JumpToMember`: Cursor + Selektion auf die Zeile,
    `DoSelectionVisible()` und Fokus.
  * Cursor-Bewegung → das umschließende Member wird automatisch selektiert
    (ohne erneuten Sprung; Rekursion über ein `_suppressMemberSelection`-Flag
    verhindert).
  * Nach Tipp-Pause (`TextChangedDelayed`, 400 ms) wird neu geparst und das
    Dropdown aktualisiert; zusätzlich manuell über „Neu analysieren“.
* **Editor**: Consolas 10,5 pt, Zeilennummern (`#2B91AF`), Selektion `#ADD6FF`,
  `HighlightingRangeType.VisibleRange` (nur sichtbarer Bereich wird
  hervorgehoben), keine Zeilenumbrüche. `ReservedCountOfLineNumberChars = 3`
  schafft links Platz für die Markersymbole.
* **Worthervorhebung**: Doppelklick ermittelt über `PointToPlace` das Wort unter
  dem Mauszeiger (`[A-Za-z0-9_$#%]`, mindestens 2 Zeichen) und setzt einen
  eigenen `TextStyle` (`#C8EEC8`) auf alle Vorkommen im Dokument, unabhängig
  von Groß-/Kleinschreibung. Einfacher Klick oder Esc entfernt die Hervorhebung
  wieder. Die Suche läuft über `string.IndexOf`; die Trefferpositionen werden
  über eine einmalig berechnete Zeilenanfang-Tabelle in Editorpositionen
  umgerechnet (kein Regex über das Gesamtdokument), maximal 5.000 Treffer.
* **Mehrfarbige Vorkommen-Markierungen** (Kontextmenü): Ein oder mehrere mit der
  Maus ausgewählte Wörter (auch Ausdrücke wie `global type`) lassen sich über
  Rechtsklick → *Alle Vorkommen markieren* → Farbe (Gelb, Rot, Grün, Hellblau,
  Orange) dauerhaft hervorheben. Jede Farbe ist eine eigene `TextStyle`-Schicht
  (`HighlightStyles`), sodass bis zu fünf Begriffe gleichzeitig farbig bleiben.
  * Gesucht wird getrimmt, ohne Beachtung der Groß-/Kleinschreibung und als
    ganzes Wort (Grenzprüfung nur, wenn der Begriff mit einem Wortzeichen
    beginnt/endet), maximal 5.000 Treffer je Begriff.
  * Ein Begriff hat genau eine Farbe: erneutes Markieren mit anderer Farbe
    ersetzt den alten Eintrag. *Markierung entfernen* löscht den Begriff unter
    dem Cursor bzw. die aktuelle Auswahl, *Alle Markierungen entfernen* räumt
    alle fünf Schichten ab.
  * Das Kontextmenü enthält zusätzlich Ausschneiden/Kopieren/Einfügen,
    Rückgängig/Wiederholen und Alles auswählen; die Einträge werden beim Öffnen
    passend freigeschaltet (Häkchen bei der aktiven Farbe). Ein Rechtsklick
    innerhalb der Auswahl erhält sie, außerhalb setzt er den Cursor dorthin.
  * Markierungen gelten je Dokument in der laufenden Sitzung (nicht persistiert,
    wie die Marker).
* **Marker**: Die FCTB-`Bookmarks` werden als farbige Punkte in der Randspalte
  gezeichnet; fünf Stile (`MarkerStyles`: Blau, Grün, Gold, Rot, Violett).
  * Klick in die linke Randspalte (`PbCodeEditor.WndProc` wertet
    `WM_LBUTTONDOWN` aus, ohne die Basis aufzurufen) setzt/entfernt einen Marker,
    ohne Cursor oder Auswahl zu verschieben. Doppelklick schaltet nur einmal.
  * Toolbar-Schaltfläche „Marker (n)“: Klick setzt/entfernt in der Cursorzeile,
    Dropdown wählt den aktiven Stil (mit farbigen 16×16-Symbolen), zeigt
    „Marker entfernen“, „Alle Marker entfernen“ sowie die Navigation.
  * Tastatur: Ctrl+F2 setzen/entfernen, Ctrl+Shift+F2 alle entfernen,
    F2/Shift+F2 nächster/vorheriger Marker (auch als Menü *Extras → Marker*).
  * Setzen auf einer bereits markierten Zeile mit anderem Stil ersetzt den
    Marker; gleicher Stil entfernt ihn.
* **Grenzen** (Performance-Schutz): Highlighting erst bis 512 KB,
  Parsing bis 4 MB, Nachfrage beim Öffnen über 8 MB.
* **Speichern**: Ctrl+S über Menü und direkt im Editor; Tab-Titel erhält ein
  `*` bei Änderungen; Encoding bleibt erhalten; `IsChanged`/Undo werden
  zurückgesetzt.

### 5.7 Syntaxhervorhebung (`PbSyntaxHighlighter`)

Farben am hellen VS-Schema; Reihenfolge so, dass Kommentare/Strings
Schlüsselwörter überdecken:

| Element | Farbe |
| --- | --- |
| Schlüsselwörter (`if`, `then`, `event`, `function`, `select`, …) | `#0000FF` |
| Datentypen (`string`, `long`, `datawindow`, …) | `#2B91AF` |
| Systemfunktionen (`messagebox(`, `getrow(`, …) | `#795E26` |
| Zahlen | `#098658` |
| Strings (`"…"` inkl. PB-Escape `~"`) | `#A31515` |
| Kommentare (`//…`) | `#008000` |
| `$PBExport…`-Kopfzeilen | grau, kursiv |

### 5.8 Design (`VsPalette`, `ModernLightTheme`)

* **Theme**: eigenes `ModernLightTheme` (leitet von `VS2015LightTheme` ab) mit
  flachem VS2022-Farbschema – keine Verläufe mehr: Fenstergrau `#F3F3F3`,
  Flächen weiß, Ränder `#DCDCDC`, Text `#1E1E1E`, gedämpft `#605E5C`,
  Hover `#E8F1FB`, Akzent `#0067C0`. Umgeschrieben werden `ColorPalette`
  (Dokument-Tabs, Auto-Hide-Leiste, Werkzeugfenster-Köpfe, Ränder) und die
  Skin-Verläufe (Tab-Streifen; `Start=End` = flache Fläche). Geometrie/Verhalten
  bleiben wie im VS2015-Theme.
* Farben auch für Menüs/Toolbars/Statusleiste über `VsPalette` (gleiche Werte);
  eigene `ProfessionalColorTable`/Renderer für MenuStrip, ToolStrips und
  Statusleiste (statt Office-Blau).
* Anwendungslsymbol: flaches, abgerundetes Quadrat in Akzentblau mit „PB“
  (statt Verlauf-Gradient).
* Laufzeit-generierte Typ-Icons für den Source Explorer (16×16, farbiges
  Kürzel je Objektart).

### 5.9 Einstellungen (`AppSettings`)

Zuletzt geöffnete Projekte (max. 10) werden in
`%APPDATA%\PBCodeTool\settings.txt` gespeichert (eine Zeile pro Pfad),
daraus wird das Untermenü *Datei → Zuletzt geöffnet* aufgebaut. Fehler beim
Lesen/Schreiben werden ignoriert (nur `Debug.WriteLine`), damit die Anwendung
nie an Einstellungen scheitert.

### 5.10 Editor-Erweiterungen (`PbCodeEditor`, `MarkerStyles`, `HighlightStyles`)

* `PbCodeEditor` leitet von `FastColoredTextBox` ab und überschreibt `WndProc`.
  Klicks mit `x < LeftIndent` (Zeilennummern-/Markerrand) werden abgefangen,
  in eine Zeile umgerechnet und über das Ereignis `GutterClicked` gemeldet.
  Die Basis wird bewusst nicht aufgerufen, damit Cursor und Auswahl erhalten
  bleiben; `WM_LBUTTONDBLCLK` wird ignoriert, damit ein Doppelklick nur einmal
  umschaltet.
* `WM_RBUTTONDOWN` wird ausgewertet, bevor das Kontextmenü öffnet: liegt der
  Klick innerhalb der aktuellen Auswahl, bleibt sie unverändert (Grundlage für
  „Alle Vorkommen markieren“); außerhalb wird der Cursor an die Klickstelle
  gesetzt.
* `MarkerStyles` kapselt die fünf Markerfarben, die Anzeigenamen („Stil 2 · Grün“),
  die Zuordnung Farbe → Stil und erzeugt die 16×16-Symbole für Toolbar und
  Menü.
* `HighlightStyles` hält die fünf Hintergrundfarben für Vorkommen-Markierungen
  (Gelb `#FFF3A3`, Rot `#FFC7CE`, Grün `#C6EFCE`, Hellblau `#D6E9FF`,
  Orange `#FFDDB5`) und erzeugt daraus `TextStyle`-Schichten. Die
  Hintergrundstile werden **vor** dem Syntax-Highlighter registriert, damit
  deren Farben die Syntaxstile nicht überdecken (FCTB priorisiert den zuerst
  registrierten Stil).
* `ColorSwatch` erzeugt die abgerundeten 16×16-Farbquadrate
  (`VsPalette.RoundedRectangle`) gemeinsam für Marker- und Markierungsmenüs.
* Marker leben in der FCTB-eigenen `Bookmarks`-Sammlung. Dadurch zeichnet die
  Bibliothek die Punkte selbst im Rand und stellt `GotoNextBookmark` /
  `GotoPrevBookmark` bereit; ein eigener Zeilen-Sync ist nicht nötig.

---

## 6. Änderungen an bestehenden Dateien

* `PBCodeTool.csproj`
  * `<CodePage>65001</CodePage>` (Quelldateien sind UTF-8; Umlaute in
    Literalen bleiben korrekt, auch falls ein BOM fehlt).
  * Drei `Reference`-Einträge mit `HintPath` auf `lib\…` und `Private=true`.
  * `Compile`-Einträge für alle neuen Dateien; `Form1`-Einträge entfernt.
* `Program.cs`: Startparameter (`args`), globales Ausnahme-Handling.
* `Properties/AssemblyInfo.cs`: Beschreibung gesetzt,
  Version auf `0.1.0.0` (Produkt-/Dateiversion).
* **Gelöscht**: `Form1.cs`, `Form1.Designer.cs` (Template-Formular, ersetzt
  durch `MainForm`). Da das Verzeichnis kein Git-Repository ist, gibt es keine
  Wiederherstellung – das Formular enthielt jedoch nur den Designer-Standard.
* **Neu**: `README.md` (Bedienung/Build/Struktur) und dieses Dokument.

---

## 7. Verifikation

Getestet gegen
`…\development-git\winev-2023 - bugfix_wi-11626791-Anpassung_ML_MDM`.

### 7.1 Projekt-Scan

| Kennzahl | Wert |
| --- | --- |
| Quelldateien | 21.437 |
| `.pbl`-Verzeichnisse | 63 |
| Verteilung | 12.665 `.srd`, 3.668 `.srw`, 2.930 `.sru`, 2.020 `.srf`, 132 `.srs`, 12 `.srm`, 4 `.srj`, 3 `.sra`, 2 `.srp`, 1 `.srq` |
| Dauer | 109 ms (nach Optimierung, siehe 8) |
| `.pbsln`/`.pbproj` | Name/Application/Bibliotheken korrekt gelesen (61 Bibliotheken) |

### 7.2 Parser-Stichproben

| Datei | Ergebnis |
| --- | --- |
| `w_abgang.srw` | 4 Members: `w_abgang.create` (Z11), `w_abgang.destroy` (Z16), `open` (Z21), `dw_1.ue_getlookuprestriction` (Z41); Objekt/Vererbung erkannt; 9 Controls |
| `f_pbus_getbinarydata.srf` | 1 Member, Zeile 8 (Prototyp durch Implementierung ersetzt) |
| `n_sys_bp.sru` (2,14 MB) | 360 Members, 34 ms |
| `pbdom.sra` | `pbdom.create` (Z18), `pbdom.destroy` (Z27) |
| `m_breadcrumbmenu.srm` | `clicked` (Z39) |
| `bitmap.srs` | 0 (reine Struktur, erwartet) |

### 7.3 UI-Smoke-Test

Temporäres Testprogramm (nicht Teil des Projekts), das `MainForm` in-process
startet, die Steuerelemente prüft und den Editor per `DrawToBitmap` rendert:

```
[OK] Fenstertitel -> pbls - PBCodeTool
[OK] DockPanel vorhanden
DockContents: SourceExplorerPanel:Source Explorer | EditorPanel:w_abgang.srw
[OK] Source Explorer / TreeView gefunden
Wurzelknoten: 'pbls   (21.437 Dateien)' Kinder=3  (DWM | WinEVDWM | winevn)
[OK] Editor-Dokument geöffnet, Tab-Text = w_abgang.srw
[OK] Dateiinhalt geladen (66 Zeilen), SyntaxHighlighter aktiv
[OK] Dropdown mit 4 Members inkl. Zeilennummern
[OK] Sprung zur Funktion -> Caret auf Zeile 41
ERGEBNIS: OK
```

Zusätzlich wurden Render-Snapshots von Hauptfenster und Editor visuell geprüft
(Menü, Explorer mit Filterzeile und Icons, Statusleiste, Syntaxfarben,
Dropdown-Beschriftung).

**Nicht** automatisiert getestet: interaktives Andocken/Floating per Maus,
Drag & Drop, sowie das Speichern gegen echte Projektdateien (bewusst
unterlassen, um keine WinEV-Quellen zu verändern – der Pfad ist identisch zum
Lesen, nur `WriteAllText` mit erkannter Kodierung).

### 7.4 Editor-Erweiterungen (Worthervorhebung und Marker)

Eigenes In-Process-Testprogramm gegen `w_abgang.srw`; Klicks werden per
`SendMessage` (`WM_LBUTTONDOWN`/`WM_LBUTTONDBLCLK`) in das Editorfenster
geschickt, Tastenkürzel über `ProcessCmdKey`:

```
[OK] Doppelklick setzt Worthervorhebung -> w_sys_dw_update_winevh
[OK] Stil an erster Stelle
[OK] Stil an zweiter Stelle (anderes Vorkommen)
[OK] Kein Stil an unpassender Stelle
[OK] Klick hebt Hervorhebung auf
[OK] Randspaltenklick setzt Marker -> 1 (Zeile 5)
[OK] Randspaltenklick verschiebt Cursor nicht
[OK] Zweiter Klick entfernt Marker
[OK] Drei Marker gesetzt, drei verschiedene Farben
[OK] Stilwechsel ersetzt Marker (neue Farbe)
[OK] F2/Shift+F2 werden behandelt und springen zum Marker
[OK] Ctrl+Shift+F2 entfernt alle Marker
[OK] Ctrl+F2 setzt Marker an der Cursorzeile
ERGEBNIS: OK
```

Gemessen mit `n_sys_bp.sru` (2.516.674 Zeichen, 44.506 Zeilen):

| Aktion | Dauer |
| --- | ---: |
| Worthervorhebung setzen (erster Durchlauf) | 170 ms |
| Wort wechseln | 23 ms |
| Hervorhebung aufheben | 9 ms |
| Drei Marker setzen | 9 ms |

Die Render-Snapshots zeigen die grüne Wortmarkierung und die farbigen
Markerpunkte (Blau, Grün, Gold) links neben den Zeilennummern; durch
`ReservedCountOfLineNumberChars = 3` überlappen sie die Nummern nicht.

### 7.5 Vorkommen-Markierungen (Kontextmenü)

Dasselbe Testprogramm prüft die Markierungen über das echte Kontextmenü
(`PerformClick` auf die Farb-Einträge) und per Reflexion auf den internen
Zustand:

```
[OK] Kontextmenü: Untermenü mit 5 Farben
[OK] Markieren: gelber Stil am ersten und zweiten Vorkommen
[OK] Markieren: Stil nicht an fremder Stelle
[OK] Markieren: zweiter Begriff in Rot, erste Farbe bleibt
[OK] Markieren: dritter Begriff in Grün
[OK] Kontextmenü: aktive Farbe angehakt
[OK] Kontextmenü: „Markierung entfernen“ bei markiertem Begriff aktiv
[OK] Markierung entfernen: gelber Stil weg, rot/grün bleiben
[OK] Rechtsklick in Auswahl behält Auswahl, außerhalb setzt Cursor
[OK] Alle Markierungen entfernen
[OK] Kontextmenü: Markieren auf Leerzeile deaktiviert
ERGEBNIS: OK
```

Die Bildschirmabzüge zeigen die fünf Farbquadrate im Untermenü, das Häkchen an
der aktiven Farbe sowie drei gleichzeitig markierte Begriffe (Gelb, Rot, Grün)
im Editor. Die Markierungssuche auf 2,5 MB nutzt dieselbe Zeilenanfang-Tabelle
wie die Worthervorhebung und bleibt damit im zweistelligen Millisekundenbereich.

### 7.6 Source-Explorer-Suche (Regex und Verzeichnisbaum)

Eigenes In-Process-Testprogramm (`SearchTest`), das den Explorer über Reflexion
steuert und den Baum prüft:

```
[OK] Regex-Button vorhanden -> *
[OK] Regex-Modus initial aus
[OK] Textsuche findet Treffer -> 23 Treffer für "abgang"
[OK] Treffer als Verzeichnisbaum
[OK] Regex-Modus an (Button in Akzentfarbe)
[OK] Regex \.srw$ findet Treffer -> 3.000 von 3.668 Treffern
[OK] Alle Treffer enden auf .srw
[OK] Exakte Regex: 1 Treffer
[OK] Parent = winevhw.pbl -> pbls > winevn > winevhw.pbl > w_abgang.srw
[OK] Ungültige Regex wird gemeldet
[OK] Keine Treffer gemeldet
[OK] Textsuche nach Ausschalten der Regex funktioniert erneut
ERGEBNIS: OK
```

### 7.7 Typfilter-Chips

`TypeFilterTest` prüft die Chip-Leiste im Explorer:

```
[OK] Chips mit Kürzeln vorhanden -> A, W, U, F, S, M, D, Q, P, J, Alle
[OK] Aktive Chips haben grünen Hintergrund
[OK] DataWindow-Dateien sichtbar -> 12665
[OK] Chip 'D' ausgeblendet -> 8.772 von 21.437 Dateien, kein .srd mehr im Baum
[OK] Chip 'D' ausgegraut; zweiter Klick blendet ein
[OK] Kontextmenü 'Nur diesen Typ anzeigen' -> nur DataWindow übrig
[OK] Chip 'Alle' setzt alle Typen zurück
ERGEBNIS: OK
```

Optisch geprüft per `PrintWindow`-Snapshot: eine Zeile bunter Kürzel-Chips
mit „Alle“-Reset direkt unter dem Suchfeld.

---

## 8. Beim Bauen gefundene und behobene Probleme

| Problem | Lösung |
| --- | --- |
| `SyntaxHighlighter.HighlightSyntax(Range)` existiert nicht | FCTB 2.16 bietet `HighlightSyntax(Language, Range)` und `(string, Range)`; beide überschreiben und auf eine gemeinsame Methode delegieren |
| `FastColoredTextBox.LeftIndent` ist schreibgeschützt | Zuweisung entfernt |
| `TreeView.TreeViewNodeSorter` verlangt `System.Collections.IComparer` | Vergleicher auf nicht-generisches Interface umgestellt |
| `on w_abgang.create` wurde nicht erkannt | Abschließendes `;`/`(` in den Regexen optional gemacht (PB exportiert beides) |
| Scan dauerte 1.768 ms | `DirectoryInfo.EnumerateFiles()` liefert `FileInfo` mit gecachten Attributen → 109 ms (16×) |
| Öffnen von `.pbsln` scannte das gesamte Repository | Projektwurzel wird auf das Verzeichnis der aufgelösten `.pbproj` gesetzt |
| Explorer-Toolbar zu eng (Filterfeld + 2 Buttons) | Filter als eigene Zeile unter der Toolbar, Buttons „Aktualisieren“/„Zuklappen“ |
| Status „Zeile -, Spalte -“ nach dem Öffnen | `CaretLine`/`CaretColumn`-Properties + Update beim Tab-Wechsel und `OnShown` |
| Schließen eines geänderten Tabs verwarf Änderungen | `FormClosing`-Abfrage je Dokument; beim Beenden der Anwendung wird doppelte Nachfrage per `_isClosing`-Flag vermieden |
| Worthervorhebung per `Range.SetStyle(regex)` über das ganze Dokument dauerte 371–566 ms (2,5 MB) | Ersetzt durch `IndexOf`-Suche mit fortgeschriebener Zeile/Spalte und `Range.SetStyle` je Treffer → 87 ms, Wortwechsel 19 ms |
| Markierungsfarben waren im Screenshot unsichtbar (nur Syntaxfarbe) | FCTB priorisiert den zuerst registrierten Stil: Markierungs- und Worthervorhebungsstile werden jetzt **vor** dem `PbSyntaxHighlighter` registriert (vorher wurden sie beim Laden nachträglich überschrieben) |
| Erster Performancetest der Markierungssuche brauchte `PositionToPlace` je Treffer (541 ms) | Einmalige Zeilenanfang-Tabelle (`\n`-Offsets) und Umrechnung per Binär-/Linearsuche → 170 ms erster Durchlauf, 23 ms Wortwechsel |
| `TextStyle`-Konstruktor: erster Parameter ist der Vordergrund | Markierungen nutzen `new TextStyle(null, backgroundBrush, …)`; vorher wurde versehentlich der Vordergrund eingefärbt |
| `MouseDoubleClick` kam in automatisierten Klick-Tests nicht an | Zusätzlich `MouseDown` mit `e.Clicks >= 2` als Fallback; im echten Fenster greift weiterhin `MouseDoubleClick` |

---

## 9. Performance-Maßnahmen

* Datei-Scan über `FileInfo`-Cache (siehe oben), iterative Suche statt Rekursion.
* Baum wird komplett in `BeginUpdate`/`EndUpdate` aufgebaut und einmal sortiert.
* Filter arbeitet auf der flachen Dateiliste und ist auf 3.000 Treffer begrenzt.
* Editor: Highlighting nur für den sichtbaren Bereich, ab 512 KB abgeschaltet;
  Parsing ab 4 MB abgeschaltet; Nachfrage über 8 MB.
* Worthervorhebung und Vorkommen-Markierungen: Text-Snapshot und
  Zeilenanfänge werden zwischengespeichert und bei `TextChanged` verworfen;
  Suche linear mit `IndexOf` statt Regex über das Gesamtdokument; Abbruch nach
  5.000 Treffern.
* Parser: kompilierte Regexe, lineare Prüfung mit frühem `continue`,
  keine Objekterzeugung für nicht passende Zeilen.

---

## 10. Bekannte Grenzen

1. **Binäre `.pbl` werden nicht gelesen.** Voraussetzung sind exportierte
   Quellen (im WinEV-Projekt als `.pbl`-Verzeichnisse vorhanden).
2. **Kein Layout-Speichern.** Die Fensteranordnung wird bei jedem Start neu
   aufgebaut (Source Explorer links, 340 px).
3. **Keine projektweite Suche / „Gehe zur Definition“.**
4. **Ein Parser pro Datei, keine Semantik.** Vererbung, `super::`-Aufrufe und
   Include-/Bibliotheksgrenzen werden (noch) nicht aufgelöst.
5. **DataWindow-Syntax (`.srd`) wird nur als Text angezeigt**, nicht strukturiert
   analysiert (Funktionsliste bleibt dort leer).
6. **Speichern** ist implementiert, aber nicht gegen echte Projektdateien
   verifiziert (siehe 7.3).
7. **Marker werden nicht persistiert.** Sie gelten nur für das geöffnete
   Dokument in der laufenden Sitzung; ein erneutes Öffnen startet ohne Marker.
8. **Worthervorhebung** findet nur ganze Wörter (keine Teilwörter) und ist auf
   5.000 Treffer begrenzt; sie folgt Änderungen am Text nicht automatisch
   (beim Klick/Doppelklick wird sie neu berechnet).
9. **Vorkommen-Markierungen** gelten ebenfalls nur je Dokument/Sitzung und
   werden nicht in der Datei gespeichert. Nach Textänderungen kann die
   Markierung stellenweise verschwinden (FCTB verwirft Stile im geänderten
   Bereich); der Eintrag bleibt aber im Menü löschbar. Markierter Text wird
   auf dem farbigen Hintergrund in der Standardfarbe gezeichnet (die
   Syntaxfarbe wird dabei überdeckt).

---

## 11. Bedienung in Kurzform

1. `PBCodeTool\bin\Debug\PBCodeTool.exe` starten.
2. *Datei → Projektdatei öffnen* auf `…\winev.pbsln` (oder auf den
   `pbls`-Ordner / eine `.pbproj`) – alternativ Ordner/Datei ins Fenster ziehen.
3. Im **Source Explorer** Datei anklicken → sie erscheint als Tab. Im
   Suchfeld kann der Button „*“ reguläre Ausdrücke aktivieren; Treffer werden
   als Baum mit Verzeichnis-Elternknoten angezeigt (automatisch aufgeklappt).
   Die Chip-Leiste darunter blendet Objektarten (D = DataWindow usw.) ein/aus.
4. Oben im Code-Fenster im Dropdown **Funktion** eine Funktion/ein Event
   wählen → Cursor springt zur Definition.
5. *Extras → Suchen/Ersetzen/Gehe zu Zeile* oder Ctrl+F/Ctrl+H/Ctrl+G;
   Ctrl+S speichert die aktive Datei.
6. Doppelklick auf ein Wort hebt alle Vorkommen hervor (Esc oder Klick hebt
   auf). Klick in die Randspalte setzt einen farbigen Marker; die Farbe wählt
   man über den Pfeil der Schaltfläche „Marker“ in der Toolbar. F2/Shift+F2
   springen zwischen Markern, Ctrl+Shift+F2 entfernt alle.
7. Ein oder mehrere Wörter mit der Maus auswählen, rechtsklicken →
   *Alle Vorkommen markieren* → Farbe (Gelb/Rot/Grün/Hellblau/Orange). Mit
   *Markierung entfernen* verschwindet der Begriff unter dem Cursor bzw. die
   aktuelle Auswahl, mit *Alle Markierungen entfernen* alle farbigen Stellen.

Build:

```
msbuild PBCodeTool\PBCodeTool.csproj /p:Configuration=Debug
msbuild PBCodeTool\PBCodeTool.csproj /p:Configuration=Release
```

---

## 12. Sinnvolle nächste Schritte

1. **Objekt-Explorer** (rechts andocken): Objekte je Bibliothek mit ihren
   Funktionen/Events/Kontrollen; der Parser liefert `Controls` bereits.
2. **Layout-Persistenz** (`DockPanel.SaveAsXml`/`LoadFromXml` mit
   `DeserializeDockContent`; Dokumente dabei bewusst nicht wiederherstellen).
3. **Projektweite Suche** (Name/Inhalt) mit Ergebnisliste; Klick springt in
   Datei und Zeile.
4. **„Gehe zur Definition“** über Dateigrenzen: Member-Index über alle Dateien
   (Name → Datei+Zeile), Auflösung von `owner.function()` und `super::`.
5. **DataWindow-Analyse**: Spalten/Bänder aus `.srd` parsen (Objekt-/DW-Explorer).
6. **Optional PBL-Unterstützung**: Export über installiertes PowerBuilder
   (ORCA-API) oder ein PBL-Reader – nur falls Projekte ohne Quellordner
   analysiert werden müssen.
7. **Feinschliff**: Merken der zuletzt geöffneten Datei je Projekt,
   „Alle zuklappen/aufklappen“ im Baum, Sprungziel mittig zentrieren,
   Sitzungs-Wiederherstellung.
8. **Marker merken**: Marker je Datei (z. B. in einer `.pbtool`-Datei neben dem
   Projekt) speichern und beim Öffnen wiederherstellen.
9. **Farbige Markierungen ausbauen**: Markierungen nach Textänderungen
   automatisch nachziehen (bei `TextChanged` neu anwenden), optional eine
   Legende/Liste der aktiven Markierungen und einstellbare Farben.
