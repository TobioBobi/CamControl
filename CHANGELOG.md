# Änderungen

## 1.5.1 – in Vorbereitung

- Entwicklungsanleitung für Codex Cloud und Windows-Prüfungen vor dem Pull
  Request ergänzt.
- CamDummy zeigt für lokale PTZ-Tests ein steuerbares
  360°-Innenraumpanorama.
- CamDummy bietet Standardpresets und speichert eigene Blickrichtungen samt
  Zoom über einen Neustart hinweg.
- `--camdummy` startet CamControl mit direkter Verbindung zu CamDummy und
  einer eigenen Konfiguration für Tastenzuordnungen und automatische Positionen.
- Italienische und russische Oberfläche einschließlich Einrichtung, Einstellungen, Hilfe und Datenschutz.

Hinweise zur Vorbereitung: [Release 1.5.1](docs/release-1.5.1.md).

## 1.5.0 – vorbereitet am 22. November 2026

- Kameras per ONVIF im lokalen Netzwerk finden und auswählen.
- Eine ausgewählte Kamera nach einem DHCP-Adresswechsel automatisch wiedererkennen.
- Die Kameraeinrichtung bietet zuerst die Netzwerksuche und daneben einen direkten
  Einstieg zur manuellen IPv4-Eingabe. Bei eingerichteten Kameras zeigt der Tab
  die gespeicherte Adresse und die Einrichtungsart.

Hinweise zur Vorbereitung und Abnahme: [Release 1.5.0](docs/release-1.5.0.md).

## 1.4.1 – vorbereitet am 8. November 2026

- Repository-Konfiguration für Engineering-Skills ergänzt: GitHub Issues,
  fünf Standard-Triage-Labels und Regeln für Glossar und Architekturentscheidungen.
- Hauptfenster merkt sich im Kamerabetrieb Größe, Position und Maximierung
  sowie die letzte brauchbare Vollansichtsgröße über Neustarts hinweg.
  Minimierte Fenster starten sichtbar; gespeicherte Maße werden an die aktuelle
  Monitorarbeitsfläche angepasst. Demo-Fensterdaten bleiben getrennt.

Hinweise zur Vorbereitung und Abnahme: [Release 1.4.1](docs/release-1.4.1.md).

## 1.4.0 – vorbereitet am 31. Oktober 2026

- Automatische Voll-, Kompakt- und Minimalansicht mit Kachelblock, horizontaler
  Leiste oder vertikaler Spalte. Alle sieben Presets bleiben direkt bedienbar.
- Kleine Richtungstasten und Zoomtasten als Zwischenstufe; Layoutwechsel stoppen
  laufende manuelle Eingaben und geben den Mausfang frei.
- Rückkehr zur letzten Vollansichtsgröße und Position mit einem Klick; kurze
  Presetnamen mit vollständigen Tooltips und zugänglichen Beschriftungen.
- Hinweise und Kamerafehler werden nur in der Vollansicht angezeigt.
  Die Demovorschau vergrößert das Fenster nicht mehr automatisch.
- Pfeil- und Zoomtasten der Leiste sind direkt nebeneinander ausgerichtet;
  schmale Spalten blenden die Steuerung bei ausreichender Höhe zuverlässig ein.
- In eingeschränkten Arbeitsbereichen bleiben alle Steuerelemente der Vollansicht
  durch Scrollen erreichbar. Demo-Bewegung und Zoom laufen auch bei ausgeblendeter
  Vorschau weiter; mehrere Vorschauen verwenden denselben Simulationstakt.

Hinweise zur Vorbereitung und Abnahme: [Release 1.4.0](docs/release-1.4.0.md).

## 1.3.0 – vorbereitet am 22. Oktober 2026

- Deutsche, englische und spanische Oberfläche einschließlich Einrichtung, Hilfe,
  Datenschutz, Demo, Fehlermeldungen und Screenreader-Beschriftungen.
- Automatische Spracherkennung und gespeicherte Auswahl unter
  „Einstellungen > Sprache / Language“; Änderungen gelten beim nächsten Start.
- Gemeinsame Sprachressourcen als Grundlage für weitere Übersetzungen.
- Version und Release Notes werden bereits in Feature-/Fix-Branches für die
  gemeinsame Zielversion vorbereitet. Die CI prüft Projektversion,
  MSIX-Manifestvorlage und Store-Versionshinweise vor dem Merge.

Hinweise zur Vorbereitung und Abnahme: [Release 1.3.0](docs/release-1.3.0.md).

## 1.2.2 – 22. Oktober 2026

- Deutsche Store-Versionshinweise werden aus der passenden Release-Datei
  geprüft und automatisch mit dem Paket eingereicht.

Hinweise zur Vorbereitung und Abnahme: [Release 1.2.2](docs/release-1.2.2.md).

## 1.2.1 – 22. Oktober 2026

- Unnötiges Neuzeichnen bei der Kamerabedienung reduziert: Preset-Beschriftungen
  werden weiterverwendet; unveränderte Farben und Titelleisten werden nicht
  erneut aktualisiert.
- Automatische Microsoft-Store-Einreichung nach erfolgreichen Builds und Tests
  für Releases auf `master`; Änderungen werden zuvor auf `develop` gesammelt.

Hinweise zur Vorbereitung und Abnahme: [Release 1.2.1](docs/release-1.2.1.md).

## 1.2.0 – 15. Oktober 2026

- Neue, kompakte WPF-Oberfläche mit großen Preset-Tasten und gruppierter
  Richtungs- und Zoomsteuerung.
- Einheitliche Gestaltung von Einstellungen, Preset-Editor, Einrichtung und
  Bestätigungsdialogen.
- Dunkles Farbschema als Standard. Dunkel, Hell und Windows-Einstellung sind
  unter „Einstellungen > Darstellung“ auswählbar und werden gespeichert.
- Passende Titelleiste und Berücksichtigung von Windows-Kontrastdesigns.
- Verbesserte Abstände und Ausrichtung; zweizeilige Kamerafehler erzeugen bei
  normaler Fenstergröße keinen unnötigen Scrollbalken.
- Kamera-IP, Preset-Namen und -Zuordnungen sowie automatische Positionen werden
  im bisherigen Format weiterverwendet. Kamera-Protokoll und Tastenkürzel
  bleiben erhalten.

Hinweise zur Vorbereitung und Abnahme: [Release 1.2.0](docs/release-1.2.0.md).
