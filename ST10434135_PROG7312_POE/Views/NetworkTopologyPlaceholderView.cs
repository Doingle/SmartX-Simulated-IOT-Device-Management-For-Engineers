namespace SmartX.Interface.Views;

using SmartX.Interface.Theme;

/// <summary>
/// placeholder view for pillar 3 network topology and mesh routing
/// </summary>
public class NetworkTopologyPlaceholderView : UserControl
{
    #region Constructors

    // initialises a new placeholder view with centred title and informative text
    public NetworkTopologyPlaceholderView()
    {

        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.Dock = DockStyle.Fill;
        this.BackColor = Theme.LightBackground;

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60F));

        FlowLayoutPanel content = new FlowLayoutPanel
        {
            Anchor = AnchorStyles.None,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };

        Label title = new Label
        {
            Text = "Network Topology/ Mesh Routing",
            Font = Theme.Heading2,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, Theme.SpacingSm)
        };

        Label subtitle = new Label
        {
            Text = "This feature is for P3 of the POE/ ui is unblocked for now",
            Font = Theme.Body,
            ForeColor = Theme.TextMuted,
            AutoSize = true
        };

        content.Controls.Add(title);
        content.Controls.Add(subtitle);

        layout.Controls.Add(content, 0, 1);
        this.Controls.Add(layout);

    }

    #endregion
}
//------------------------------EOF------------------------------\\
