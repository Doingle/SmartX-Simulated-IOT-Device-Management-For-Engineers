namespace SmartX.Core.Validation;

using SmartX.Core.Devices;

/// <summary>
/// provides recursive validation and path construction helpers for location nodes
/// </summary>
public static class LocationValidator
{
    #region Methods

    //------------------------------
    // this method recursively validates that a location node safely terminates at a root node
    // returns true when the hierarchy chain terminates at a valid root node
    public static bool IsValidChainToRoot(LocationNode? node, int depthGuard = 20)
    {

        if (node == null || depthGuard <= 0)
        {
            return false;
        }

        if (node.Parent == null)
        {
            return true;
        }

        return IsValidChainToRoot(node.Parent, depthGuard - 1);

    }

    //------------------------------
    // this method recursively builds a forward slash delimited location path string
    // returns the full location path string from root to leaf node
    public static string BuildPath(LocationNode? node)
    {

        if (node == null)
        {
            return string.Empty;
        }

        if (node.Parent == null)
        {
            return node.Name;
        }

        string parentPath = BuildPath(node.Parent);
        return string.IsNullOrEmpty(parentPath) ? node.Name : $"{parentPath} / {node.Name}";

    }

    //------------------------------
    // this method recursively calculates the total count of nodes within a subtree
    // returns the total number of nodes in the subtree
    public static int CountNodes(LocationNode? node)
    {

        if (node == null)
        {
            return 0;
        }

        int total = 1;
        if (node.Children != null && node.Children.Count > 0)
        {
            for (int i = 0; i < node.Children.Count; i++)
            {
                total += CountNodes(node.Children[i]);
            }
        }
        return total;

    }

    #endregion
}
//------------------------------EOF------------------------------\\