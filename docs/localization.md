# Localization

CamControl uses .NET ResourceManager with a complete English base resource and
German, Spanish, Italian and Russian satellite resources. `NeutralLanguage` is `en`. There are no additional
localization packages or online translation services.

`LanguageSettings.Initialize()` runs before any application window is created.
It loads `language.json`, resolves Windows UI culture or the explicit preference,
then sets the current and default thread UI cultures. Missing, unreadable,
malformed and unsupported preferences use the Windows setting. Unsupported
Windows languages fall back to English. Spanish regions such as Spain, Mexico
and Argentina share the `es` translation. Italian regional variants such as
Italy and Switzerland share the `it` translation. Russian regional variants,
including Russia, Kazakhstan and Belarus, share the `ru` translation. Regional formatting (`CurrentCulture`)
is preserved.

The settings dialog saves a pending preference and keeps the current UI language
until the next launch. It does not restart the application. Navigation uses enum
IDs independently of translated titles. User preset names, keyboard shortcuts,
camera protocol commands and existing camera settings formats are preserved.
Generated preset names follow the UI language. New mapping saves store explicit
names only, so untouched defaults can be translated on the next startup. All
names already present in an existing configuration are retained.

## Adding or editing translations

1. Add the same semantic key to `CamControl/Resources/Strings.resx` and each
   translated `Strings.<language>.resx`. Keep English complete. Add a corresponding
   property in `CamControl/Texts.cs` when introducing a key. C# uses `Texts.Key`;
   XAML uses `{x:Static local:Texts.Key}`.
2. Use complete sentences with composite format placeholders (`{0}`, `{1}`)
   through `Texts.Format`. Preserve placeholder indices and numeric formats.
   Include error messages, accessible names and help text. Do not translate
   user-provided names, control IDs or protocol values.
3. To offer another language, extend `AppLanguage`, `LanguageSettings.Resolve`,
   the settings choices and `packaging/AppxManifest.xml`. Provide a translated
   privacy document, embed it in both app and SettingsCheck projects and update
   `AppInformation.PrivacyText` selection. Update the supported languages in
   the existing Store listing drafts. Add a localized Store listing draft when
   it is part of the task.
4. Extend the resource completeness and UI culture checks to the new language.
   Build Debug and Release and run both test executables from the README.

English privacy content is in `docs/privacy.en.md`; German is in
`docs/privacy.md`, Spanish in `docs/privacy.es.md`, Italian in `docs/privacy.it.md` and Russian in `docs/privacy.ru.md`. All five are
embedded as ordinary resources and shown according to the app UI language. Keep them in sync.

## Verification

SettingsCheck verifies persistence, invalid settings, Windows language variants,
explicit overrides, startup/thread culture initialization, preserved regional
formatting, exact resource key parity, usable format strings, regional/English
resource fallback and translated help/privacy.

CameraUiCheck runs the actual windows in German, English, Spanish, Italian and Russian, checks language
selection/save/reopen/write failure and restart guidance, and retains the
camera lifecycle, command and layout checks. Rendered previews are written to
`artifacts/ui-preview/de-DE`, `artifacts/ui-preview/en-US`, `artifacts/ui-preview/es-ES`, `artifacts/ui-preview/it-IT` and `artifacts/ui-preview/ru-RU`. These checks use
fake/demo transports and isolated preference files.

The MSIX manifest declares German, English, Spanish, Italian and Russian, and the package checks
require the `de`, `es`, `it` and `ru` satellite assemblies. Store listing files are drafts;
they must be entered in Partner Center when preparing a release. The existing
release workflow updates German release notes only.
