namespace SmartX.Interface.Views;

/// <summary>
/// lets a cached view start and stop its background work when the shell shows or hides it
/// </summary>
public interface IActivatableView
{
    //------------------------------
    // this method is called after the view is placed in the content host
    void OnActivated();

    //------------------------------
    // this method is called before the view is removed from the content host
    void OnDeactivated();
}
//------------------------------EOF------------------------------\\
