namespace SmartX.Interface.Views;

using System.Text;
using SmartX.Interface.Contracts;
using SmartX.Interface.Theme;
using Color = System.Drawing.Color;
using Font = System.Drawing.Font;
using Label = System.Windows.Forms.Label;

/// <summary>
/// user control displaying suggested actions and automated insights
/// </summary>
public class SuggestedActionsControl : UserControl
{
    #region Fields

    private readonly TableLayoutPanel TableLayout;
    private readonly Label LabelSuggestionsTitle;
    private readonly FlowLayoutPanel FlowSuggestions;
    private readonly Label LabelEmptySuggestions;
    private readonly Label LabelInsightsTitle;
    private readonly ListView ListInsights;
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

        this.TableLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        this.TableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 60F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));

        this.LabelSuggestionsTitle = new Label
        {
            Text = "Suggested Actions",
            Font = Theme.Heading3,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.FlowSuggestions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 0, 4, 0)
        };
        this.FlowSuggestions.SizeChanged += (s, e) => this.AdjustCardWidths();

        this.LabelEmptySuggestions = new Label
        {
            Text = "No suggestions right now. They appear when an alert or a familiar search pattern shows up.",
            Font = Theme.Caption,
            ForeColor = Color.FromArgb(71, 85, 105),
            AutoSize = false,
            Dock = DockStyle.Top,
            Height = 40,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.LabelInsightsTitle = new Label
        {
            Text = "Automated Insights",
            Font = Theme.BodyStrong,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.ListInsights = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            MultiSelect = false
        };
        this.ListInsights.Columns.Add("Severity", 70);
        this.ListInsights.Columns.Add("Device issue", 220);
        this.ListInsights.Columns.Add("Detail", 260);
        this.ListInsights.DoubleClick += this.ListInsights_DoubleClick;

        this.TableLayout.Controls.Add(this.LabelSuggestionsTitle, 0, 0);
        this.TableLayout.Controls.Add(this.FlowSuggestions, 0, 1);
        this.TableLayout.Controls.Add(this.LabelInsightsTitle, 0, 2);
        this.TableLayout.Controls.Add(this.ListInsights, 0, 3);

        this.Controls.Add(this.TableLayout);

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

        this.SuspendLayout();
        this.FlowSuggestions.SuspendLayout();
        this.ListInsights.SuspendLayout();
        try
        {
            this.FlowSuggestions.Controls.Clear();
            if (response.SuggestedActions.Count == 0)
            {
                this.LabelEmptySuggestions.Width = Math.Max(150, this.FlowSuggestions.ClientSize.Width - 6);
                this.FlowSuggestions.Controls.Add(this.LabelEmptySuggestions);
            }
            else
            {
                int cardWidth = Math.Max(150, this.FlowSuggestions.ClientSize.Width - 6);
                for (int i = 0; i < response.SuggestedActions.Count; i++)
                {
                    SuggestionDto suggestion = response.SuggestedActions[i];
                    Panel card = this.CreateSuggestionCard(suggestion, cardWidth);
                    this.FlowSuggestions.Controls.Add(card);
                }
            }

            this.ListInsights.Items.Clear();
            for (int i = 0; i < response.AutomatedInsights.Count; i++)
            {
                InsightDto insight = response.AutomatedInsights[i];
                ListViewItem item = new ListViewItem(insight.Severity);
                item.SubItems.Add(insight.Title);
                item.SubItems.Add(insight.Detail);
                item.Tag = insight;

                if (string.Equals(insight.Severity, "High", StringComparison.OrdinalIgnoreCase))
                {
                    item.BackColor = Color.FromArgb(254, 226, 226);
                }
                else if (string.Equals(insight.Severity, "Medium", StringComparison.OrdinalIgnoreCase))
                {
                    item.BackColor = Color.FromArgb(254, 243, 199);
                }

                this.ListInsights.Items.Add(item);
            }
        }
        finally
        {
            this.ListInsights.ResumeLayout();
            this.FlowSuggestions.ResumeLayout();
            this.ResumeLayout();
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
    // this helper method adjusts the width of suggestion cards to match the scroll panel
    private void AdjustCardWidths()
    {

        int targetWidth = Math.Max(150, this.FlowSuggestions.ClientSize.Width - 6);
        for (int i = 0; i < this.FlowSuggestions.Controls.Count; i++)
        {
            this.FlowSuggestions.Controls[i].Width = targetWidth;
        }

    }

    //------------------------------
    // this helper method builds a single suggestion card panel
    // returns the constructed Panel
    private Panel CreateSuggestionCard(SuggestionDto suggestion, int cardWidth)
    {

        Panel card = new Panel
        {
            Width = cardWidth,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 0, 0, 6),
            Padding = new Padding(6),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new System.Drawing.Size(150, 70)
        };

        Label titleLabel = new Label
        {
            Text = suggestion.Title,
            Font = Theme.BodyStrong,
            ForeColor = Color.FromArgb(15, 23, 42),
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 2)
        };

        Label reasonLabel = new Label
        {
            Text = suggestion.Reason,
            Font = Theme.Caption,
            ForeColor = Color.FromArgb(71, 85, 105),
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 4)
        };

        Panel bottomPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 28
        };

        Label confidenceLabel = new Label
        {
            Text = $"{suggestion.Confidence:P0} of the time",
            Font = Theme.Caption,
            ForeColor = Color.FromArgb(71, 85, 105),
            Dock = DockStyle.Left,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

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
            Font = Theme.Caption,
            BackColor = Theme.Accent,
            ForeColor = Theme.TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Dock = DockStyle.Right,
            Width = 90,
            Height = 26,
            Cursor = Cursors.Hand
        };
        actionButton.FlatAppearance.BorderSize = 0;
        actionButton.Click += (s, e) => this.SuggestionChosen?.Invoke(this, suggestion);

        bottomPanel.Controls.Add(actionButton);
        bottomPanel.Controls.Add(confidenceLabel);

        card.Controls.Add(bottomPanel);
        card.Controls.Add(reasonLabel);
        card.Controls.Add(titleLabel);

        return card;

    }

    #endregion
}
//------------------------------EOF------------------------------\\