namespace SmartX.Interface.Forms;

using SmartX.Interface.Contracts;
using SmartX.Interface.Services;
using SmartX.Interface.Theme;
using SmartX.Interface.Views;

/// <summary>
/// primary shell form hosting the 3 pillar navigation menu and dynamic content view panel
/// </summary>
public class MainForm : Form
{
    #region Fields

    private readonly SmartXApiClient ApiClient;
    private readonly LiveUpdatesClient Live;
    private readonly ToastNotifier Toasts;
    private readonly Label LabelLiveState;
    private readonly Panel PanelNav;
    private readonly FlowLayoutPanel PanelPillarList;
    private readonly Panel PanelContentHost;
    private readonly Button ButtonPillar1;
    private readonly Button ButtonPillar2;
    private readonly Button ButtonPillar3;
    private LandingView? ViewPillar1;
    private CommandStreamView? ViewPillar2;
    private NetworkTopologyView? ViewPillar3;
    private UserControl? CurrentView;

    #endregion

    #region Constructors

    // initialises a new instance of MainForm configuring 1280x800 minimal layout navigation shell and API client
    public MainForm()
    {
        this.ApiClient = new SmartXApiClient();
        this.Live = new LiveUpdatesClient();
        this.Toasts = new ToastNotifier(this);

        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.Text = "SmartX IoT Telemetry Platform";
        this.MinimumSize = new Size(1280, 800);
        this.Size = new Size(1366, 868);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Theme.LightBackground;

        Panel headerBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = Theme.Background,
            Padding = new Padding(Theme.SpacingMd, 12, Theme.SpacingMd, 12)
        };

        Label labelTitle = new Label
        {
            Text = "Smart-X  |  IoT Telemetry Platform",
            Font = Theme.Heading3,
            ForeColor = Theme.TextPrimary,
            Dock = DockStyle.Left,
            AutoSize = true
        };
        this.LabelLiveState = new Label
        {
            Text = "● push offline, polling",
            Font = Theme.Caption,
            ForeColor = Theme.Danger,
            Dock = DockStyle.Right,
            AutoSize = true,
            Padding = new Padding(0, 4, Theme.SpacingSm, 0)
        };
        headerBar.Controls.Add(this.LabelLiveState);
        headerBar.Controls.Add(labelTitle);

        this.PanelNav = new Panel
        {
            Dock = DockStyle.Left,
            Width = 220,
            BackColor = Theme.Surface,
            Padding = new Padding(Theme.SpacingSm)
        };


        this.PanelPillarList = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false
        };

        this.ButtonPillar1 = CreatePillarButton("1. Sensor Data Ingestion", enabled: true);
        this.ButtonPillar2 = CreatePillarButton("2. Command Stream", enabled: true);
        this.ButtonPillar3 = CreatePillarButton("3. Network Topology", enabled: true);

        this.ButtonPillar1.Click += this.ButtonPillar1_Click;
        this.ButtonPillar2.Click += this.ButtonPillar2_Click;
        this.ButtonPillar3.Click += this.ButtonPillar3_Click;

        this.PanelPillarList.Controls.Add(this.ButtonPillar1);
        this.PanelPillarList.Controls.Add(this.ButtonPillar2);
        this.PanelPillarList.Controls.Add(this.ButtonPillar3);

        this.PanelNav.Controls.Add(this.PanelPillarList);

        this.PanelContentHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.LightBackground
        };

        this.Controls.Add(this.PanelContentHost);
        this.Controls.Add(this.PanelNav);
        this.Controls.Add(headerBar);

        this.Live.StateChanged += (s, state) => this.UpdateLiveStateIndicator(state);
        this.Live.AlertChanged += (s, alert) => this.Toasts.ShowAlert(alert);
        this.Live.TopologyChanged += (s, change) => this.Toasts.ShowMeshChange(change);
        this.Toasts.DeviceRequested += (s, mac) =>
        {
            this.ShowPillar(2);
            this.ViewPillar2?.FocusDevice(mac);
        };

        // started after the window is visible so the ui thread is never blocked
        this.Shown += async (s, e) => await this.Live.StartAsync();

        this.FormClosing += (s, e) =>
        {
            // this if statement deactivates the current view so timers stop on application exit
            if (this.CurrentView is IActivatableView activatable)
            {
                activatable.OnDeactivated();
            }

            _ = this.Live.DisposeAsync();
        };

        this.ShowPillar(1);
    }

    #endregion

    #region Methods

    //------------------------------
    // this method shows a pillar view, reusing the cached instance so its state survives navigation
    private void ShowPillar(int pillar)
    {

        UserControl next;
        switch (pillar)
        {
            case 2:
                if (this.ViewPillar2 == null)
                {
                    this.ViewPillar2 = new CommandStreamView(this.ApiClient, this.Live);
                }
                next = this.ViewPillar2;
                break;

            case 3:
                if (this.ViewPillar3 == null)
                {
                    this.ViewPillar3 = new NetworkTopologyView(this.ApiClient, this.Live);
                }
                next = this.ViewPillar3;
                break;

            case 1:
            default:
                if (this.ViewPillar1 == null)
                {
                    this.ViewPillar1 = new LandingView(this.ApiClient);
                }
                next = this.ViewPillar1;
                break;
        }

        // this if statement ignores a click on the pillar that is already showing
        if (ReferenceEquals(next, this.CurrentView))
        {
            return;
        }

        // this if statement pauses the outgoing view's background work before it is hidden
        if (this.CurrentView is IActivatableView outgoing)
        {
            outgoing.OnDeactivated();
        }

        // Controls.Clear only detaches the cached view, it is not disposed so its state is kept
        this.PanelContentHost.Controls.Clear();
        next.Dock = DockStyle.Fill;
        this.PanelContentHost.Controls.Add(next);
        this.CurrentView = next;
        this.HighlightPillar(pillar);

        if (next is IActivatableView incoming)
        {
            incoming.OnActivated();
        }

    }

    //------------------------------
    // this method highlights the active pillar button and resets the other buttons
    private void HighlightPillar(int pillar)
    {

        this.ButtonPillar1.BackColor = pillar == 1 ? Theme.Accent : Theme.Border;
        this.ButtonPillar1.ForeColor = pillar == 1 ? Theme.TextPrimary : Theme.TextSecondary;

        this.ButtonPillar2.BackColor = pillar == 2 ? Theme.Accent : Theme.Border;
        this.ButtonPillar2.ForeColor = pillar == 2 ? Theme.TextPrimary : Theme.TextSecondary;

        this.ButtonPillar3.BackColor = pillar == 3 ? Theme.Accent : Theme.Border;
        this.ButtonPillar3.ForeColor = pillar == 3 ? Theme.TextPrimary : Theme.TextSecondary;

    }

    #endregion

    #region Event Handlers

    //------------------------------
    // this method handles click events on pillar 1 navigation button
    private void ButtonPillar1_Click(object? sender, EventArgs e)
    {

        this.ShowPillar(1);

    }

    //------------------------------
    // this method handles click events on pillar 2 navigation button
    private void ButtonPillar2_Click(object? sender, EventArgs e)
    {

        this.ShowPillar(2);

    }

    //------------------------------
    // this method handles click events on pillar 3 navigation button
    private void ButtonPillar3_Click(object? sender, EventArgs e)
    {

        this.ShowPillar(3);

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method constructs a styled navigation button for a pillar
    private static Button CreatePillarButton(string titleText, bool enabled)
    {

        Button button = new Button
        {
            Text = titleText,
            Font = Theme.BodyStrong,
            ForeColor = enabled ? Theme.TextPrimary : Theme.DisabledText,
            BackColor = enabled ? Theme.Accent : Theme.DisabledBackground,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(200, 48),
            Margin = new Padding(0, 0, 0, Theme.SpacingSm),
            Enabled = enabled
        };

        return button;

    }

    //------------------------------
    // this helper method updates the header push indicator text and colour to match the current signalr state
    private void UpdateLiveStateIndicator(LiveConnectionState state)
    {

        switch (state)
        {
            case LiveConnectionState.Connected:
                this.LabelLiveState.Text = "● push connected";
                this.LabelLiveState.ForeColor = Theme.Success;
                break;

            case LiveConnectionState.Connecting:
            case LiveConnectionState.Reconnecting:
                this.LabelLiveState.Text = "● connecting";
                this.LabelLiveState.ForeColor = Theme.Warning;
                break;

            default:
                this.LabelLiveState.Text = "● push offline, polling";
                this.LabelLiveState.ForeColor = Theme.Danger;
                break;
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\