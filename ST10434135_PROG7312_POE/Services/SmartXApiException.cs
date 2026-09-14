namespace SmartX.Interface.Services;

/// <summary>
/// exception thrown when API operations return error responses
/// </summary>
public class SmartXApiException : Exception
{
    #region Properties

    public int StatusCode { get; }

    #endregion

    #region Constructors

    // initialises a new SmartXApiException with message and status code
    public SmartXApiException(string message, int statusCode = 500)
        : base(message)
    {
        this.StatusCode = statusCode;
    }

    #endregion
}
//------------------------------EOF------------------------------\\