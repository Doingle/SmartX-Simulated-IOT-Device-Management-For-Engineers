namespace SmartX.Api.Configuration;

/// <summary>
/// configuration options for attachment storage and AES encryption
/// </summary>
public class AttachmentOptions
{
    #region Properties

    public string EncryptionKey { get; set; } = string.Empty;

    #endregion

}