# Projektworkflow

- Für Implementierung, Windows-CI, Review, Merge und Issue-Abschluss den
  [Branch-Workflow](docs/branch-workflow.md) lesen. Für die Wahl der Prüfungen
  unter Windows oder in Codex Cloud siehe [README](README.md#development).
- Projektinformationen aus dem Git-Checkout und GitHub beziehen. Dateien,
  CLI und APIs für Quellcode, Logs und Status bevorzugen. UI-Automation für
  visuelle Abnahme oder Schritte ohne geeignete Schnittstelle verwenden.

- Neue Pull Requests (auch Drafts) nur nach ausdrücklichem Okay des Nutzers
  erstellen. Branches anlegen, Änderungen implementieren, prüfen, committen
  und pushen bleiben autonom erlaubt. Vor der PR-Freigabe den fertigen Stand
  vorbereiten, da das bei PR-Erstellung gestartete Review spätere Commits
  nicht erneut prüft.

- Änderungen auf `feature/...` oder `fix/...` von `develop` entwickeln und per
  Pull Request nach `develop` bringen. Veröffentlichungen erfolgen durch Merge
  von `develop` nach `master`.
- Bereits im Feature-/Fix-Branch die gemeinsame Zielversion des geplanten Releases
  verwenden. Die Version muss höher als auf `master` sein. Wenn `develop` bereits
  eine kommende Zielversion hat, diese übernehmen; nicht für jedes Feature erneut
  erhöhen. Parallel laufende Branches auf dieselbe Zielversion abstimmen.
- Projektversion in `CamControl/CamControl.csproj`, MSIX-Version in
  `packaging/AppxManifest.xml` (App-Version plus `.0`), `CHANGELOG.md`,
  `docs/release-<Version>.md` und aktuelle Paketbeispiele in `docs/msix.md`
  gemeinsam pflegen. Bestehende Hinweise zur Zielversion ergänzen; historische
  Release-Dateien unverändert lassen.
- Der deutsche Store-Text steht unter `## Text für „Neu in dieser Version“` in
  der Release-Datei. Er muss vor dem Merge vollständig sein.
- Release-Vorbereitung mit `python packaging/check_release.py --base-ref origin/master`
  und `python -m unittest discover -s Tests/StoreSubmissionCheck -v` prüfen.
  Für Codeänderungen zusätzlich die passenden Build-/App-Prüfungen aus `README.md`
  ausführen. Details: `docs/branch-workflow.md`.
- Beim Release keine nachträglichen Versions- oder Dokumentationsänderungen auf
  `master` vornehmen. Der Merge veröffentlicht den vorbereiteten Stand automatisch.

## Agent skills

### Issue tracker

Issues und Spezifikationen liegen in GitHub Issues unter
TobioBobi/CamControl. Siehe `docs/agents/issue-tracker.md`.

### Triage labels

Wir verwenden die fünf Standard-Triage-Labels.
Siehe `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` und `docs/adr/`.
Siehe `docs/agents/domain.md`.
