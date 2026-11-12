namespace SmartX.Interface.Forms;

using System.Drawing;
using System.Windows.Forms;
using Theme = SmartX.Interface.Theme.Theme;

/// <summary>
/// borderless non-activating toast window shown for real time alerts and mesh outages
/// </summary>
public class ToastForm : Form
{
    #region Fields

    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;
    private readonly System.Windows.Forms.Timer AutoCloseTimer;

    #endregion

    #region Properties

    public string? MacAddress { get; }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            // prevents the toast from stealing keyboard focus or appearing in alt-tab
            cp.ExStyle |= WsExNoActivate | WsExToolWindow;
            return cp;
        }
    }

    #endregion

    public event EventHandler? Clicked;

    #region Constructors

    // initialises a new toast notification window
    public ToastForm(string title, string detail, Color accent, string? macAddress)
    {
        this.MacAddress = macAddress;
        this.FormBorderStyle = FormBorderStyle.None;
        this.ShowInTaskbar = false;
        this.StartPosition = FormStartPosition.Manual;
        this.Size = new Size(340, 76);
        this.BackColor = Theme.Surface;
        this.Cursor = Cursors.Hand;

        Panel accentStrip = new Panel
        {
            Dock = DockStyle.Left,
            Width = 6,
            BackColor = accent,
            Cursor = Cursors.Hand
        };

        Panel contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 10, 12, 10),
            Cursor = Cursors.Hand
        };

        Label labelTitle = new Label
        {
            Text = title,
            Font = Theme.BodyStrong,
            ForeColor = Theme.TextPrimary,
            AutoEllipsis = true,
            Dock = DockStyle.Top,
            Height = 22,
            Cursor = Cursors.Hand
        };

        Label labelDetail = new Label
        {
            Text = detail,
            Font = Theme.Caption,
            ForeColor = Theme.TextSecondary,
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            Cursor = Cursors.Hand
        };

        contentPanel.Controls.Add(labelDetail);
        contentPanel.Controls.Add(labelTitle);
        this.Controls.Add(contentPanel);
        this.Controls.Add(accentStrip);

        EventHandler clickHandler = (s, e) => this.HandleToastClick();
        this.Click += clickHandler;
        accentStrip.Click += clickHandler;
        contentPanel.Click += clickHandler;
        labelTitle.Click += clickHandler;
        labelDetail.Click += clickHandler;

        this.AutoCloseTimer = new System.Windows.Forms.Timer
        {
            Interval = 6000
        };
        this.AutoCloseTimer.Tick += (s, e) =>
        {
            this.AutoCloseTimer.Stop();
            this.Close();
        };
        this.AutoCloseTimer.Start();

        this.FormClosed += (s, e) =>
        {
            this.AutoCloseTimer.Stop();
            this.AutoCloseTimer.Dispose();
        };
    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method raises Clicked and closes the toast when clicked
    private void HandleToastClick()
    {

        this.AutoCloseTimer.Stop();
        this.Clicked?.Invoke(this, EventArgs.Empty);
        this.Close();

    }

    #endregion
}
//------------------------------EOF------------------------------\\

