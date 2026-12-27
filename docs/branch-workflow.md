# Branches und Veröffentlichungen

Änderungen werden vor einer gemeinsamen Veröffentlichung auf `develop`
gesammelt:

```text
feature/* oder fix/* → develop → master → Microsoft Store
```

Branches, Implementierung, Prüfungen, Commits und Pushes werden vor dem Pull
Request fertig vorbereitet. Für andere Zielbranches als `develop` ist zur
Erstellung eines PRs einschließlich Drafts eine ausdrückliche Freigabe nötig.

## Änderungen entwickeln und prüfen

1. Einen neuen `feature/...`- oder `fix/...`-Branch vom aktuellen `develop`
   erstellen.
2. Bereits im Feature-/Fix-Branch die Release-Vorbereitung erledigen: gemeinsame
   Zielversion festlegen beziehungsweise von `develop` übernehmen, Projektversion,
   MSIX-Manifestvorlage, `CHANGELOG.md`, `docs/release-<Version>.md` und aktuelle
   Paketbeispiele in `docs/msix.md` pflegen. Die Zielversion muss höher als auf
   `master` sein; die MSIX-Version besteht aus der App-Version plus `.0`.
   Für mehrere Features eines Releases dieselbe Zielversion verwenden und die
   vorhandenen Hinweise ergänzen. Nicht für jedes Feature erneut hochzählen.
   Parallele Branches vor dem Merge auf die gemeinsame Zielversion abstimmen.
3. In der Release-Datei den Abschnitt `## Text für „Neu in dieser Version“`
   mit dem deutschen Store-Text vervollständigen. Historische Release-Dateien
   unverändert lassen. Die Änderung als Pull Request mit **Zielbranch `develop`**
   einreichen; Versionsänderungen und Release Notes gehören in diesen PR.
4. Die Windows-CI prüft vor dem Merge die höhere Zielversion gegenüber `master`,
   die Übereinstimmung mit der Manifestvorlage und die passenden Store-Hinweise.
   Sie baut Debug und Release, führt die automatischen Prüfungen aus
   und erzeugt ein unsigniertes x64-MSIX-Testpaket als GitHub-Artifact.
5. Nach Review nach `develop` mergen. Auch der gesammelte Stand wird dort
   erneut gebaut und getestet. Mehrere kleine Fixes können so gemeinsam unter
   Windows geprüft werden, ohne eine Store-Version einzureichen.

Lokale Prüfung vor dem PR (gegebenenfalls zuerst `git fetch origin master`):

```powershell
python packaging/check_release.py --base-ref origin/master
python -m unittest discover -s Tests/StoreSubmissionCheck -v
```

Die CI lädt die Git-Historie für den Versionsvergleich. Auf einem Push nach
`master` vergleicht sie mit dem vorherigen `master`-Commit; beim manuellen
Prüflauf auf `master` prüft sie die Konsistenz des bestehenden Releases.

## Windows-Checks vor dem Pull Request

Wenn du für die Windows-Prüfungen GitHub Actions nutzt, pushe den vorbereiteten
Arbeitsbranch und starte den vorhandenen Workflow für genau diesen Branch.
Ersetze den Beispielbranch durch den gepushten Branch.

```bash
gh workflow run dotnet-desktop.yml --repo TobioBobi/CamControl --ref feature/mein-arbeitsbranch
```

Alternativ unter **Actions → Build and tests → Run workflow** den Arbeitsbranch
auswählen. Die Ausführung muss zum gepushten Commit gehören. Prüfe den
Windows-Build, die Tests und das MSIX-Paket anhand dieses Laufs.

## Review und Abschluss

1. Vor der PR-Erstellung die vorgesehenen Prüfungen abschließen und den finalen
   Diff unabhängig gegen die Projektregeln und die vereinbarten Anforderungen
   prüfen lassen. Bei Dokumentationsänderungen Aussagen über Voraussetzungen
   und Abläufe mit den einschlägigen Anleitungen, Skripten oder der CI-Definition
   abgleichen. Berechtigte Befunde beheben und die Korrekturen unabhängig prüfen
   lassen. Sobald das Review für den gepushten Commit keine offenen Befunde
   ergibt, den PR nach `develop` eigenständig erstellen. Das beim Öffnen
   gestartete externe Review prüft spätere Commits nicht erneut. Falls verfügbar,
   für die Beschreibung den PR-Skill verwenden.
2. In der **Codex Review Summary** von `chatgpt-codex-connector` den Status,
   den geprüften Commit und den Review-Auslöser prüfen. Ein GitHub-Review des
   Bots mit Commit-Angabe kann dieselbe Zuordnung belegen. Der geprüfte Commit
   muss mit dem Head-Commit des PRs zum Start des erwarteten Durchlaufs
   übereinstimmen. Ein Daumen-hoch des Bots zählt als Review ohne Findings,
   wenn es diesem Durchlauf eindeutig zugeordnet ist.
   Bei fehlendem oder fehlgeschlagenem Review bleibt der PR offen.
   Nach 20 Minuten ohne Abschluss den Blocker melden. Bei erkennbarem
   Fortschritt im laufenden Review weiter warten.
3. Berechtigte Findings beheben, passend prüfen und die Korrekturen pushen.
   Nachweisliche Fehlalarme im PR begründen. Bei fachlicher Unsicherheit vor
   dem Merge anhalten. Nach diesen Korrekturen genügt das ausgewertete
   ursprüngliche Review, solange die GitHub-Regeln den Merge erlauben.
4. Vor dem Merge den Erfolg aller relevanten CI-Prüfungen für den aktuellen
   PR-Stand sowie die GitHub-Merge-Voraussetzungen prüfen. Für einen freigegebenen
   Implementierungsablauf Auto-Merge verwenden, sofern verfügbar, oder regulär
   mergen, sobald alle Voraussetzungen erfüllt sind. Für den Merge nach
   `master` gilt die gesonderte Freigabe zur Store-Veröffentlichung.
5. Den PR bis zum tatsächlichen Merge verfolgen. CI-Fehler aus der Änderung
   beheben, passend prüfen und die Checks für den neuen Commit abwarten.
   Nach dem Merge prüfen, ob das zugehörige erledigte Issue geschlossen ist,
   und es bei Bedarf gemäß
   [Issue-Anleitung](agents/issue-tracker.md) schließen.

## Eine gesammelte Version veröffentlichen

Version, Dokumentation und Versionshinweise sind bereits auf `develop`
vollständig vorbereitet und geprüft. Ein Release erfordert keine zusätzlichen
Versions- oder Dokumentations-Commits.

1. Für den abgenommenen Stand einen Release-PR **von `develop` nach `master`**
   öffnen und die CI abwarten.
2. Den Release-PR nach `master` mergen. Das ist der einzige Veröffentlichungsschritt.
   Bei eingerichteter Store-Automatisierung
   baut und testet dieser Push erneut, erstellt das Store-Paket und reicht es
   zur Zertifizierung ein. Microsoft veröffentlicht nach erfolgreicher Prüfung.

Store-Einreichungen sind ausschließlich bei einem **Push auf `master`**
vorgesehen. Pull Requests, Pushes auf `develop` und manuelle Workflow-Läufe
veröffentlichen nichts. Die Microsoft-Anbindung und GitHub-Variablen/Secrets
müssen vor dem ersten automatischen Release eingerichtet sein. Die Anleitung
zur Store-Automatisierung steht nach deren Integration in
`docs/store-deployment.md`.

`develop` ist ein dauerhafter Sammelbranch. Beim Release den normalen
**Merge-Commit** verwenden, damit die Historie zwischen `develop` und `master`
erhalten bleibt. Wenn `master` zusätzliche Änderungen enthält, diese zurück
nach `develop` mergen, bevor die nächste Änderung davon abgezweigt wird.

## Dringende Korrekturen

Bei Bedarf einen `hotfix/...`-Branch vom aktuellen `master` erstellen und den
Fix einschließlich höherer Version, Manifest, Changelog und Release Notes im
Hotfix-Branch vorbereiten und per PR nach `master` bringen. Auch dieser Merge
startet nach Einrichtung die Store-Pipeline. Anschließend `master` zurück nach
`develop` mergen, damit der Fix und seine Release-Datei im Sammelbranch enthalten
sind. Eine bereits höhere kommende Zielversion auf `develop` dabei beibehalten.
