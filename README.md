# PBCodeTool

Werkzeug zur Analyse von PowerBuilder-Quellcode. Die Oberfläche orientiert sich an
Visual Studio: Menüleiste, andockbare Werkzeugfenster (auch als eigenes Fenster
abkoppelbar) und Dokumente mit Tabs – in einem flachen, modernen Farbschema im
Stil von Visual Studio 2022 (hell, klare Linien, dezente Ränder).

## Funktionsumfang (Grundgerüst)

* **PowerBuilder-Projekt öffnen**
  * Projektordner (Verzeichnis mit exportierten Quellen bzw. `.pbl`-Verzeichnissen)
  * Projektdatei `.pbsln`, `.pbproj` (Bibliotheksliste wird eingelesen) sowie `.pbt`/`.pbw`
  * alternativ per Drag & Drop auf das Hauptfenster
  * oder per Kommandozeile: `PBCodeTool.exe "<Projektordner>" "<Datei.srw>"`
* **Source Explorer** (links angedockt)
  * Baum aller `.sr*`-Quelldateien, gruppiert nach Verzeichnis/Bibliothek
  * Icons je Objektart (W=Window, U=UserObject, F=Function, S=Structure, M=Menu, D=DataWindow, ...)
  * Filterfeld (Name oder Pfad), umschaltbare **Regex-Suche** (Button „*“
    rechts im Suchfeld); Treffer erscheinen als Baum unter ihren
    Verzeichnis-Elternknoten (automatisch aufgeklappt)
  * **Typfilter-Chips** unter dem Suchfeld: Objektarten (A/W/U/F/S/M/D/Q/P/J)
    per Klick aus/eingeblendet, Rechtsklick: „nur dieser Typ“/„alle anzeigen“,
    Chip „Alle“ setzt zurück
  * Kontextmenü (Öffnen, Pfad kopieren, Im Explorer zeigen)
  * Einzelklick auf eine Datei öffnet sie im Code-Fenster
* **Code-Fenster** (Dokument-Tab)
  * Editor mit Zeilennummern, Syntaxhervorhebung für PowerScript
  * **Doppelklick auf ein Wort** hebt alle Vorkommen im Dokument mit grünem
    Hintergrund hervor (Groß-/Kleinschreibung egal); einfacher Klick oder Esc
    hebt die Hervorhebung wieder auf
  * **Alle Vorkommen markieren**: Text mit der Maus auswählen, Rechtsklick →
    „Alle Vorkommen markieren“ → Farbe (Gelb, Rot, Grün, Hellblau, Orange).
    Bis zu fünf Begriffe bleiben gleichzeitig farbig; „Markierung entfernen“
    löscht den Begriff unter dem Cursor, „Alle Markierungen entfernen“ alle
  * **Marker** (Lesezeichen) in fünf Farben: Klick in die linke Randspalte oder
    Ctrl+F2 setzt/entfernt einen Marker, F2/Shift+F2 springen zum nächsten/vorherigen,
    Ctrl+Shift+F2 entfernt alle; die Farbe wird über die Schaltfläche „Marker“
    in der Toolbar gewählt
  * **Dropdown "Funktion" am oberen Rand**: listet alle Funktionen, Subroutinen und Events
    der Datei mit Zeilennummer; Auswahl springt zur Definition. Beim Bewegen des Cursors
    wird automatisch das umschließende Member angezeigt.
  * Suchen/Ersetzen/Gehe zu Zeile (Ctrl+F / Ctrl+H / Ctrl+G), Speichern (Ctrl+S)
  * Kodierung wird beim Lesen erkannt und beim Speichern beibehalten (UTF-8 mit/ohne BOM, Windows-1252)
* **Menüs**: Datei (Öffnen, Zuletzt geöffnet, Speichern), Ansicht (Source Explorer, Layout
  zurücksetzen), Extras (Suchen, Ersetzen, Gehe zu Zeile, Marker), Hilfe

## Voraussetzungen

* Windows, .NET Framework 4.7.2
* Visual Studio (getestet mit VS 2026) oder MSBuild

## Build

In Visual Studio `PBCodeTool.slnx` öffnen und starten, oder:

```
msbuild PBCodeTool\PBCodeTool.csproj /p:Configuration=Debug
```

Die Anwendung liegt danach unter `PBCodeTool\bin\Debug\PBCodeTool.exe`.

## Verwendete Bibliotheken

Die DLLs liegen unter `PBCodeTool\lib` (kein NuGet-Restore nötig):

| Bibliothek | Zweck |
| --- | --- |
| DockPanelSuite 3.1.1 + ThemeVS2015 | Andockbare/floating Fenster; Farbschema über eigenes flaches `ModernLightTheme` im VS2022-Stil |
| FastColoredTextBox 2.16.24 | Code-Editor mit Syntaxhervorhebung |

## Projektstruktur

```
PBCodeTool/
  MainForm.cs / MainForm.Designer.cs   Hauptfenster (Menü, DockPanel, Statusleiste)
  AppSettings.cs                       Zuletzt geöffnete Projekte (%APPDATA%\PBCodeTool)
  PowerBuilder/
    PbProject.cs                       Projekt öffnen + Ordner nach Quellen scannen
    PbParser.cs                        Zeilenbasierter Parser (Funktionen/Events + Zeilennummern)
    PbSourceFile.cs / PbSourceKind.cs  Datei- und Typmodell
    PbFileIO.cs                        Kodierungserkennung beim Lesen/Schreiben
  UI/
    SourceExplorerPanel.cs             Source Explorer (DockContent)
    EditorPanel.cs                     Code-Fenster mit Funktions-Dropdown, Markern und Markierungen (DockContent)
    PbCodeEditor.cs                    FastColoredTextBox mit Randspalten- und Rechtsklickbehandlung
    MarkerStyles.cs                    Markerfarben und Toolbar-Symbole
    HighlightStyles.cs                 Fünf Hintergrundfarben für Vorkommen-Markierungen
    ColorSwatch.cs                     Gemeinsame 16×16-Farbquadrate für Menüs/Toolbar
    PbSyntaxHighlighter.cs             Syntaxhervorhebung für PowerScript
    VsPalette.cs                       Farben, Renderer, Icons
```

## Bekannte Einschränkungen / nächste Schritte

* Binäre `.pbl`-Bibliotheken werden nicht direkt gelesen – benötigt werden exportierte
  Quellen (die PB-"unversioned source"-Verzeichnisse mit `.pbl`-Ordnern funktionieren).
* Das Fensterlayout wird noch nicht gespeichert.
* Marker und farbige Vorkommen-Markierungen werden nicht mit der Datei gespeichert;
  sie gelten nur für die geöffnete Sitzung.
* Geplant: Objekt-Explorer, Navigation "Gehe zur Definition" über Dateigrenzen,
  Suche über das gesamte Projekt, Layout-Persistenz.
