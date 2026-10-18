namespace SmartX.Interface.Views;

using SmartX.Interface.Services;
using SmartX.Interface.Theme;

/// <summary>
/// container user control hosting pillar 1 sub views dashboard registration and attachments
/// </summary>
public class LandingView : UserControl, IActivatableView
{
    #region Fields

    private readonly SmartXApiClient ApiClient;
    private readonly FlowLayoutPanel PanelSubNav;
    private readonly Panel PanelSubContent;
    private readonly Button ButtonDashboard;
    private readonly Button ButtonRegistration;
    private readonly Button ButtonAttachments;

    private TelemetryDashboardView? ViewDashboard;
    private SensorRegistrationView? ViewRegistration;
    private AttachmentView? ViewAttachments;
    private bool IsActive;
    private string CurrentSubView = string.Empty;

    #endregion

    #region Constructors

    // initialises a new instance of LandingView with sub navigation controls and content view hosting
    public LandingView(SmartXApiClient apiClient)
    {
        this.ApiClient = apiClient;
        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.Dock = DockStyle.Fill;
        this.BackColor = Theme.LightBackground;

        this.PanelSubNav = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = Theme.SurfaceRaised,
            Padding = new Padding(Theme.SpacingSm, Theme.SpacingXs, Theme.SpacingSm, Theme.SpacingXs),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        this.ButtonDashboard = CreateSubNavButton("Live Telemetry Dashboard");
        this.ButtonRegistration = CreateSubNavButton("Register IoT Sensor");
        this.ButtonAttachments = CreateSubNavButton("Sensor Attachments Log");

        this.ButtonDashboard.Click += (s, e) => this.ShowSubView("dashboard");
        this.ButtonRegistration.Click += (s, e) => this.ShowSubView("registration");
        this.ButtonAttachments.Click += (s, e) => this.ShowSubView("attachments");

        this.PanelSubNav.Controls.Add(this.ButtonDashboard);
        this.PanelSubNav.Controls.Add(this.ButtonRegistration);
        this.PanelSubNav.Controls.Add(this.ButtonAttachments);

        this.PanelSubContent = new Panel
        {
            Dock = DockStyle.Fill
        };

        this.Controls.Add(this.PanelSubContent);
        this.Controls.Add(this.PanelSubNav);

        this.ShowSubView("dashboard");
    }

    #endregion

    #region Methods

    //------------------------------
    // this method switches the active sub view control hosted inside the content panel
    public void ShowSubView(string viewKey)
    {

        // this if statement pauses the dashboard timer when the operator moves to another sub view
        if (this.CurrentSubView == "dashboard" && viewKey.ToLowerInvariant() != "dashboard" && this.ViewDashboard != null)
        {
            this.ViewDashboard.OnDeactivated();
        }

        this.PanelSubContent.Controls.Clear();
        this.ResetSubButtonStyles();

        string normalizedKey = viewKey.ToLowerInvariant();
        switch (normalizedKey)
        {
            case "registration":
                if (this.ViewRegistration == null)
                {
                    this.ViewRegistration = new SensorRegistrationView(this.ApiClient);
                }
                this.PanelSubContent.Controls.Add(this.ViewRegistration);
                HighlightButton(this.ButtonRegistration);
                break;

            case "attachments":
                if (this.ViewAttachments == null)
                {
                    this.ViewAttachments = new AttachmentView(this.ApiClient);
                }
                this.PanelSubContent.Controls.Add(this.ViewAttachments);
                HighlightButton(this.ButtonAttachments);
                break;

            case "dashboard":
            default:
                if (this.ViewDashboard == null)
                {
                    this.ViewDashboard = new TelemetryDashboardView(this.ApiClient);
                }
                this.PanelSubContent.Controls.Add(this.ViewDashboard);
                HighlightButton(this.ButtonDashboard);
                if (this.IsActive)
                {
                    this.ViewDashboard.OnActivated();
                }
                normalizedKey = "dashboard";
                break;
        }

        this.CurrentSubView = normalizedKey;

    }

    //------------------------------
    // this method activates the view and resumes the dashboard when it is the visible sub view
    public void OnActivated()
    {

        this.IsActive = true;
        if (this.CurrentSubView == "dashboard")
        {
            this.ViewDashboard?.OnActivated();
        }

    }

    //------------------------------
    // this method deactivates the view and pauses the dashboard
    public void OnDeactivated()
    {

        this.IsActive = false;
        this.ViewDashboard?.OnDeactivated();

    }

    //------------------------------
    // this method resets visual background styling for all sub navigation buttons
    private void ResetSubButtonStyles()
    {

        this.ButtonDashboard.BackColor = Theme.Border;
        this.ButtonDashboard.ForeColor = Theme.TextSecondary;

        this.ButtonRegistration.BackColor = Theme.Border;
        this.ButtonRegistration.ForeColor = Theme.TextSecondary;

        this.ButtonAttachments.BackColor = Theme.Border;
        this.ButtonAttachments.ForeColor = Theme.TextSecondary;

    }

    //------------------------------
    // this method applies highlighted active background styling to the active sub navigation button
    private static void HighlightButton(Button btn)
    {

        btn.BackColor = Theme.Accent;
        btn.ForeColor = Theme.TextPrimary;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method creates a styled sub navigation button control
    private static Button CreateSubNavButton(string text)
    {

        return new Button
        {
            Text = text,
            Font = Theme.BodyStrong,
            FlatStyle = FlatStyle.Flat,
            Height = 32,
            Width = 185,
            Margin = new Padding(0, 0, Theme.SpacingSm, 0)
        };

    }

    #endregion
}
//------------------------------EOF------------------------------\\