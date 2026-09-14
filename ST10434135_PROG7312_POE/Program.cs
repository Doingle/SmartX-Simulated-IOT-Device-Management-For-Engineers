namespace SmartX.Interface;

using SmartX.Interface.Forms;

/// <summary>
/// application entry point for SmartX WinForms user interface
/// </summary>
public static class Program
{
    #region Methods

    //------------------------------
    // main entry point for the Smart-X WinForms application
    [STAThread]
    public static void Main()
    {

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());

    }

    #endregion
}
//------------------------------EOF------------------------------\\