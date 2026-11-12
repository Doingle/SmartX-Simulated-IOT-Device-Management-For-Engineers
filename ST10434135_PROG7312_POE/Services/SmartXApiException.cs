namespace SmartX.Interface.Services;

/// <summary>
/// exception thrown when API operations return error responses
/// </summary>
public class SmartXApiException : Exception
{
    #region Properties

    public int StatusCode { get; }
    public string? Field { get; }

    #endregion

    #region Constructors

    // initialises a new SmartXApiException with message, status code and optional field name
    public SmartXApiException(string message, int statusCode = 500, string? field = null)
        : base(message)
    {
        this.StatusCode = statusCode;
        this.Field = field;
    }

    #endregion
}
//------------------------------EOF------------------------------\\