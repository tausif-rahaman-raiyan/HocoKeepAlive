using HocoKeepAlive.Audio;
using HocoKeepAlive.Configuration;

namespace HocoKeepAlive.UI;

public sealed partial class MainForm : Form
{
    private static readonly Color Background = Color.FromArgb(15, 18, 26);
    private static readonly Color Surface = Color.FromArgb(24, 29, 40);
    private static readonly Color SurfaceAlt = Color.FromArgb(31, 37, 50);
    private static readonly Color Accent = Color.FromArgb(132, 156, 255);
    private static readonly Color TextMain = Color.FromArgb(239, 242, 249);
    private static readonly Color TextSoft = Color.FromArgb(151, 161, 180);
    private static readonly Color Green = Color.FromArgb(91, 210, 151);
    private static readonly Color Amber = Color.FromArgb(245, 190, 91);
    private readonly AudioKeepAliveService _audio;
    private readonly AppSettings _settings;
    private readonly Action _onExit;
    private readonly Panel _content;
    private readonly Label _statusTitle;
    private readonly Label _statusDescription;
    private readonly Button _startStop;
    private readonly Label _deviceSummary;
    private readonly System.Windows.Forms.Timer _refreshTimer;
    private ComboBox? _devicePicker;
    private bool _closing;
    private bool _wasActiveBeforeSleep;
    private readonly System.Windows.Forms.Timer _wakeRecoveryTimer = new() { Interval = 1800 };

    public MainForm(AudioKeepAliveService audioService, AppSettings settings, Icon appIcon, Action onExit)
    {
        _audio = audioService;
        _settings = settings;
        _onExit = onExit;
        Icon = appIcon;
        Text = "Keep Alive";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1040, 700);
        MinimumSize = new Size(820, 590);
        BackColor = Background;
        ForeColor = TextMain;
        Font = new Font("Segoe UI", 9.5F);
        AutoScaleMode = AutoScaleMode.Dpi;

        var shell = new Panel { Dock = DockStyle.Fill, BackColor = Background, Padding = new Padding(22) };
        var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Background };
        var brand = new Label { Text = "KEEP ALIVE", Font = new Font("Segoe UI", 15, FontStyle.Bold), ForeColor = TextMain, AutoSize = true, Location = new Point(2, 5) };
        var subtitle = new Label { Text = "Bluetooth connection manager", Font = new Font("Segoe UI", 9), ForeColor = TextSoft, AutoSize = true, Location = new Point(3, 32) };
        header.Controls.Add(brand);
        header.Controls.Add(subtitle);
        shell.Controls.Add(header);

        var sidebar = new Panel { Dock = DockStyle.Left, Width = 178, BackColor = Background, Padding = new Padding(0, 12, 12, 0) };
        var navStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Background };
        sidebar.Controls.Add(navStack);
        _content = new Panel { Dock = DockStyle.Fill, BackColor = Background, Padding = new Padding(14, 10, 0, 0), AutoScroll = true };
        shell.Controls.Add(_content);
        shell.Controls.Add(sidebar);
        Controls.Add(shell);

        AddNav(navStack, "Overview", () => ShowOverview());
        AddNav(navStack, "Bluetooth device", () => ShowDevices());
        AddNav(navStack, "Protection", () => ShowProtection());
        AddNav(navStack, "Preferences", () => ShowPreferences());
        var exit = new Button { Text = "Exit application", Width = 150, Height = 38, FlatStyle = FlatStyle.Flat, ForeColor = TextSoft, BackColor = Background, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 18, 0, 0), Cursor = Cursors.Hand };
        exit.FlatAppearance.BorderSize = 0;
        exit.Click += (_, _) => _onExit();
        navStack.Controls.Add(exit);

        _statusTitle = new Label { Text = "Starting…", Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = TextMain, AutoSize = true };
        _statusDescription = new Label { Text = "Checking audio and Bluetooth state", Font = new Font("Segoe UI", 10), ForeColor = TextSoft, AutoSize = true };
        _startStop = MakeButton("Start protection", Accent, Color.FromArgb(15, 18, 26), 164, 44);
        _startStop.Click += (_, _) => _audio.Toggle();
        _deviceSummary = new Label { Text = _settings.PreferredDeviceName, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = TextMain, AutoSize = true };

        _audio.StateChanged += AudioStateChanged;
        _refreshTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _refreshTimer.Tick += (_, _) => UpdateStatus();
        _refreshTimer.Start();
        _wakeRecoveryTimer.Tick += (_, _) =>
        {
            _wakeRecoveryTimer.Stop();
            if (_settings.AutoStartAfterWake && _wasActiveBeforeSleep)
            {
                _wasActiveBeforeSleep = false;
                _audio.Start();
            }
        };
        ShowOverview();
        UpdateStatus();
        FormClosing += OnFormClosing;
    }

    private void AddNav(FlowLayoutPanel panel, string text, Action action)
    {
        var button = new Button { Text = text, Width = 150, Height = 42, FlatStyle = FlatStyle.Flat, ForeColor = TextSoft, BackColor = Background, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 3, 0, 3), Cursor = Cursors.Hand };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Surface;
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
    }

    public void NavigateTo(string page)
    {
        switch (page?.Trim().ToLowerInvariant())
        {
            case "bluetooth":
            case "bluetooth device": ShowDevices(); break;
            case "protection":
            case "audio":
            case "audio & microphone": ShowProtection(); break;
            case "settings":
            case "preferences":
            case "automation": ShowPreferences(); break;
            default: ShowOverview(); break;
        }
    }

    private void ShowOverview()
    {
        _content.Controls.Clear();
        var page = Page("Connection overview", "A simple view of your Bluetooth keep-alive state.");
        var statusCard = Card(0, 76, Math.Max(520, _content.ClientSize.Width - 24), 176);
        _statusTitle.Location = new Point(24, 24);
        _statusDescription.Location = new Point(26, 66);
        _startStop.Location = new Point(24, 108);
        statusCard.Controls.Add(_statusTitle);
        statusCard.Controls.Add(_statusDescription);
        statusCard.Controls.Add(_startStop);
        page.Controls.Add(statusCard);

        var deviceCard = Card(0, 270, Math.Max(520, _content.ClientSize.Width - 24), 104);
        AddLabel(deviceCard, "SELECTED DEVICE", 22, 18, 8.5F, TextSoft, true);
        _deviceSummary.Location = new Point(22, 48);
        deviceCard.Controls.Add(_deviceSummary);
        var pair = MakeButton("Pair a device", SurfaceAlt, TextMain, 130, 36);
        pair.Location = new Point(492, 35);
        pair.Click += (_, _) => _audio.LaunchAutoPairAssistant();
        deviceCard.Controls.Add(pair);
        page.Controls.Add(deviceCard);

        var note = Card(0, 392, Math.Max(520, _content.ClientSize.Width - 24), 116);
        AddLabel(note, "AUTOMATIC BEHAVIOUR", 22, 18, 8.5F, TextSoft, true);
        AddLabel(note, "Media playback pauses the silent stream. It resumes when playback ends.", 22, 47, 10, TextMain);
        AddLabel(note, "WhatsApp microphone activity temporarily releases the Bluetooth audio stream.", 22, 73, 10, TextSoft);
        page.Controls.Add(note);
        _content.Controls.Add(page);
    }

    private void ShowDevices()
    {
        _content.Controls.Clear();
        var page = Page("Bluetooth device", "Choose an available playback endpoint or open Windows pairing.");
        var card = Card(0, 76, Math.Max(520, _content.ClientSize.Width - 24), 230);
        AddLabel(card, "PLAYBACK DEVICE", 22, 22, 8.5F, TextSoft, true);
        _devicePicker = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(22, 55), Width = Math.Max(350, card.ClientSize.Width - 60), Height = 34, BackColor = SurfaceAlt, ForeColor = TextMain, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10) };
        var devices = AudioDeviceService.GetPlaybackDevices();
        foreach (var device in devices) _devicePicker.Items.Add(device);
        _devicePicker.DisplayMember = "Name";
        int selected = devices.FindIndex(d => d.DeviceNumber == _settings.PreferredDeviceNumber);
        _devicePicker.SelectedIndex = selected >= 0 ? selected : 0;
        card.Controls.Add(_devicePicker);

        var save = MakeButton("Use selected device", Accent, Color.FromArgb(15, 18, 26), 170, 40);
        save.Location = new Point(22, 111);
        save.Click += (_, _) =>
        {
            if (_devicePicker.SelectedItem is AudioDeviceInfo device)
            {
                _settings.PreferredDeviceNumber = device.DeviceNumber;
                _settings.PreferredDeviceName = device.Name;
                _audio.TargetDeviceNumber = device.DeviceNumber;
                _audio.PreferredDeviceName = device.Name;
                _deviceSummary.Text = device.Name;
                _settings.Save();
                MessageBox.Show(this, "Playback device saved.", "Keep Alive", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        };
        card.Controls.Add(save);
        var pair = MakeButton("Open Bluetooth pairing", SurfaceAlt, TextMain, 190, 40);
        pair.Location = new Point(204, 111);
        pair.Click += (_, _) => _audio.LaunchAutoPairAssistant();
        card.Controls.Add(pair);
        var refresh = MakeButton("Refresh list", SurfaceAlt, TextMain, 120, 40);
        refresh.Location = new Point(22, 166);
        refresh.Click += (_, _) => ShowDevices();
        card.Controls.Add(refresh);
        AddLabel(card, "New devices must be paired and approved in Windows Bluetooth settings.", 160, 177, 8.5F, TextSoft);
        page.Controls.Add(card);
        _content.Controls.Add(page);
    }

    private void ShowProtection()
    {
        _content.Controls.Clear();
        var page = Page("Protection", "Keep the Bluetooth microphone available during calls.");
        var card = Card(0, 76, Math.Max(520, _content.ClientSize.Width - 24), 370);
        AddToggle(card, "WhatsApp microphone protection", "Pause the silent audio stream while a microphone or call is active.", 22, 22,
            _settings.CallProtectionMode, value => { _settings.CallProtectionMode = value; _audio.CallProtectionMode = value; Save(); });
        AddToggle(card, "Pause during music and video", "Yield the audio endpoint while other apps play media.", 22, 108,
            _settings.AutoPauseOnOtherAudio, value => { _settings.AutoPauseOnOtherAudio = value; _audio.AutoPauseOnOtherAudio = value; Save(); });
        AddToggle(card, "Prefer Bluetooth speaker", "Select a Bluetooth playback endpoint when one is available.", 22, 194,
            _settings.PreferBluetoothSoundbox, value => { _settings.PreferBluetoothSoundbox = value; _audio.PreferBluetoothSoundbox = value; Save(); });
        page.Controls.Add(card);
        _content.Controls.Add(page);
    }

    private void ShowPreferences()
    {
        _content.Controls.Clear();
        var page = Page("Preferences", "Connection and startup behaviour.");
        var card = Card(0, 76, Math.Max(520, _content.ClientSize.Width - 24), 290);
        AddToggle(card, "Allow trusted paired device connections", "Reconnect only to devices already paired and trusted by Windows.", 22, 22,
            _settings.AutoAllowTrustedConnections, value => { _settings.AutoAllowTrustedConnections = value; Save(); });
        AddToggle(card, "Auto-reconnect", "Retry the selected device when its playback endpoint returns.", 22, 108,
            _settings.AutoReconnectOnDeviceAvailable, value => { _settings.AutoReconnectOnDeviceAvailable = value; _audio.AutoReconnect = value; Save(); });
        AddToggle(card, "Start with Windows", "Launch Keep Alive in the notification area.", 22, 194,
            _settings.StartOnWindowsStartup, value => { _settings.StartOnWindowsStartup = value; Save(); });
        AddToggle(card, "Recover after Sleep / Hibernate", "Restore protection after Windows wakes, if it was active before sleep.", 22, 280,
            _settings.AutoStartAfterWake, value => { _settings.AutoStartAfterWake = value; Save(); });
        page.Controls.Add(card);
        AddLabel(page, "Windows still requires confirmation when pairing a new device. Keep Alive does not silently accept unknown devices.", 4, 470, 9, TextSoft);
        _content.Controls.Add(page);
    }

    private Panel Page(string title, string description)
    {
        var page = new Panel { Width = Math.Max(520, _content.ClientSize.Width - 24), Height = 560, BackColor = Background };
        AddLabel(page, title, 0, 0, 21, TextMain, true);
        AddLabel(page, description, 2, 38, 9.5F, TextSoft);
        return page;
    }

    private static Panel Card(int x, int y, int width, int height) =>
        new() { Location = new Point(x, y), Size = new Size(width, height), BackColor = Surface, Padding = new Padding(0) };

    private static void AddLabel(Control parent, string text, int x, int y, float size, Color color, bool bold = false)
    {
        parent.Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = color, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular) });
    }

    private static Button MakeButton(string text, Color back, Color fore, int width, int height)
    {
        var button = new Button { Text = text, Size = new Size(width, height), BackColor = back, ForeColor = fore, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static void AddToggle(Control parent, string title, string description, int x, int y, bool initial, Action<bool> changed)
    {
        var heading = new Label { Text = title, Location = new Point(x, y), AutoSize = true, ForeColor = TextMain, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
        var detail = new Label { Text = description, Location = new Point(x, y + 27), AutoSize = true, ForeColor = TextSoft, Font = new Font("Segoe UI", 8.5F) };
        var toggle = new CheckBox { Checked = initial, Text = "Enabled", AutoSize = true, Location = new Point(Math.Max(390, parent.ClientSize.Width - 125), y + 3), ForeColor = Accent, BackColor = Surface };
        toggle.CheckedChanged += (_, _) => changed(toggle.Checked);
        parent.Controls.Add(heading);
        parent.Controls.Add(detail);
        parent.Controls.Add(toggle);
    }

    private void Save() => _settings.Save();

    private void AudioStateChanged(AudioEngineState state, string? message)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke(new Action(UpdateStatus)); } catch (InvalidOperationException) { }
    }

    private void UpdateStatus()
    {
        var state = _audio.State;
        bool active = state is AudioEngineState.Running or AudioEngineState.PausedByOtherAudio or AudioEngineState.PausedByCallOrMic or AudioEngineState.Recovering or AudioEngineState.DeviceUnavailable or AudioEngineState.Starting;
        _startStop.Text = active ? "Stop protection" : "Start protection";
        _startStop.BackColor = active ? Color.FromArgb(190, 76, 88) : Accent;
        switch (state)
        {
            case AudioEngineState.Running:
                _statusTitle.Text = "Running";
                _statusDescription.Text = "Keep-alive stream is active. No other media is using the device.";
                _statusTitle.ForeColor = Green;
                break;
            case AudioEngineState.PausedByOtherAudio:
                _statusTitle.Text = "Media Standby";
                _statusDescription.Text = "Media is playing. Keep Alive has yielded the audio endpoint.";
                _statusTitle.ForeColor = Amber;
                break;
            case AudioEngineState.PausedByCallOrMic:
                _statusTitle.Text = "Microphone Standby";
                _statusDescription.Text = "A call or microphone is active. The Bluetooth stream is temporarily released.";
                _statusTitle.ForeColor = Amber;
                break;
            case AudioEngineState.Recovering:
                _statusTitle.Text = "Reconnecting";
                _statusDescription.Text = "Waiting for the trusted Bluetooth device to return.";
                _statusTitle.ForeColor = Accent;
                break;
            case AudioEngineState.DeviceUnavailable:
                _statusTitle.Text = "Device disconnected";
                _statusDescription.Text = "The selected playback device is unavailable.";
                _statusTitle.ForeColor = Amber;
                break;
            case AudioEngineState.Error:
                _statusTitle.Text = "Needs attention";
                _statusDescription.Text = _audio.LastError ?? "The audio service reported an error.";
                _statusTitle.ForeColor = Color.FromArgb(245, 112, 122);
                break;
            case AudioEngineState.Starting:
                _statusTitle.Text = "Starting";
                _statusDescription.Text = "Preparing the audio connection.";
                _statusTitle.ForeColor = Accent;
                break;
            default:
                _statusTitle.Text = "Stopped";
                _statusDescription.Text = "Protection is currently off.";
                _statusTitle.ForeColor = TextSoft;
                break;
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int WmPowerBroadcast = 0x0218;
        const int PbtApmSuspend = 0x0004;
        const int PbtApmResumeSuspend = 0x0007;
        const int PbtApmResumeAutomatic = 0x0012;
        const int PbtApmResumeCritical = 0x0006;

        if (m.Msg == WmPowerBroadcast)
        {
            int powerEvent = unchecked((int)m.WParam.ToInt64());
            if (powerEvent == PbtApmSuspend)
            {
                _wasActiveBeforeSleep = _audio.State is AudioEngineState.Running or AudioEngineState.PausedByOtherAudio or AudioEngineState.PausedByCallOrMic or AudioEngineState.Recovering or AudioEngineState.DeviceUnavailable;
                _wakeRecoveryTimer.Stop();
            }
            else if (_settings.AutoStartAfterWake && _wasActiveBeforeSleep &&
                     powerEvent is PbtApmResumeSuspend or PbtApmResumeAutomatic or PbtApmResumeCritical)
            {
                _wakeRecoveryTimer.Stop();
                _wakeRecoveryTimer.Start();
            }
        }
        base.WndProc(ref m);
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_settings.MinimizeToTrayOnClose && e.CloseReason == CloseReason.UserClosing && !_closing)
        {
            e.Cancel = true;
            Hide();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _closing = true;
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
            _wakeRecoveryTimer.Stop();
            _wakeRecoveryTimer.Dispose();
            _audio.StateChanged -= AudioStateChanged;
        }
        base.Dispose(disposing);
    }
}
