using CamControl;
using System.Net;
using System.Globalization;
using System.Resources;
using System.Text;

// These executable checks are deterministic regardless of the host's display language.
CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");

int checks = 0;
void Check([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool condition, string description)
{
    if (!condition) throw new Exception(description);
    checks++;
}

var languagePath = Path.Combine(AppContext.BaseDirectory, "test-language.json");
File.Delete(languagePath);
Check(LanguageSettings.Load(languagePath) == AppLanguage.System && !File.Exists(languagePath), "Fresh language did not follow Windows without writing settings");
foreach (var language in Enum.GetValues<AppLanguage>())
{
    LanguageSettings.Save(language, languagePath);
    Check(LanguageSettings.Load(languagePath) == language, "Language preference did not survive reload");
}
foreach (string invalid in new[] { "broken", "null", "{}", "\"Unknown\"", "\"99\"" })
{
    File.WriteAllText(languagePath, invalid);
    Check(LanguageSettings.Load(languagePath) == AppLanguage.System, "Invalid language prevented automatic fallback");
}
try { LanguageSettings.Save((AppLanguage)99, languagePath); throw new Exception("Invalid language saved"); }
catch (ArgumentOutOfRangeException) { checks++; }
Check(LanguageSettings.Resolve(AppLanguage.System, CultureInfo.GetCultureInfo("de-AT")).Name == "de", "German region did not resolve to German");
Check(LanguageSettings.Resolve(AppLanguage.System, CultureInfo.GetCultureInfo("en-GB")).Name == "en", "English region did not resolve to English");
foreach (string region in new[] { "es-ES", "es-MX", "es-AR" })
    Check(LanguageSettings.Resolve(AppLanguage.System, CultureInfo.GetCultureInfo(region)).Name == "es", "Spanish region did not resolve to Spanish: " + region);
foreach (string region in new[] { "it-IT", "it-CH" })
    Check(LanguageSettings.Resolve(AppLanguage.System, CultureInfo.GetCultureInfo(region)).Name == "it", "Italian region did not resolve to Italian: " + region);
foreach (string region in new[] { "ru-RU", "ru-KZ", "ru-BY" })
    Check(LanguageSettings.Resolve(AppLanguage.System, CultureInfo.GetCultureInfo(region)).Name == "ru", "Russian region did not resolve to Russian: " + region);
Check(LanguageSettings.Resolve(AppLanguage.System, CultureInfo.GetCultureInfo("fr-FR")).Name == "en", "Unsupported system language did not fall back to English");
Check(LanguageSettings.Resolve(AppLanguage.German, CultureInfo.GetCultureInfo("en-US")).Name == "de" && LanguageSettings.Resolve(AppLanguage.English, CultureInfo.GetCultureInfo("de-DE")).Name == "en", "Explicit language did not override Windows");
Check(LanguageSettings.Resolve(AppLanguage.Spanish, CultureInfo.GetCultureInfo("de-DE")).Name == "es", "Explicit Spanish did not override Windows");
Check(LanguageSettings.Resolve(AppLanguage.Italian, CultureInfo.GetCultureInfo("de-DE")).Name == "it", "Explicit Italian did not override Windows");
Check(LanguageSettings.Resolve(AppLanguage.Russian, CultureInfo.GetCultureInfo("de-DE")).Name == "ru", "Explicit Russian did not override Windows");
var regionalCulture = CultureInfo.CurrentCulture;
var oldDefaultUi = CultureInfo.DefaultThreadCurrentUICulture;
LanguageSettings.Save(AppLanguage.English, languagePath);
LanguageSettings.Initialize(languagePath);
Check(Texts.Common_Cancel == "Cancel" && (await Task.Run(() => Texts.Settings_Title)) == "Settings", "Language initialization did not apply to startup and background tasks");
Check(CultureInfo.CurrentCulture.Equals(regionalCulture), "UI language changed regional formats");
var english = Texts.Manager.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
var englishKeys = english.Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key).ToHashSet();
foreach (string language in new[] { "de", "es", "it", "ru" })
{
    var localized = Texts.Manager.GetResourceSet(CultureInfo.GetCultureInfo(language), true, false)!;
    Check(localized != null, "Satellite resources missing: " + language);
    var localizedKeys = localized!.Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key).ToHashSet();
    Check(englishKeys.SetEquals(localizedKeys), "Resource keys differ from English: " + language);
    foreach (string key in englishKeys)
    {
        string en = english.GetString(key)!, translated = localized.GetString(key)!;
        Check(!string.IsNullOrWhiteSpace(en) && !string.IsNullOrWhiteSpace(translated), "Empty translation: " + language + "/" + key);
        var enFormat = CompositeFormat.Parse(en); var translatedFormat = CompositeFormat.Parse(translated);
        Check(enFormat.MinimumArgumentCount == translatedFormat.MinimumArgumentCount, "Translation placeholders differ: " + language + "/" + key);
        object[] values = Enumerable.Repeat<object>(12, enFormat.MinimumArgumentCount).ToArray();
        _ = string.Format(CultureInfo.InvariantCulture, enFormat, values);
        _ = string.Format(CultureInfo.InvariantCulture, translatedFormat, values);
    }
}
Check(Texts.Manager.GetString("Common_Cancel", CultureInfo.GetCultureInfo("de-CH")) == "Abbrechen", "Regional German resource fallback failed");
Check(Texts.Manager.GetString("Common_Cancel", CultureInfo.GetCultureInfo("fr-FR")) == "Cancel", "Unsupported resource language did not fall back to English");
Check(AppInformation.PrivacyText.StartsWith("Privacy for CamControl"), "English privacy text missing");
Check(CameraHelp.Text.Contains("Requirements") && CameraHelp.Text.Contains("0–89"), "English help missing");
LanguageSettings.Save(AppLanguage.Spanish, languagePath);
LanguageSettings.Initialize(languagePath);
Check(Texts.Common_Cancel == "Cancelar" && (await Task.Run(() => Texts.Settings_Title)) == "Ajustes", "Saved Spanish did not apply on startup and background tasks");
Check(CultureInfo.CurrentCulture.Equals(regionalCulture), "Spanish UI changed regional formats");
Check(AppInformation.PrivacyText.StartsWith("Privacidad de CamControl") && CameraHelp.Text.Contains("Requisitos") && CameraHelp.Text.Contains("0–89"), "Spanish help/privacy missing");
foreach (string region in new[] { "es-ES", "es-MX", "es-AR" })
    Check(Texts.Manager.GetString("Common_Cancel", CultureInfo.GetCultureInfo(region)) == "Cancelar", "Spanish regional resource fallback failed: " + region);
LanguageSettings.Save(AppLanguage.Italian, languagePath);
LanguageSettings.Initialize(languagePath);
Check(Texts.Common_Cancel == "Annulla" && (await Task.Run(() => Texts.Settings_Title)) == "Impostazioni", "Saved Italian did not apply on startup and background tasks");
Check(CultureInfo.CurrentCulture.Equals(regionalCulture), "Italian UI changed regional formats");
Check(AppInformation.PrivacyText.StartsWith("Privacy di CamControl") && CameraHelp.Text.Contains("Requisiti") && CameraHelp.Text.Contains("0–89"), "Italian help/privacy missing");
foreach (string region in new[] { "it-IT", "it-CH" })
    Check(Texts.Manager.GetString("Common_Cancel", CultureInfo.GetCultureInfo(region)) == "Annulla", "Italian regional resource fallback failed: " + region);
LanguageSettings.Save(AppLanguage.Russian, languagePath);
LanguageSettings.Initialize(languagePath);
Check(Texts.Common_Cancel == "Отмена" && (await Task.Run(() => Texts.Settings_Title)) == "Настройки", "Saved Russian did not apply on startup and background tasks");
Check(CultureInfo.CurrentCulture.Equals(regionalCulture), "Russian UI changed regional formats");
Check(AppInformation.PrivacyText.StartsWith("Конфиденциальность CamControl") && CameraHelp.Text.Contains("Требования") && CameraHelp.Text.Contains("0–89"), "Russian help/privacy missing");
foreach (string region in new[] { "ru-RU", "ru-KZ", "ru-BY" })
    Check(Texts.Manager.GetString("Common_Cancel", CultureInfo.GetCultureInfo(region)) == "Отмена", "Russian regional resource fallback failed: " + region);
CultureInfo.DefaultThreadCurrentUICulture = oldDefaultUi;
CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
Check(AppInformation.PrivacyText.StartsWith("Datenschutz für CamControl") && CameraHelp.Text.Contains("Voraussetzungen"), "German help/privacy missing");
File.Delete(languagePath);

foreach (var invalid in new[] { "", "192.168.1", "192.168.1.256", "-1.2.3.4", "1.2.3.4.5", "localhost", "http://192.168.1.1", "1.2.3.4:8080", "1.2. 3.4", "0x7f.0.0.1", "0000.1.2.3" })
    Check(!CameraSettings.TryNormalizeIp(invalid, out _), "Invalid IP accepted: " + invalid);
Check(CameraSettings.TryNormalizeIp(" 192.168.188.024 ", out var normalized) && normalized == "192.168.188.24", "Normalization failed");

var testPath = Path.Combine(AppContext.BaseDirectory, "test-settings.json");
var appearancePath = Path.Combine(AppContext.BaseDirectory, "test-appearance.json");
File.Delete(appearancePath);
Check(AppearanceSettings.Load(appearancePath) == Appearance.Dark && !File.Exists(appearancePath), "Fresh appearance did not default to dark without writing settings");
foreach (var appearance in Enum.GetValues<Appearance>())
{
    AppearanceSettings.Save(appearance, appearancePath);
    Check(AppearanceSettings.Load(appearancePath) == appearance, "Appearance did not survive reload");
}
File.WriteAllText(appearancePath, "broken");
Check(AppearanceSettings.Load(appearancePath) == Appearance.Dark, "Damaged appearance prevented dark fallback");
File.WriteAllText(appearancePath, "\"Unknown\"");
Check(AppearanceSettings.Load(appearancePath) == Appearance.Dark, "Invalid appearance accepted");
try { AppearanceSettings.Save((Appearance)99, appearancePath); throw new Exception("Invalid appearance saved"); }
catch (ArgumentOutOfRangeException) { checks++; }
File.Delete(appearancePath);
File.Delete(testPath);
Check(!CameraSettings.TryLoad(testPath, out _), "Missing configuration bypassed first-run choice");
Check(CameraSettings.Load(testPath) == CameraSettings.DefaultCameraIp, "Missing settings fallback failed");
CameraSettings.Save("192.168.188.25", testPath);
Check(CameraSettings.Load(testPath) == "192.168.188.25", "Saved settings did not survive reload");
Check(CameraSettings.TryLoad(testPath, out var configuredIp) && configuredIp == "192.168.188.25", "Saved configuration was not recognized");
CameraSettings.Save("192.168.188.26", testPath);
Check(CameraSettings.Load(testPath) == "192.168.188.26", "Replacing settings failed");
Check(CameraSettings.LoadTarget(testPath).DeviceId == null, "Existing IP settings must stay manual");
var discoveredTarget = new CameraTarget("192.168.188.26", "urn:uuid:86ab39a6-5a1c-41ee-9663-ae9712dc0943");
CameraSettings.SaveTarget(discoveredTarget, testPath);
Check(CameraSettings.LoadTarget(testPath) == discoveredTarget, "Discovery selection did not survive reload");
CameraSettings.Save("192.168.188.26", testPath);
Check(CameraSettings.LoadTarget(testPath) == new CameraTarget("192.168.188.26"), "Saving the same IP manually did not clear automatic selection");
CameraSettings.RememberAddress(discoveredTarget with { Ip = "192.168.188.27" }, testPath);
Check(CameraSettings.LoadTarget(testPath) == new CameraTarget("192.168.188.26"), "Late discovery overwrote a newer manual selection");
File.WriteAllText(testPath, "broken json");
Check(CameraSettings.Load(testPath) == CameraSettings.DefaultCameraIp, "Damaged settings fallback failed");
File.WriteAllText(testPath, "{\"CameraIp\":\"http://invalid\"}");
Check(CameraSettings.Load(testPath) == CameraSettings.DefaultCameraIp, "Invalid stored address fallback failed");
bool rejected = false;
try { CameraSettings.Save("bad address", testPath); } catch (ArgumentException) { rejected = true; }
Check(rejected, "Invalid settings saved");
File.Delete(testPath);

await CheckCameraRecoveryAsync();
await CheckDiscoveryProtocolAsync();

async Task CheckDiscoveryProtocolAsync()
{
    using var responder = new System.Net.Sockets.UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var search = OnvifDiscovery.ProbeAsync(IPAddress.Loopback, (IPEndPoint)responder.Client.LocalEndPoint!, timeout.Token);
    var request = await responder.ReceiveAsync(timeout.Token);
    var xml = System.Xml.Linq.XElement.Parse(Encoding.UTF8.GetString(request.Buffer));
    var probe = xml.Descendants().Single(element => element.Name.LocalName == "Probe");
    Check(!probe.HasElements, "Probe applied a device filter");
    string messageId = xml.Descendants().Single(element => element.Name.LocalName == "MessageID").Value;
    string Reply(string relatesTo, string name) => $"""
        <s:Envelope xmlns:s="http://www.w3.org/2003/05/soap-envelope"
                    xmlns:a="http://schemas.xmlsoap.org/ws/2004/08/addressing"
                    xmlns:d="http://schemas.xmlsoap.org/ws/2005/04/discovery">
          <s:Header>
            <a:RelatesTo>{relatesTo}</a:RelatesTo>
            <a:Action>http://schemas.xmlsoap.org/ws/2005/04/discovery/ProbeMatches</a:Action>
          </s:Header>
          <s:Body><d:ProbeMatches><d:ProbeMatch>
            <a:EndpointReference><a:Address>uuid:86AB39A6-5A1C-41EE-9663-AE9712DC0943</a:Address></a:EndpointReference>
            <d:Scopes>onvif://www.onvif.org/name/{name}</d:Scopes>
            <d:XAddrs>http://127.0.0.1:81/onvif/device_service</d:XAddrs>
          </d:ProbeMatch></d:ProbeMatches></s:Body>
        </s:Envelope>
        """;
    foreach (string reply in new[] { "<malformed", Reply("unrelated", "Wrong"), Reply(messageId, "AIDA%20PTZ"), Reply(messageId, "AIDA%20PTZ") })
        await responder.SendAsync(Encoding.UTF8.GetBytes(reply), request.RemoteEndPoint, timeout.Token);
    var found = await search;
    Check(found.SequenceEqual([new("urn:uuid:86ab39a6-5a1c-41ee-9663-ae9712dc0943", "127.0.0.1", "AIDA PTZ")]),
        "Discovery failed to correlate the reply, decode the name or deduplicate the camera");
}

async Task CheckCameraRecoveryAsync()
{
    const string id = "urn:uuid:86ab39a6-5a1c-41ee-9663-ae9712dc0943";
    var probes = System.Threading.Channels.Channel.CreateUnbounded<IReadOnlyList<DiscoveredCamera>>();
    var retries = System.Threading.Channels.Channel.CreateUnbounded<bool>();
    var saved = new CameraTarget("192.168.188.24", id);
    CameraSettings.SaveTarget(saved, testPath);
    using var handler = new RecordingHandler();
    using var client = new HttpClient(handler);
    using var service = new CamControlService(client, saved,
        async token => { retries.Writer.TryWrite(true); return await probes.Reader.ReadAsync(token); },
        target => CameraSettings.RememberAddress(target, testPath),
        TimeSpan.FromMilliseconds(10));
    try
    {
        var startup = service.ResolveCameraAsync();
        try { await service.MoveToPreset(4); throw new Exception("Expected unresolved camera"); }
        catch (HttpRequestException) { }
        Check(handler.Requests.Count == 0 && !service.IsCameraAvailable, "Old address was usable before discovery");
        probes.Writer.TryWrite([new(id, "192.168.188.25", null)]);
        Check(await startup.WaitAsync(TimeSpan.FromSeconds(3)), "Startup did not resolve the selected camera");
        _ = await retries.Reader.ReadAsync();
        await service.MoveToPreset(4);
        Check(handler.Requests.Single().Host == "192.168.188.25" && handler.Requests.Single().Port == 80,
            "Startup preset used a stale address or the ONVIF port");

        var failingRequest = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        handler.Respond = _ => failingRequest.Task;
        Task failed = service.MoveInDirection(Direction.Left);
        Task queued = service.MoveInDirection(Direction.Right);
        failingRequest.SetException(new HttpRequestException("simulated connection loss"));
        foreach (Task command in new[] { failed, queued })
        {
            try { await command; throw new Exception("Expected an unavailable camera"); }
            catch (HttpRequestException) { }
        }
        handler.Respond = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        var recovery = service.ResolveCameraAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        _ = await retries.Reader.ReadAsync(timeout.Token);
        probes.Writer.TryWrite([new("other", "192.168.188.26", null)]);
        _ = await retries.Reader.ReadAsync(timeout.Token);
        Check(!recovery.IsCompleted && !service.IsCameraAvailable && service.CameraUnreachable,
            "Other device was accepted during recovery");
        Check(CameraSettings.LoadTarget(testPath) == new CameraTarget("192.168.188.25", id),
            "Camera selection changed after a failed lookup");
        probes.Writer.TryWrite([new(id, "192.168.188.27", null)]);
        Check(await recovery.WaitAsync(timeout.Token), "Selected camera was not recognized on a later attempt");
        Check(handler.Requests.Count == 5 && handler.Requests.Skip(2).All(uri => uri.Host == "192.168.188.27") &&
            handler.Requests.Skip(2).Select(uri => uri.Query).ToHashSet().SetEquals(
                ["?ptzcmd&ptzstop&10&10", "?ptzcmd&zoomstop&5", "?ptzcmd&focusstop&5"]),
            "Recovery did not limit commands to safety stops on the confirmed address");
        await service.Zoom(Zoom.ZoomIn);
        Check(handler.Requests.Last().Host == "192.168.188.27" &&
            CameraSettings.LoadTarget(testPath) == new CameraTarget("192.168.188.27", id),
            "New commands or saved settings used an outdated address");

        handler.Respond = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        try { await service.MoveToPreset(4); throw new Exception("Expected missing CGI endpoint"); }
        catch (HttpRequestException error) when (error.StatusCode == HttpStatusCode.NotFound) { }
        handler.Respond = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        probes.Writer.TryWrite([new(id, "192.168.188.28", null)]);
        Check(await service.ResolveCameraAsync().WaitAsync(timeout.Token) && service.CameraIp == "192.168.188.28" &&
            handler.Requests.Count == 10 && handler.Requests.Skip(7).All(uri =>
                uri.Host == "192.168.188.28" && !uri.Query.Contains("poscall")),
            "A missing CGI endpoint at the old IP did not rediscover the device without a preset replay");
    }
    finally { File.Delete(testPath); }
}

using var handler = new RecordingHandler();
var namesPath = Path.Combine(AppContext.BaseDirectory, "test-buttons.json");
var automaticPath = Path.Combine(AppContext.BaseDirectory, "test-automatic-positions.json");
File.Delete(automaticPath);
var freshAutomatic = AutomaticPositions.Load(automaticPath);
Check(freshAutomatic.StartPreset == null && freshAutomatic.ExitPreset == null, "Fresh setup unexpectedly enabled automatic motion");
Check(!File.Exists(automaticPath), "Reading automatic settings persisted defaults before configuration");
AutomaticPositions.Save(new() { StartPreset = 2, ExitPreset = 6 }, automaticPath);
var reloadedAutomatic = AutomaticPositions.Load(automaticPath);
Check(reloadedAutomatic.StartPreset == 2 && reloadedAutomatic.ExitPreset == 6, "Automatic choices did not survive restart");
AutomaticPositions.Save(new(), automaticPath);
Check(AutomaticPositions.Load(automaticPath).StartPreset == null && AutomaticPositions.Load(automaticPath).ExitPreset == null,
    "Saved none selection reverted to legacy behavior");
File.WriteAllText(automaticPath, "broken");
Check(AutomaticPositions.Load(automaticPath).StartPreset == null, "Damaged automation enabled legacy movement");
File.WriteAllText(automaticPath, "{\"StartPreset\":7,\"ExitPreset\":9}");
Check(AutomaticPositions.Load(automaticPath).StartPreset == null && AutomaticPositions.Load(automaticPath).ExitPreset == 9,
    "Invalid automatic preset accepted or valid preset discarded");
try { AutomaticPositions.Save(new() { ExitPreset = 8 }, automaticPath); throw new Exception("Invalid automatic preset saved"); }
catch (ArgumentException) { checks++; }
File.Delete(automaticPath);
File.Delete(namesPath);
CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
Check(PresetSettings.Load(namesPath)[1] == "Пресет 1", "Fresh preset name did not use Russian");
File.WriteAllText(namesPath, "{\"1\":\"Preset 1\",\"2\":\"Custom name\"}");
var russianNames = PresetSettings.Load(namesPath);
Check(russianNames[1] == "Preset 1" && russianNames[2] == "Custom name" && russianNames[3] == "Пресет 3",
    "Russian changed stored names or failed to localize missing names");
CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
File.Delete(namesPath);
var newNames = PresetSettings.Load(namesPath, out var storedNameButtons);
newNames[1] = "Bühne";
PresetSettings.SaveConfiguration(newNames, PresetSettings.DefaultNumbers(), namesPath, storedNameButtons);
CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
var switchedNames = PresetSettings.Load(namesPath, out storedNameButtons);
Check(switchedNames[1] == "Bühne" && switchedNames[2] == "Пресет 2", "Saving one mapping froze untouched default names in the previous language");
File.WriteAllText(namesPath, "broken");
PresetSettings.SaveConfiguration(switchedNames, PresetSettings.DefaultNumbers(), namesPath, storedNameButtons);
CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
Check(PresetSettings.Load(namesPath)[2] == "Preset 2", "Saving an unchanged default name froze its language");
Check(PresetSettings.Load(namesPath)[1] == "Bühne", "Saving a mapping after external file damage lost a stored name");
File.Delete(namesPath);
var names = PresetSettings.Load(namesPath);
Check(names.Count == 7 && names[1] == "Preset 1", "Missing button settings lost defaults");
Check(names.All(pair => pair.Value == $"Preset {pair.Key}") && !File.Exists(namesPath) && !File.Exists(automaticPath),
    "Reading fresh preset settings persisted configuration or used setup-specific names");
names[1] = "  Bühne links  ";
PresetSettings.Save(names, namesPath);
Check(PresetSettings.Load(namesPath)[1] == "Bühne links", "Button name did not survive restart");
File.WriteAllText(namesPath, "{\"1\":\"\",\"2\":\"Lesepult\",\"9\":\"Wrong\"}");
var loadedNames = PresetSettings.Load(namesPath);
Check(loadedNames[1] == "Preset 1" && loadedNames[2] == "Lesepult" && loadedNames[9] == "Wrong", "Invalid names or standby mapping accepted");
File.WriteAllText(namesPath, "broken json");
Check(PresetSettings.Load(namesPath)[1] == "Preset 1", "Damaged button file prevented fallback");
foreach (var invalidName in new[] { "", "   ", new string('x', 33), "a\nb" })
    Check(!PresetSettings.IsValidName(invalidName), "Invalid button name accepted");
names[1] = "";
try { PresetSettings.Save(names, namesPath); throw new Exception("Invalid name saved"); }
catch (ArgumentException) { checks++; }
Check(File.ReadAllText(namesPath) == "broken json", "Rejected save changed the previous file");
File.Delete(namesPath);
var mapping = PresetSettings.DefaultNumbers();
names = PresetSettings.Defaults();
names[1] = "User A";
mapping[1] = 20;
mapping[9] = 0;
PresetSettings.SaveConfiguration(names, mapping, namesPath);
Check(PresetSettings.LoadNumbers(namesPath)[1] == 20 && PresetSettings.LoadNumbers(namesPath)[9] == 0 &&
    PresetSettings.Load(namesPath)[1] == "User A", "Preset mapping did not survive restart with its name");
PresetSettings.Save(names, namesPath);
Check(PresetSettings.LoadNumbers(namesPath)[1] == 20, "Name-only save lost mapping");
var previousConfiguration = File.ReadAllText(namesPath);
mapping[2] = 20;
try { PresetSettings.SaveConfiguration(names, mapping, namesPath); throw new Exception("Duplicate mapping saved"); }
catch (ArgumentException) { checks++; }
Check(File.ReadAllText(namesPath) == previousConfiguration, "Rejected mapping damaged configuration");
foreach (int invalid in new[] { -1, 90, 99, 255 })
    Check(!PresetSettings.IsValidNumber(invalid), "Invalid or reserved number accepted");
File.WriteAllText(namesPath, "{\"1\":\"Legacy\"}");
Check(PresetSettings.Load(namesPath)[1] == "Legacy" && PresetSettings.LoadNumbers(namesPath)[1] == 1,
    "Legacy names did not retain original camera numbers");
File.WriteAllText(namesPath, "{\"Names\":{\"1\":\"Name\"},\"Numbers\":{\"1\":20,\"2\":20}}");
Check(PresetSettings.LoadNumbers(namesPath).SequenceEqual(PresetSettings.DefaultNumbers()), "Broken mapping introduced duplicate numbers");
File.Delete(namesPath);
var demoCamera = new DemoCamera();
using (var demoClient = new HttpClient(new DemoCameraHandler(demoCamera)))
{
    var demoService = new CamControlService(demoClient, "192.168.188.24");
    await demoService.SavePreset(20);
    var savedCustomNumber = demoCamera.State;
    await demoService.MoveToPosition(Position.Redner);
    await demoService.MoveToPreset(20);
    Check(demoCamera.State.X == savedCustomNumber.X && demoCamera.State.Zoom == savedCustomNumber.Zoom,
        "Demo failed to save and recall arbitrary camera preset number");
    foreach (var preset in Enum.GetValues<Position>())
    {
        await demoService.MoveToPosition(preset);
        Check(!demoCamera.State.Moving && !demoCamera.State.Zooming && demoCamera.State.Frame.Left >= 0 &&
            demoCamera.State.Frame.Right <= 1, "Demo preset was not contained/stopped: " + preset);
    }
    await demoService.MoveToPosition(Position.BuehneKomplett);
    await demoService.Zoom(Zoom.ZoomIn);
    demoCamera.Advance(TimeSpan.FromSeconds(1));
    await demoService.StopZooming();
    float zoom = demoCamera.State.Zoom;
    demoCamera.Advance(TimeSpan.FromSeconds(1));
    Check(zoom > 1 && demoCamera.State.Zoom == zoom, "Demo zoom did not start/stop");
    foreach (var direction in Enum.GetValues<Direction>())
    {
        var before = demoCamera.State;
        await demoService.MoveInDirection(direction);
        demoCamera.Advance(TimeSpan.FromMilliseconds(200));
        await demoService.StopDirectionalMovement();
        var after = demoCamera.State;
        Check((after.X != before.X || after.Y != before.Y) && !after.Moving, "Demo direction did not move/stop: " + direction);
        demoCamera.Advance(TimeSpan.FromSeconds(1));
        Check(demoCamera.State.X == after.X && demoCamera.State.Y == after.Y, "Stopped demo drifted");
    }
    demoCamera.Apply("?ptzcmd&focusin&5");
    await demoService.MoveInDirection(Direction.Right);
    await demoService.Zoom(Zoom.ZoomIn);
    await demoService.StopAll();
    Check(!demoCamera.State.Moving && !demoCamera.State.Zooming && !demoCamera.State.Focusing, "Demo lifecycle stop left a channel active");
    using var rejectedDemoResponse = await demoClient.GetAsync("http://example.invalid/unsupported");
    Check(rejectedDemoResponse.StatusCode == HttpStatusCode.BadRequest, "Demo handler accepted an unknown endpoint");
    Check(!demoCamera.Apply("?ptzcmd&poscall&999"), "Demo accepted an unsupported preset");
    await demoService.MoveToPosition(Position.Tisch);
    await demoService.Zoom(Zoom.ZoomIn);
    demoCamera.Advance(TimeSpan.FromMilliseconds(600));
    await demoService.StopAll();
    var savedPosition = demoCamera.State;
    await demoService.SavePosition(Position.Redner);
    await demoService.MoveToPosition(Position.BuehneKomplett);
    await demoService.MoveToPosition(Position.Redner);
    Check(demoCamera.State.X == savedPosition.X && demoCamera.State.Y == savedPosition.Y &&
        demoCamera.State.Zoom == savedPosition.Zoom, "Demo did not recall a custom position and zoom");
    await demoService.SavePosition(Position.Redner);
    var ninthPosition = demoCamera.State;
    await demoService.SavePosition(Position.StandBy);
    await demoService.MoveToPosition(Position.Tisch);
    await demoService.MoveToPosition(Position.StandBy);
    Check(demoCamera.State.X == ninthPosition.X && demoCamera.State.Y == ninthPosition.Y && demoCamera.State.Zoom == ninthPosition.Zoom,
        "Demo could not save/recall preset 9");
}
using var client = new HttpClient(handler);
var service = new CamControlService(client, "192.168.188.24");
await service.SavePosition(Position.Redner);
Check(handler.Requests.Last().Query == "?ptzcmd&posset&1", "Preset save URL differs from documented command");
handler.Requests.Clear();
try { await service.SavePosition((Position)7); throw new Exception("Invalid preset save accepted"); }
catch (ArgumentOutOfRangeException) { checks++; }
await service.MoveToPosition(Position.BuehneKomplett);
service.SetCameraIp("192.168.188.25");
await service.MoveToPosition(Position.BuehneKomplett);
await service.MoveInDirection(Direction.Up);
await service.StopDirectionalMovement();
await service.Zoom(Zoom.ZoomIn);
await service.StopZooming();
Check(handler.Requests[0].Host == "192.168.188.24", "Initial destination wrong");
Check(handler.Requests.Skip(1).All(uri => uri.Host == "192.168.188.25"), "Destination not updated after first request");
Check(handler.Requests.All(uri => uri.AbsolutePath == "/cgi-bin/ptzctrl.cgi"), "Camera command path changed");
rejected = false;
try { service.SetCameraIp("invalid"); } catch (ArgumentException) { rejected = true; }
Check(rejected && service.CameraIp == "192.168.188.25", "Invalid address changed active destination");

var firstStandbyRequest = handler.Requests.Count;
var standby = service.MoveToPosition(Position.StandBy);
service.SetCameraIp("192.168.188.26");
await standby;
Check(handler.Requests.Skip(firstStandbyRequest).Count() == 1, "Preset 9 must send only one position command");
Check(handler.Requests.Skip(firstStandbyRequest).All(uri => uri.Host == "192.168.188.25"),
    "Pending standby sequence switched to a different camera");
await service.MoveToPosition(Position.BuehneKomplett);
Check(handler.Requests.Last().Host == "192.168.188.26", "New commands did not use updated destination");

var commands = new (string Name, Func<Task> Execute)[]
{
    ("Position", () => service.MoveToPosition(Position.Redner)),
    ("Save position", () => service.SavePosition(Position.Redner)),
    ("Standby", () => service.MoveToPosition(Position.StandBy)),
    ("Movement", () => service.MoveInDirection(Direction.Up)),
    ("Movement stop", () => service.StopDirectionalMovement()),
    ("Zoom", () => service.Zoom(Zoom.ZoomIn)),
    ("Zoom stop", () => service.StopZooming())
};
foreach (var command in commands)
{
    foreach (var status in new[] { HttpStatusCode.BadRequest, HttpStatusCode.Forbidden, HttpStatusCode.InternalServerError })
    {
        using var content = new TrackingContent();
        handler.Respond = _ => Task.FromResult(new HttpResponseMessage(status) { Content = content });
        var messages = new List<string>();
        int requestCount = handler.Requests.Count;
        Check(!await CameraCommandRunner.RunAsync(command.Execute, messages.Add), command.Name + " accepted HTTP error");
        Check(messages.Count == 1 && messages[0].Contains($"HTTP {(int)status}"), command.Name + " did not report HTTP status");
        Check(content.Disposed, command.Name + " leaked failed response");
        Check(handler.Requests.Count == requestCount + 1, command.Name + " continued after rejected command");
    }

    foreach (var failure in new Exception[] { new HttpRequestException("Simulated network failure"), new TaskCanceledException("Simulated timeout") })
    {
        handler.Respond = _ => Task.FromException<HttpResponseMessage>(failure);
        var messages = new List<string>();
        Check(!await CameraCommandRunner.RunAsync(command.Execute, messages.Add), command.Name + " did not handle network failure");
        Check(messages.Count == 1 && messages[0].Contains(failure is TaskCanceledException ? "nicht rechtzeitig" : "Verbindung"),
            command.Name + " reported wrong network error");
    }
}

// Exercise an actual HttpClient timeout, including asynchronously delivered cancellation.
using var timeoutHandler = new RecordingHandler
{
    Respond = async token =>
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, token);
        return new HttpResponseMessage(HttpStatusCode.OK);
    }
};
using var timeoutClient = new HttpClient(timeoutHandler) { Timeout = TimeSpan.FromMilliseconds(50) };
var timeoutService = new CamControlService(timeoutClient, "192.168.188.24");
var timeoutErrors = new List<string>();
Check(!await CameraCommandRunner.RunAsync(() => timeoutService.StopZooming(), timeoutErrors.Add), "HttpClient timeout escaped");
Check(timeoutErrors.Count == 1 && timeoutErrors[0].Contains("nicht rechtzeitig"), "HttpClient timeout message missing");

// After failures the same service and runner must accept new commands.
using var successContent = new TrackingContent();
handler.Respond = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = successContent });
var recoveryErrors = new List<string>();
Check(await CameraCommandRunner.RunAsync(() => service.MoveInDirection(Direction.Down), recoveryErrors.Add),
    "Service did not recover after errors");
Check(recoveryErrors.Count == 0 && successContent.Disposed, "Successful response leaked or raised an error");

// Cancellation must remove pending starts before the final stop commands.
using var sequencingHandler = new RecordingHandler();
using var sequencingClient = new HttpClient(sequencingHandler);
var sequencingService = new CamControlService(sequencingClient, "192.168.188.24");
using (var cancellation = new CancellationTokenSource())
{
    sequencingHandler.Respond = async token =>
    {
        if (sequencingHandler.Requests.Last().Query.Contains("&up&"))
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
        return new HttpResponseMessage(HttpStatusCode.OK);
    };
    var cancellationErrors = new List<string>();
    Task<bool> moving = CameraCommandRunner.RunAsync(
        () => sequencingService.MoveInDirection(Direction.Up, cancellation.Token), cancellationErrors.Add, cancellation.Token);
    Task<bool> parallelZoom = CameraCommandRunner.RunAsync(
        () => sequencingService.Zoom(Zoom.ZoomIn, cancellation.Token), cancellationErrors.Add, cancellation.Token);
    Task<bool> queuedDirection = CameraCommandRunner.RunAsync(
        () => sequencingService.MoveInDirection(Direction.Down, cancellation.Token), cancellationErrors.Add, cancellation.Token);
    Check(sequencingHandler.Requests.Count == 2, "Channels were not independent or queued direction overlapped movement");
    cancellation.Cancel();
    await sequencingService.StopAll();
    Check(!await moving && await parallelZoom && !await queuedDirection && cancellationErrors.Count == 0,
        "Intentional stop was reported as a network timeout");
    Check(sequencingHandler.Requests.Count == 5 &&
        sequencingHandler.Requests.Skip(2).All(uri => uri.Query.Contains("stop")),
        "A cancelled start was sent after stopping");
}

// All stop channels are attempted even if the PTZ stop fails.
int stopsBefore = sequencingHandler.Requests.Count;
sequencingHandler.Respond = _ => Task.FromResult(new HttpResponseMessage(
    sequencingHandler.Requests.Last().Query.Contains("ptzstop") ? HttpStatusCode.InternalServerError : HttpStatusCode.OK));
var stopErrors = new List<string>();
Check(!await CameraCommandRunner.RunAsync(() => sequencingService.StopAll(), stopErrors.Add), "Failed PTZ stop was ignored");
Check(sequencingHandler.Requests.Skip(stopsBefore).Count() == 3 &&
    sequencingHandler.Requests.Skip(stopsBefore).Any(uri => uri.Query.Contains("zoomstop")) &&
    sequencingHandler.Requests.Skip(stopsBefore).Any(uri => uri.Query.Contains("focusstop")),
    "One failed stop prevented the other stops");

// New starts must wait for every stop response, not only the first response.
var delayedStop = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
sequencingHandler.Respond = _ => sequencingHandler.Requests.Last().Query.Contains("zoomstop")
    ? delayedStop.Task : Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
stopsBefore = sequencingHandler.Requests.Count;
Task allStops = sequencingService.StopAll();
Task restart = sequencingService.MoveInDirection(Direction.Down);
Task restartZoom = sequencingService.Zoom(Zoom.ZoomOut);
Check(sequencingHandler.Requests.Count == stopsBefore + 3 && !restart.IsCompleted && !restartZoom.IsCompleted,
    "A channel restarted before all stops completed");
delayedStop.SetResult(new HttpResponseMessage(HttpStatusCode.OK));
await Task.WhenAll(allStops, restart, restartZoom);
Check(sequencingHandler.Requests.Skip(stopsBefore + 3).Any(uri => uri.Query.Contains("&down&")) &&
    sequencingHandler.Requests.Skip(stopsBefore + 3).Any(uri => uri.Query.Contains("zoomout")),
    "Both channels did not resume after stopping");

// Cancelling a preset waiting for zoom must release its acquired direction gate.
var pendingZoom = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
sequencingHandler.Respond = _ => sequencingHandler.Requests.Last().Query.Contains("zoomin")
    ? pendingZoom.Task : Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
Task zoomIn = sequencingService.Zoom(Zoom.ZoomIn);
using (var cancellation = new CancellationTokenSource())
{
    int before = sequencingHandler.Requests.Count;
    Task preset = sequencingService.MoveToPosition(Position.Redner, cancellation.Token);
    Check(!preset.IsCompleted && sequencingHandler.Requests.Count == before, "Preset overlapped pending zoom");
    cancellation.Cancel();
    try { await preset; throw new Exception("Waiting preset ignored cancellation"); }
    catch (OperationCanceledException) { checks++; }
    await sequencingService.StopDirectionalMovement().WaitAsync(TimeSpan.FromSeconds(2));
    Check(sequencingHandler.Requests.Last().Query.Contains("ptzstop") && !zoomIn.IsCompleted,
        "Cancelled preset leaked the direction gate");
}
pendingZoom.SetResult(new HttpResponseMessage(HttpStatusCode.OK));
await zoomIn;

var camDummyTestFolder = Directory.CreateTempSubdirectory("CamDummyPresets-");
try
{
    string presetsPath = Path.Combine(camDummyTestFolder.FullName, "presets.json");
    var virtualCamera = new CamDummy.VirtualCamera(presetsPath);
    var initialView = virtualCamera.GetView();
    HashSet<CamDummy.CameraView> defaultViews = [];
    foreach (int number in PresetSettings.DefaultNumbers().Values)
    {
        Check(virtualCamera.Apply($"?ptzcmd&poscall&{number}"), $"CamDummy could not recall default preset {number}");
        Check(defaultViews.Add(virtualCamera.GetView()), $"CamDummy default preset {number} should have a distinct view");
    }

    Check(virtualCamera.Apply("?ptzcmd&poscall&6"), "CamDummy could not set a starting view for saving");
    var savedView = virtualCamera.GetView();
    Check(virtualCamera.Apply("?ptzcmd&posset&1"), "CamDummy could not overwrite a default preset");
    Check(virtualCamera.Apply("?ptzcmd&posset&254"), "CamDummy could not save an additional preset");
    Check(virtualCamera.Apply("?ptzcmd&poscall&4") && virtualCamera.GetView() != savedView,
        "CamDummy did not move away from the saved view");
    Check(!virtualCamera.Apply("?ptzcmd&poscall&7") && virtualCamera.GetView() == initialView,
        "Calling an unassigned CamDummy preset should fail without changing the view");
    Check(!virtualCamera.Apply("?ptzcmd&posset&90"), "CamDummy accepted a reserved preset number");
    Check(virtualCamera.Apply("?ptzcmd&poscall&1") && virtualCamera.GetView() == savedView,
        "CamDummy did not restore the overwritten preset's pan, tilt and zoom");

    var restartedCamera = new CamDummy.VirtualCamera(presetsPath);
    Check(restartedCamera.GetView() == initialView, "CamDummy should start from a fixed view");
    foreach (int number in new[] { 1, 254 })
    {
        Check(restartedCamera.Apply($"?ptzcmd&poscall&{number}") && restartedCamera.GetView() == savedView,
            $"CamDummy did not restore saved preset {number} after restart");
    }
}
finally { camDummyTestFolder.Delete(recursive: true); }

Console.WriteLine($"Passed {checks} checks: settings, camera commands, CamDummy presets, HTTP errors, timeouts, response disposal and recovery.");

sealed class RecordingHandler : HttpMessageHandler
{
    public List<Uri> Requests { get; } = new();
    public Func<CancellationToken, Task<HttpResponseMessage>> Respond { get; set; } =
        _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        return Respond(cancellationToken);
    }
}

sealed class TrackingContent : ByteArrayContent
{
    public TrackingContent() : base(Array.Empty<byte>()) { }
    public bool Disposed { get; private set; }
    protected override void Dispose(bool disposing)
    {
        Disposed = true;
        base.Dispose(disposing);
    }
}
