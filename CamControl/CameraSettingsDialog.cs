using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace CamControl;

internal sealed class CameraSettingsDialog : AppWindow
{
    private enum SettingsPage { Camera, Presets, Automatic, Demo, Help, About, Appearance, Language }
    private readonly CameraSession? session;
    private readonly string? settingsPath;
    private readonly Func<CancellationToken, Task<IReadOnlyList<DiscoveredCamera>>> discover;
    private CancellationTokenSource? discoverySearch;
    private readonly Button findCamera, useManualIp;
    private readonly ListBox discoveryResults = new() { Name = "discoveredCameras", MaxHeight = 140, Visibility = Visibility.Collapsed };
    private readonly TextBlock discoveryFeedback = Ui.Text("", "MutedBrush");
    private readonly StackPanel cameraOverview, cameraSetup, manualEntry;
    internal readonly TextBox Address;
    internal readonly Button SaveAddress, DemoAction, SaveAutomatic;
    internal readonly ComboBox StartPreset = new() { Name = "startPreset" }, ExitPreset = new() { Name = "exitPreset" };
    internal readonly ComboBox AppearanceChoice = new() { Name = "appearanceChoice" };
    internal readonly Button SaveAppearance;
    internal readonly ComboBox LanguageChoice = new() { Name = "languageChoice" };
    internal readonly Button SaveLanguage;
    internal readonly ListBox Navigation = new() { Name = "settingsNavigation" };
    private readonly ContentControl page = new();
    private readonly TextBlock feedback = Ui.Text(""), automaticFeedback = Ui.Text(""), supportFeedback = Ui.Text("");
    private readonly StackPanel presets = new();
    private readonly Button close;
    private readonly Dictionary<SettingsPage, FrameworkElement> pages = new();
    private AutomaticPositions savedAutomatic;
    private bool refreshing;
    public CameraTarget Target { get; private set; }
    public string CameraIp => Target.Ip;
    public bool? RequestedDemoMode { get; private set; }
    internal event Action<string>? PresetStopFailed;

    internal CameraSettingsDialog(string cameraIp, CameraSession? session = null, string? settingsPath = null, string? appearancePath = null, string? languagePath = null)
        : this(new CameraTarget(cameraIp), session, settingsPath, appearancePath, languagePath)
    {
    }

    internal CameraSettingsDialog(CameraTarget target, CameraSession? session = null, string? settingsPath = null,
        string? appearancePath = null, string? languagePath = null,
        Func<CancellationToken, Task<IReadOnlyList<DiscoveredCamera>>>? discover = null)
    {
        this.session = session;
        this.settingsPath = settingsPath;
        this.discover = discover ?? OnvifDiscovery.FindAsync;
        Target = target;
        savedAutomatic = session?.Automatic ?? new();
        Title = Texts.Settings_Title; Width = 760; Height = 570; MinWidth = 600; MinHeight = 400; ShowInTaskbar = false;
        Address = new() { Text = target.Ip, Name = "cameraAddress", MaxLength = 64, MaxWidth = 280, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 210 };
        AutomationProperties.SetName(Address, Texts.Camera_Address);
        SaveAddress = PrimaryButton(Texts.Common_Save, SaveCamera, "saveConfiguration");
        close = Ui.Button(Texts.Common_Close, Close); close.IsCancel = true;
        DemoAction = Ui.Button(session?.IsDemo == true ? Texts.Demo_SwitchCamera : Texts.Demo_Start, () => { RequestedDemoMode = session?.IsDemo != true; DialogResult = true; }, "demoAction");
        SaveAutomatic = Ui.Button(Texts.Automatic_Save, StoreAutomatic, "saveAutomaticPositions"); SaveAutomatic.HorizontalAlignment = HorizontalAlignment.Left;
        findCamera = PrimaryButton(Texts.Camera_Discovery_Find, async () => await FindCamerasAsync(), "findCamera");
        findCamera.HorizontalAlignment = HorizontalAlignment.Left;
        useManualIp = Ui.Button(Texts.Camera_Discovery_Manual, UseManualIp, "useManualCameraIp");
        useManualIp.HorizontalAlignment = HorizontalAlignment.Left;
        manualEntry = Ui.Stack(Ui.Text(Texts.Camera_Address), Address);
        manualEntry.Visibility = Visibility.Collapsed;
        manualEntry.Margin = new(0, 8, 0, 0);
        AutomationProperties.SetName(discoveryResults, Texts.Camera_Discovery_Results);
        discoveryResults.SelectionChanged += (_, _) =>
        {
            if (discoveryResults.SelectedItem is CameraChoice)
                manualEntry.Visibility = Visibility.Collapsed;
            UpdateAddress();
        };
        discoveryFeedback.Visibility = Visibility.Collapsed;
        var automatic = Ui.Surface(Ui.Stack(SectionTitle(Texts.Camera_Discovery_Automatic), discoveryFeedback,
            findCamera, discoveryResults), new(14));
        automatic.SetResourceReference(Border.BackgroundProperty, "SelectionBrush");
        automatic.Margin = new(0, 0, 0, 12);
        var manual = Ui.Surface(Ui.Stack(SectionTitle(Texts.Camera_Setup_Manual), useManualIp, manualEntry), new(14));
        bool configured = target.Ip.Length > 0;
        cameraSetup = Ui.Stack(Ui.Heading(configured ? Texts.Camera_Setup_Change : Texts.Camera_Setup_Title), automatic, manual, feedback);
        cameraSetup.Visibility = configured ? Visibility.Collapsed : Visibility.Visible;
        var changeCamera = PrimaryButton(Texts.Camera_Setup_Change, OpenCameraSetup, "changeCamera");
        changeCamera.HorizontalAlignment = HorizontalAlignment.Left;
        cameraOverview = Ui.Stack(Ui.Heading(Texts.Camera_Setup_Configured),
            CameraSummaryRow(Texts.Camera_Address, target.Ip),
            CameraSummaryRow(Texts.Camera_Setup_Mode, target.DeviceId != null ? Texts.Camera_Discovery_Automatic : Texts.Camera_Setup_FixedIp),
            changeCamera);
        cameraOverview.Visibility = configured ? Visibility.Visible : Visibility.Collapsed;
        pages[SettingsPage.Camera] = Ui.Stack(cameraOverview, cameraSetup);
        pages[SettingsPage.Presets] = Ui.Stack(Ui.Heading(Texts.Settings_Presets), Ui.Text(Texts.Preset_Description, "MutedBrush"), presets);
        pages[SettingsPage.Automatic] = Ui.Stack(Ui.Heading(Texts.Settings_Automatic), Ui.Text(Texts.Automatic_Description, "MutedBrush"), Ui.Text(Texts.Automatic_Start), StartPreset, Ui.Text(Texts.Automatic_Exit), ExitPreset, SaveAutomatic, automaticFeedback);
        pages[SettingsPage.Demo] = Ui.Stack(Ui.Heading(Texts.Settings_Demo), Ui.Text(session?.IsDemo == true ? Texts.Demo_Active : Texts.Demo_Description), DemoAction);
        pages[SettingsPage.Help] = Ui.Stack(Ui.Heading(Texts.Settings_Help), ReadOnlyText(CameraHelp.Text, "cameraHelp"));
        var support = Ui.Button(Texts.About_Support, () =>
        {
            try { Process.Start(new ProcessStartInfo(AppInformation.ProjectUrl) { UseShellExecute = true }); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException) { supportFeedback.Text = Texts.Format(Texts.About_BrowserFailed, e.Message); }
        });
        supportFeedback.SetResourceReference(TextBlock.ForegroundProperty, "ErrorBrush");
        pages[SettingsPage.About] = Ui.Stack(Ui.Heading(Texts.Settings_About), Ui.Text(Texts.Format(Texts.About_Details, AppInformation.Version, AppInformation.Description, AppInformation.Publisher)), support, supportFeedback, ReadOnlyText(AppInformation.PrivacyText, "privacyInformation"));
        AppearanceChoice.Items.Add(new AppearanceChoiceItem(Appearance.Dark, Texts.Appearance_Dark));
        AppearanceChoice.Items.Add(new AppearanceChoiceItem(Appearance.Light, Texts.Appearance_Light));
        AppearanceChoice.Items.Add(new AppearanceChoiceItem(Appearance.System, Texts.Common_System));
        Appearance selectedAppearance = Theme.Preference;
        AppearanceChoice.SelectedItem = AppearanceChoice.Items.Cast<AppearanceChoiceItem>().Single(item => item.Value == selectedAppearance);
        var appearanceFeedback = Ui.Text("");
        SaveAppearance = Ui.Button(Texts.Appearance_Save, () =>
        {
            if (AppearanceChoice.SelectedItem is not AppearanceChoiceItem choice) return;
            try
            {
                Theme.SetPreference(choice.Value, appearancePath); selectedAppearance = choice.Value;
                SaveAppearance!.IsEnabled = false; appearanceFeedback.Text = Texts.Appearance_Saved;
                appearanceFeedback.SetResourceReference(TextBlock.ForegroundProperty, "SuccessBrush");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { appearanceFeedback.Text = Texts.Format(Texts.Appearance_SaveFailed, e.Message); appearanceFeedback.SetResourceReference(TextBlock.ForegroundProperty, "ErrorBrush"); }
        }, "saveAppearance");
        SaveAppearance.IsEnabled = false;
        AppearanceChoice.SelectionChanged += (_, _) => SaveAppearance.IsEnabled = AppearanceChoice.SelectedItem is AppearanceChoiceItem item && item.Value != selectedAppearance;
        AutomationProperties.SetName(AppearanceChoice, Texts.Appearance_Scheme);
        pages[SettingsPage.Appearance] = Ui.Stack(Ui.Heading(Texts.Settings_Appearance), Ui.Text(Texts.Appearance_Scheme), AppearanceChoice, SaveAppearance, appearanceFeedback,
            Ui.Text(Texts.Appearance_Description, "MutedBrush"));
        LanguageChoice.Items.Add(new LanguageChoiceItem(AppLanguage.System, Texts.Common_System));
        LanguageChoice.Items.Add(new LanguageChoiceItem(AppLanguage.German, "Deutsch"));
        LanguageChoice.Items.Add(new LanguageChoiceItem(AppLanguage.English, "English"));
        LanguageChoice.Items.Add(new LanguageChoiceItem(AppLanguage.Spanish, "Español"));
        LanguageChoice.Items.Add(new LanguageChoiceItem(AppLanguage.Italian, "Italiano"));
        LanguageChoice.Items.Add(new LanguageChoiceItem(AppLanguage.Russian, "Русский"));
        AppLanguage selectedLanguage = LanguageSettings.Load(languagePath);
        LanguageChoice.SelectedItem = LanguageChoice.Items.Cast<LanguageChoiceItem>().Single(item => item.Value == selectedLanguage);
        var languageFeedback = Ui.Text("");
        SaveLanguage = Ui.Button(Texts.Language_Save, () =>
        {
            if (LanguageChoice.SelectedItem is not LanguageChoiceItem choice) return;
            try
            {
                LanguageSettings.Save(choice.Value, languagePath); selectedLanguage = choice.Value;
                SaveLanguage!.IsEnabled = false; languageFeedback.Text = Texts.Language_Saved;
                languageFeedback.SetResourceReference(TextBlock.ForegroundProperty, "SuccessBrush");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { languageFeedback.Text = Texts.Format(Texts.Language_SaveFailed, e.Message); languageFeedback.SetResourceReference(TextBlock.ForegroundProperty, "ErrorBrush"); }
        }, "saveLanguage");
        SaveLanguage.IsEnabled = false;
        LanguageChoice.SelectionChanged += (_, _) => SaveLanguage.IsEnabled = LanguageChoice.SelectedItem is LanguageChoiceItem item && item.Value != selectedLanguage;
        AutomationProperties.SetName(LanguageChoice, Texts.Settings_Language);
        pages[SettingsPage.Language] = Ui.Stack(Ui.Heading(Texts.Settings_Language), LanguageChoice, SaveLanguage, languageFeedback,
            Ui.Text(Texts.Language_Description, "MutedBrush"));
        foreach (var id in pages.Keys)
        {
            if (session?.IsCamDummy == true && id is SettingsPage.Camera or SettingsPage.Demo) continue;
            Navigation.Items.Add(new ListBoxItem { Content = new TextBlock { Text = PageTitle(id), TextWrapping = TextWrapping.Wrap }, Tag = id });
        }
        Navigation.SelectionChanged += (_, _) => { var key = (SettingsPage)((ListBoxItem)Navigation.SelectedItem).Tag; if (page.Content is ScrollViewer previous) previous.Content = null; page.Content = Ui.Scroll(pages[key]); UpdateAddress(); };
        var body = new Grid(); body.ColumnDefinitions.Add(new() { Width = new(185) }); body.ColumnDefinitions.Add(new());
        Navigation.Margin = new(8); Navigation.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled); body.Children.Add(Navigation);
        page.Margin = new(18); Grid.SetColumn(page, 1); body.Children.Add(page);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(12, 8, 12, 8) };
        SaveAddress.Margin = new(8, 4, 0, 4);
        actions.Children.Add(close);
        actions.Children.Add(SaveAddress);
        var layout = new DockPanel(); DockPanel.SetDock(actions, Dock.Bottom); layout.Children.Add(actions); layout.Children.Add(body); Content = layout;
        Address.TextChanged += (_, _) => UpdateAddress();
        Closed += (_, _) => discoverySearch?.Cancel();
        StartPreset.SelectionChanged += (_, _) => UpdateAutomatic(); ExitPreset.SelectionChanged += (_, _) => UpdateAutomatic();
        RefreshPresets(); RefreshAutomatic(); Navigation.SelectedIndex = 0;
    }

    private static string PageTitle(SettingsPage page) => page switch
    {
        SettingsPage.Camera => Texts.Settings_Camera,
        SettingsPage.Presets => Texts.Settings_Presets,
        SettingsPage.Automatic => Texts.Settings_Automatic,
        SettingsPage.Demo => Texts.Settings_Demo,
        SettingsPage.Help => Texts.Settings_Help,
        SettingsPage.About => Texts.Settings_About,
        SettingsPage.Appearance => Texts.Settings_Appearance,
        SettingsPage.Language => Texts.Settings_Language,
        _ => throw new ArgumentOutOfRangeException(nameof(page))
    };
    private static TextBox ReadOnlyText(string text, string name) => new() { Name = name, Text = text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, BorderThickness = new(0), Background = System.Windows.Media.Brushes.Transparent, Padding = new(0), AcceptsReturn = true };
    private static Button PrimaryButton(string label, Action action, string name)
    {
        var button = Ui.Button(label, action, name);
        button.SetResourceReference(StyleProperty, "PrimaryButton");
        return button;
    }

    private static TextBlock SectionTitle(string title)
    {
        var heading = Ui.Text(title);
        heading.FontWeight = FontWeights.SemiBold;
        heading.Margin = new(0, 0, 0, 6);
        return heading;
    }

    private static Grid CameraSummaryRow(string label, string value)
    {
        var row = new Grid();
        row.ColumnDefinitions.Add(new() { Width = new(130) });
        row.ColumnDefinitions.Add(new());
        var detail = Ui.Text(value);
        Grid.SetColumn(detail, 1);
        row.Children.Add(Ui.Text(label, "MutedBrush"));
        row.Children.Add(detail);
        return row;
    }

    private void OpenCameraSetup()
    {
        cameraOverview.Visibility = Visibility.Collapsed;
        cameraSetup.Visibility = Visibility.Visible;
        UpdateAddress();
        findCamera.Focus();
    }

    private sealed record CameraChoice(DiscoveredCamera Camera)
    {
        public override string ToString() => string.IsNullOrWhiteSpace(Camera.Name) ? Camera.Ip : $"{Camera.Name} · {Camera.Ip}";
    }

    private async Task FindCamerasAsync()
    {
        if (!findCamera.IsEnabled) return;
        using var search = new CancellationTokenSource();
        discoverySearch = search;
        findCamera.IsEnabled = false;
        manualEntry.Visibility = Visibility.Collapsed;
        discoveryResults.ItemsSource = null;
        discoveryResults.Visibility = Visibility.Collapsed;
        discoveryFeedback.Text = Texts.Camera_Discovery_Searching;
        discoveryFeedback.Visibility = Visibility.Visible;
        UpdateAddress();
        try
        {
            var cameras = await discover(search.Token);
            if (search.IsCancellationRequested) return;
            var choices = cameras.Select(camera => new CameraChoice(camera)).ToArray();
            discoveryResults.ItemsSource = choices;
            discoveryResults.Visibility = choices.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            discoveryFeedback.Visibility = choices.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            discoveryFeedback.Text = choices.Length > 0 ? "" : Texts.Camera_Discovery_NoResults;
            if (choices.Length == 1)
                discoveryResults.SelectedIndex = 0;
        }
        catch (OperationCanceledException) when (search.IsCancellationRequested) { }
        finally
        {
            if (discoverySearch == search)
            {
                discoverySearch = null;
                if (!search.IsCancellationRequested)
                    EnableSearchRetry();
            }
        }
    }

    private void EnableSearchRetry()
    {
        Ui.SetButtonLabel(findCamera, Texts.Camera_Discovery_FindAgain);
        findCamera.IsEnabled = true;
    }

    private void UseManualIp()
    {
        if (discoverySearch is { } search)
        {
            discoverySearch = null;
            search.Cancel();
            discoveryFeedback.Visibility = Visibility.Collapsed;
            EnableSearchRetry();
        }
        manualEntry.Visibility = Visibility.Visible;
        discoveryResults.SelectedItem = null;
        UpdateAddress();
        Address.Focus();
    }

    private CameraTarget? EditedTarget
    {
        get
        {
            if (discoveryResults.SelectedItem is CameraChoice choice)
                return new CameraTarget(choice.Camera.Ip, choice.Camera.DeviceId);
            if (manualEntry.Visibility == Visibility.Visible && CameraSettings.TryNormalizeIp(Address.Text, out var ip))
                return new CameraTarget(ip);
            return null;
        }
    }

    private void UpdateAddress()
    {
        bool onCamera = (Navigation.SelectedItem as ListBoxItem)?.Tag is SettingsPage.Camera;
        bool showSave = onCamera && cameraSetup.Visibility == Visibility.Visible;
        bool changed = EditedTarget is { } target && target != Target;
        bool edited = changed || (manualEntry.Visibility == Visibility.Visible && Address.Text.Trim() != CameraIp);
        SaveAddress.Visibility = showSave ? Visibility.Visible : Visibility.Collapsed;
        SaveAddress.IsEnabled = SaveAddress.IsDefault = showSave && changed;
        DemoAction.IsEnabled = !edited;
        pages[SettingsPage.Presets].IsEnabled = !edited;
        pages[SettingsPage.Automatic].IsEnabled = !edited && session != null;
        Ui.SetButtonLabel(close, showSave && (CameraIp.Length > 0 || edited) ? Texts.Common_Cancel : Texts.Common_Close);
    }
    internal void SaveCamera()
    {
        if ((Navigation.SelectedItem as ListBoxItem)?.Tag is not SettingsPage.Camera || EditedTarget is not { } target || target == Target) return;
        try { CameraSettings.SaveTarget(target, settingsPath); Target = target; DialogResult = true; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { feedback.Text = Texts.Format(Texts.Camera_SaveFailed, e.Message); feedback.SetResourceReference(TextBlock.ForegroundProperty, "ErrorBrush"); }
    }
    private void RefreshPresets()
    {
        presets.Children.Clear();
        if (session == null) { presets.Children.Add(Ui.Text(Texts.Camera_SetupFirst)); return; }
        foreach (int number in CameraSession.Buttons)
        {
            var row = new Grid { Margin = new(0, 0, 0, 6) }; row.ColumnDefinitions.Add(new()); row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            row.Children.Add(new TextBlock { Text = Texts.Format(Texts.Preset_Row, PresetSettings.Caption(number, session.Names[number]), session.Numbers[number]), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 10, 0) });
            var edit = Ui.Button(Texts.Common_Edit, () =>
            {
                var editor = new PresetEditorDialog(session, number) { Owner = this };
                editor.CloseStopFailed += error => PresetStopFailed?.Invoke(error);
                editor.ShowDialog(); RefreshPresets(); RefreshAutomatic();
            }, "editPreset" + number);
            Grid.SetColumn(edit, 1); row.Children.Add(edit); presets.Children.Add(row);
        }
    }
    private sealed record PresetChoice(int? Number, string Caption) { public override string ToString() => Caption; }
    private sealed record AppearanceChoiceItem(Appearance Value, string Caption) { public override string ToString() => Caption; }
    private sealed record LanguageChoiceItem(AppLanguage Value, string Caption) { public override string ToString() => Caption; }
    private static int? Selection(ComboBox combo) => (combo.SelectedItem as PresetChoice)?.Number;
    internal void RefreshAutomatic()
    {
        refreshing = true;
        try
        {
            foreach (var (combo, saved) in new[] { (StartPreset, savedAutomatic.StartPreset), (ExitPreset, savedAutomatic.ExitPreset) })
            {
                int? selected = combo.Items.Count == 0 ? saved : Selection(combo);
                combo.Items.Clear(); combo.Items.Add(new PresetChoice(null, Texts.Automatic_None));
                foreach (int n in CameraSession.Buttons) combo.Items.Add(new PresetChoice(n, PresetSettings.Caption(n, session?.Names[n] ?? PresetSettings.DefaultName(n))));
                combo.SelectedItem = combo.Items.Cast<PresetChoice>().Single(c => c.Number == selected);
            }
        }
        finally { refreshing = false; UpdateAutomatic(); }
    }
    private void UpdateAutomatic()
    {
        if (refreshing) return;
        SaveAutomatic.IsEnabled = session != null && (Selection(StartPreset) != savedAutomatic.StartPreset || Selection(ExitPreset) != savedAutomatic.ExitPreset);
    }
    internal void StoreAutomatic()
    {
        if (session == null || !SaveAutomatic.IsEnabled) return;
        var choices = new AutomaticPositions { StartPreset = Selection(StartPreset), ExitPreset = Selection(ExitPreset) };
        try { session.SaveAutomatic(choices); savedAutomatic = choices; automaticFeedback.Text = Texts.Automatic_Saved; automaticFeedback.SetResourceReference(TextBlock.ForegroundProperty, "SuccessBrush"); UpdateAutomatic(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { automaticFeedback.Text = Texts.Format(Texts.Automatic_SaveFailed, e.Message); automaticFeedback.SetResourceReference(TextBlock.ForegroundProperty, "ErrorBrush"); }
    }
}
