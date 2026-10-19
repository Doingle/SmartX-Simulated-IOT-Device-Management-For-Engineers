namespace SmartX.Interface.Views;

using System.Text;
using SmartX.Interface.Contracts;
using SmartX.Interface.Theme;
using Color = System.Drawing.Color;
using Label = System.Windows.Forms.Label;

/// <summary>
/// user control displaying suggested actions and automated insights
/// </summary>
public class SuggestedActionsControl : UserControl
{
    #region Fields

    // section headers on the light background
    private static readonly Color SectionText = Color.FromArgb(51, 65, 85);

    // captions and reasons on white
    private static readonly Color BodyText = Color.FromArgb(71, 85, 105);

    // disconnected and high alert row colour
    private static readonly Color RowOffline = Color.FromArgb(254, 226, 226);

    // out of range and medium alert row colour
    private static readonly Color RowAnomaly = Color.FromArgb(254, 243, 199);

    private readonly TableLayoutPanel TableLayout;
    private readonly Label LabelSuggestionsTitle;
    private readonly FlowLayoutPanel SuggestionList;
    private readonly Label LabelInsightsTitle;
    private readonly ListView ListInsights;
    private readonly ToolTip RowToolTip;
    private string LastSignature = string.Empty;

    #endregion

    #region Events

    public event EventHandler<SuggestionDto>? SuggestionChosen;
    public event EventHandler<string>? DeviceRequested;

    #endregion

    #region Constructors

    // initialises a new SuggestedActionsControl instance
    public SuggestedActionsControl()
    {

        this.RowToolTip = new ToolTip();

        this.TableLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.LightBackground,
            ColumnCount = 1,
            RowCount = 4
        };
        this.TableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));

        this.LabelSuggestionsTitle = new Label
        {
            Text = "SUGGESTED ACTIONS",
            Font = Theme.BodyStrong,
            ForeColor = SectionText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };

        this.SuggestionList = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Theme.LightBackground,
            Padding = new Padding(0)
        };
        this.SuggestionList.Resize += (s, e) => this.FitSuggestionRows();

        this.LabelInsightsTitle = new Label
        {
            Text = "AUTOMATED INSIGHTS",
            Font = Theme.BodyStrong,
            ForeColor = SectionText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };

        this.ListInsights = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            ShowItemToolTips = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable
        };
        this.ListInsights.Columns.Add("Severity", 72);
        this.ListInsights.Columns.Add("Device issue", 150);
        this.ListInsights.Columns.Add("Detail", 150);
        ListViewLayout.AttachAutoFit(this.ListInsights, new int[] { 72, 150, 150 }, new double[] { 0, 2, 3 });
        this.ListInsights.DoubleClick += this.ListInsights_DoubleClick;

        this.TableLayout.Controls.Add(this.LabelSuggestionsTitle, 0, 0);
        this.TableLayout.Controls.Add(this.SuggestionList, 0, 1);
        this.TableLayout.Controls.Add(this.LabelInsightsTitle, 0, 2);
        this.TableLayout.Controls.Add(this.ListInsights, 0, 3);

        this.Controls.Add(this.TableLayout);

        this.Disposed += (s, e) =>
        {
            this.RowToolTip.Dispose();
        };

    }

    #endregion

    #region Methods

    //------------------------------
    // this method renders suggested actions and automated insights unless the signature is unchanged
    public void Render(InsightsResponseDto response)
    {

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < response.SuggestedActions.Count; i++)
        {
            SuggestionDto s = response.SuggestedActions[i];
            sb.Append(s.Title).Append('|').Append(s.Confidence).Append('|');
        }

        sb.Append("---");
        for (int i = 0; i < response.AutomatedInsights.Count; i++)
        {
            InsightDto ins = response.AutomatedInsights[i];
            sb.Append(ins.Severity).Append('|').Append(ins.Title).Append('|').Append(ins.Detail).Append('|');
        }

        string signature = sb.ToString();

        // this if statement avoids rebuilding the cards on every poll which would flicker and steal clicks
        if (string.Equals(signature, this.LastSignature, StringComparison.Ordinal))
        {
            return;
        }

        this.LastSignature = signature;

        this.LabelSuggestionsTitle.Text = $"SUGGESTED ACTIONS  ({response.SuggestedActions.Count})";
        this.LabelInsightsTitle.Text = $"AUTOMATED INSIGHTS  ({response.AutomatedInsights.Count})";

        this.SuggestionList.SuspendLayout();
        this.ListInsights.SuspendLayout();
        try
        {
            this.SuggestionList.Controls.Clear();
            if (response.SuggestedActions.Count == 0)
            {
                this.SuggestionList.Controls.Add(this.CreateEmptySuggestionsRow());
            }
            else
            {
                for (int i = 0; i < response.SuggestedActions.Count; i++)
                {
                    SuggestionDto suggestion = response.SuggestedActions[i];
                    Panel row = this.CreateSuggestionRow(suggestion);
                    this.SuggestionList.Controls.Add(row);
                }
            }

            this.FitSuggestionRows();

            this.ListInsights.Items.Clear();
            if (response.AutomatedInsights.Count == 0)
            {
                ListViewItem emptyItem = new ListViewItem(new string[] { "-", "No problem devices right now", string.Empty });
                emptyItem.ForeColor = Theme.TextMuted;
                this.ListInsights.Items.Add(emptyItem);
            }
            else
            {
                for (int i = 0; i < response.AutomatedInsights.Count; i++)
                {
                    InsightDto insight = response.AutomatedInsights[i];
                    string severityUpper = insight.Severity.ToUpperInvariant();
                    ListViewItem item = new ListViewItem(new string[] { severityUpper, insight.Title, insight.Detail });
                    item.Tag = insight;
                    item.UseItemStyleForSubItems = true;
                    item.ToolTipText = insight.Detail;

                    if (string.Equals(insight.Severity, "High", StringComparison.OrdinalIgnoreCase))
                    {
                        item.BackColor = RowOffline;
                    }
                    else if (string.Equals(insight.Severity, "Medium", StringComparison.OrdinalIgnoreCase))
                    {
                        item.BackColor = RowAnomaly;
                    }

                    this.ListInsights.Items.Add(item);
                }
            }
        }
        finally
        {
            this.ListInsights.ResumeLayout();
            this.SuggestionList.ResumeLayout();
        }

    }

    #endregion

    #region Event Handlers

    //------------------------------
    // this event handler raises DeviceRequested when an automated insight row is double clicked
    private void ListInsights_DoubleClick(object? sender, EventArgs e)
    {

        // this if statement reads the MAC from the selected row and notifies the parent
        if (this.ListInsights.SelectedItems.Count > 0 && this.ListInsights.SelectedItems[0].Tag is InsightDto insight)
        {
            if (!string.IsNullOrWhiteSpace(insight.MacAddress))
            {
                this.DeviceRequested?.Invoke(this, insight.MacAddress);
            }
        }

    }

    #endregion

    #region Helpers

    //------------------------------
    // this method stretches every suggestion row to the list width so text and buttons are never clipped
    private void FitSuggestionRows()
    {

        int width = this.SuggestionList.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2;
        // this if statement skips the resize before the list has been laid out
        if (width <= 0)
        {
            return;
        }

        for (int i = 0; i < this.SuggestionList.Controls.Count; i++)
        {
            this.SuggestionList.Controls[i].Width = width;
        }

    }

    //------------------------------
    // this helper method builds a single suggestion row panel
    // returns the constructed Panel
    private Panel CreateSuggestionRow(SuggestionDto suggestion)
    {

        Panel row = new Panel
        {
            Height = 58,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, Theme.SpacingXs),
            Padding = new Padding(Theme.SpacingSm, Theme.SpacingXs, Theme.SpacingSm, Theme.SpacingXs),
            BorderStyle = BorderStyle.FixedSingle
        };

        TableLayoutPanel table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76F));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108F));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        string badgeText;
        Color badgeBack;
        if (string.Equals(suggestion.Kind, "Command", StringComparison.OrdinalIgnoreCase))
        {
            badgeText = "COMMAND";
            badgeBack = Theme.Accent;
        }
        else if (string.Equals(suggestion.Kind, "Inspect", StringComparison.OrdinalIgnoreCase))
        {
            badgeText = "INSPECT";
            badgeBack = Theme.Warning;
        }
        else
        {
            badgeText = "SEARCH";
            badgeBack = Theme.TextMuted;
        }

        Label badgeLabel = new Label
        {
            Text = badgeText,
            BackColor = badgeBack,
            ForeColor = Color.White,
            Font = Theme.BodyStrong,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 8, Theme.SpacingSm, 8)
        };

        Label titleLabel = new Label
        {
            Text = suggestion.Title,
            Font = Theme.BodyStrong,
            ForeColor = Color.FromArgb(15, 23, 42),
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        Label detailLabel = new Label
        {
            Text = $"{suggestion.Confidence:P0} confidence",
            Font = Theme.Caption,
            ForeColor = BodyText,
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.RowToolTip.SetToolTip(titleLabel, suggestion.Title);
        this.RowToolTip.SetToolTip(detailLabel, $"{suggestion.Confidence:P0} confidence");

        string buttonText = "Apply";
        if (string.Equals(suggestion.Kind, "Inspect", StringComparison.OrdinalIgnoreCase))
        {
            buttonText = "Show device";
        }
        else if (string.Equals(suggestion.Kind, "Search", StringComparison.OrdinalIgnoreCase))
        {
            buttonText = "Search";
        }

        Button actionButton = new Button
        {
            Text = buttonText,
            Font = Theme.BodyStrong,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Accent,
            ForeColor = Theme.TextPrimary,
            Cursor = Cursors.Hand,
            Dock = DockStyle.Fill,
            Margin = new Padding(Theme.SpacingSm, 8, 0, 8)
        };
        actionButton.FlatAppearance.BorderSize = 0;
        actionButton.Click += (s, e) => this.SuggestionChosen?.Invoke(this, suggestion);

        table.Controls.Add(badgeLabel, 0, 0);
        table.SetRowSpan(badgeLabel, 2);

        table.Controls.Add(titleLabel, 1, 0);
        table.Controls.Add(detailLabel, 1, 1);

        table.Controls.Add(actionButton, 2, 0);
        table.SetRowSpan(actionButton, 2);

        row.Controls.Add(table);
        return row;

    }

    //------------------------------
    // this helper method builds the empty placeholder row for suggestions
    // returns the constructed Panel
    private Panel CreateEmptySuggestionsRow()
    {

        Panel row = new Panel
        {
            Height = 58,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, Theme.SpacingXs),
            Padding = new Padding(Theme.SpacingSm, Theme.SpacingXs, Theme.SpacingSm, Theme.SpacingXs),
            BorderStyle = BorderStyle.FixedSingle
        };

        Label emptyLabel = new Label
        {
            Text = "No suggestions right now. They appear when an alert or a familiar search pattern shows up.",
            Font = Theme.Caption,
            ForeColor = BodyText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        row.Controls.Add(emptyLabel);
        return row;

    }

    #endregion
}
//------------------------------EOF------------------------------\\