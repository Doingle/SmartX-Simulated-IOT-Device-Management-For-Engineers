namespace SmartX.Interface.Views;

using System.Drawing;
using System.Windows.Forms;
using SmartX.Interface.Contracts;
using SmartX.Interface.Forms;
using Theme = SmartX.Interface.Theme.Theme;

/// <summary>
/// manages a bounded stack of non-activating toast windows anchored to the main form
/// </summary>
public class ToastNotifier
{
    #region Fields

    private const int MaxVisibleToasts = 3;
    private const int ToastGapPx = 8;
    private const int ToastMarginPx = 12;
    private static readonly TimeSpan ThrottleWindow = TimeSpan.FromSeconds(10);

    private readonly Form Owner;
    private readonly List<ToastForm> OpenToasts = new List<ToastForm>();
    private readonly Dictionary<string, DateTime> LastShownUtc = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    private int LastIsolatedCount;

    #endregion

    public event EventHandler<string>? DeviceRequested;

    #region Constructors

    // initialises a new toast notifier anchored to the given owner form
    public ToastNotifier(Form owner)
    {
        this.Owner = owner;
        this.Owner.Move += (s, e) => this.Restack();
        this.Owner.Resize += (s, e) => this.Restack();
    }

    #endregion

    #region Methods

    //------------------------------
    // this method shows a toast for a raised alert or a cleared disconnect alert
    public void ShowAlert(LiveAlertDto alert)
    {

        if (!alert.IsRaised && !string.Equals(alert.Kind, "Disconnected", StringComparison.OrdinalIgnoreCase))
        {
            // cleared anomalies are frequent and would be noise
            return;
        }

        string throttleKey = $"{alert.MacAddress}|{alert.Kind}|{alert.IsRaised}";
        DateTime now = DateTime.UtcNow;
        if (this.LastShownUtc.TryGetValue(throttleKey, out DateTime previous) && (now - previous) < ThrottleWindow)
        {
            return;
        }
        this.LastShownUtc[throttleKey] = now;

        string title;
        string detail;
        Color accent;

        if (!alert.IsRaised)
        {
            title = $"{alert.DisplayName} back to normal";
            detail = "device reconnected";
            accent = Theme.Success;
        }
        else if (string.Equals(alert.Kind, "Disconnected", StringComparison.OrdinalIgnoreCase))
        {
            title = $"{alert.DisplayName} disconnected";
            detail = string.IsNullOrWhiteSpace(alert.Reason) ? "no reading received" : alert.Reason;
            accent = Theme.Danger;
        }
        else
        {
            title = $"{alert.DisplayName} out of range";
            detail = string.IsNullOrWhiteSpace(alert.Reason) ? "anomaly detected" : alert.Reason;
            accent = Theme.Warning;
        }

        this.EnqueueToast(title, detail, accent, alert.MacAddress);

    }

    //------------------------------
    // this method shows a toast when a mesh outage isolates more devices from the gateway
    public void ShowMeshChange(TopologyChangedDto change)
    {

        if (change.IsolatedCount > this.LastIsolatedCount)
        {
            string names = change.DownNames.Count > 0
                ? string.Join(", ", change.DownNames)
                : "mesh path interrupted";
            this.EnqueueToast(
                $"{change.IsolatedCount} devices cut off from the gateway",
                "down: " + names,
                Theme.Warning,
                null);
        }

        this.LastIsolatedCount = change.IsolatedCount;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method creates, tracks and positions a new toast window
    private void EnqueueToast(string title, string detail, Color accent, string? macAddress)
    {

        if (this.Owner.IsDisposed)
        {
            return;
        }

        while (this.OpenToasts.Count >= MaxVisibleToasts)
        {
            ToastForm oldest = this.OpenToasts[0];
            this.OpenToasts.RemoveAt(0);
            oldest.Close();
        }

        ToastForm toast = new ToastForm(title, detail, accent, macAddress);
        toast.Clicked += (s, e) =>
        {
            if (!string.IsNullOrEmpty(toast.MacAddress))
            {
                this.DeviceRequested?.Invoke(this, toast.MacAddress);
            }
        };
        toast.FormClosed += (s, e) =>
        {
            this.OpenToasts.Remove(toast);
            this.Restack();
        };

        this.OpenToasts.Add(toast);
        this.Restack();
        toast.Show(this.Owner);

    }

    //------------------------------
    // this helper method stacks all open toasts upwards from the bottom right of the owner client area
    private void Restack()
    {

        if (this.Owner.IsDisposed || this.OpenToasts.Count == 0)
        {
            return;
        }

        Point bottomRight = this.Owner.PointToScreen(new Point(this.Owner.ClientSize.Width, this.Owner.ClientSize.Height));
        int currentBottom = bottomRight.Y - ToastMarginPx;

        for (int i = this.OpenToasts.Count - 1; i >= 0; i--)
        {
            ToastForm toast = this.OpenToasts[i];
            if (toast.IsDisposed)
            {
                continue;
            }

            int x = bottomRight.X - ToastMarginPx - toast.Width;
            int y = currentBottom - toast.Height;
            toast.Location = new Point(x, y);
            currentBottom = y - ToastGapPx;
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\

