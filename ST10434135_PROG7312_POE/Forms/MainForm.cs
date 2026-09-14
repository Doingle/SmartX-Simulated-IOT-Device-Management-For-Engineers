namespace SmartX.Interface.Forms;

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
    private readonly Panel PanelNav;
    private readonly FlowLayoutPanel PanelPillarList;
    private readonly Panel PanelContentHost;
    private readonly Button ButtonPillar1;
    private readonly Button ButtonPillar2;
    private readonly Button ButtonPillar3;
    private LandingView? ViewPillar1;

    #endregion

    #region Constructors

    // initialises a new instance of MainForm configuring 1280x800 minimal layout navigation shell and API client
    public MainForm()
    {
        this.ApiClient = new SmartXApiClient();

        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.Text = "Smart-X IoT Telemetry Platform";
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
        headerBar.Controls.Add(labelTitle);

        this.PanelNav = new Panel
        {
            Dock = DockStyle.Left,
            Width = 220,
            BackColor = Theme.Surface,
            Padding = new Padding(Theme.SpacingSm)
        };

        Label labelNavHeader = new Label
        {
            Text = "SYSTEM PILLARS",
            Font = Theme.Caption,
            ForeColor = Theme.TextMuted,
            Dock = DockStyle.Top,
            Height = 30
        };
        this.PanelNav.Controls.Add(labelNavHeader);

        this.PanelPillarList = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false
        };

        this.ButtonPillar1 = CreatePillarButton("1. Sensor Data Ingestion", enabled: true);
        this.ButtonPillar2 = CreatePillarButton("2. Command Stream", enabled: false);
        this.ButtonPillar3 = CreatePillarButton("3. Network Topology", enabled: false);

        this.ButtonPillar1.Click += this.ButtonPillar1_Click;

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

        this.ShowPillar1();
    }

    #endregion

    #region Methods

    //------------------------------
    // this method switches active view content host to pillar 1 telemetry dashboard
    private void ShowPillar1()
    {

        if (this.ViewPillar1 == null)
        {
            this.ViewPillar1 = new LandingView(this.ApiClient);
        }

        this.PanelContentHost.Controls.Clear();
        this.ViewPillar1.Dock = DockStyle.Fill;
        this.PanelContentHost.Controls.Add(this.ViewPillar1);

    }

    #endregion

    #region Event Handlers

    //------------------------------
    // this method handles click events on pillar 1 navigation button
    private void ButtonPillar1_Click(object? sender, EventArgs e)
    {

        this.ShowPillar1();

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

    #endregion
}
//------------------------------EOF------------------------------\\