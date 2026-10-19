namespace SmartX.Interface.Views;

/// <summary>
/// keeps list view columns sized to the control so text is not clipped at any window size
/// </summary>
public static class ListViewLayout
{
    #region Methods

    //------------------------------
    // this method gives every column a share of the width using weights so the columns always fill the list
    public static void FitColumns(ListView list, int[] minimumWidths, double[] weights)
    {

        // this if statement ignores calls before the list has columns or a usable size
        if (list.Columns.Count == 0 || list.ClientSize.Width <= 0 || minimumWidths.Length != list.Columns.Count || weights.Length != list.Columns.Count)
        {
            return;
        }

        int available = list.ClientSize.Width - 4;
        int minimumTotal = 0;
        double weightTotal = 0;
        for (int i = 0; i < minimumWidths.Length; i++)
        {
            minimumTotal += minimumWidths[i];
            weightTotal += weights[i];
        }

        // this spare width is shared out by weight once every column has its minimum
        int spare = Math.Max(0, available - minimumTotal);
        for (int i = 0; i < list.Columns.Count; i++)
        {
            int extra = weightTotal > 0 ? (int)(spare * (weights[i] / weightTotal)) : 0;
            list.Columns[i].Width = minimumWidths[i] + extra;
        }

    }

    //------------------------------
    // this method keeps a list's columns fitted whenever the list is resized
    public static void AttachAutoFit(ListView list, int[] minimumWidths, double[] weights)
    {

        list.Resize += (sender, e) => FitColumns(list, minimumWidths, weights);
        FitColumns(list, minimumWidths, weights);

    }

    #endregion
}
//------------------------------EOF------------------------------\\
