namespace SmartX.Api.Endpoints;

using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartX.Api.Configuration;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;

/// <summary>
/// provides extension methods for mapping attachment upload download and retrieval HTTP endpoints
/// </summary>
public static class AttachmentEndpoints
{
    #region Fields

    // sets the allowed attachment extensions
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".log", ".json", ".yaml", ".yml", ".cfg", ".ini", ".png", ".jpg", ".jpeg", ".pdf"
    };

    // set max file size 10mb 
    private const long MaxFileSizeBytes = 10 * 1024 * 1024;

    #endregion

    #region Methods

    //------------------------------
    // this method maps attachment HTTP endpoint routes to the web application, returns modified route for chaining
    public static IEndpointRouteBuilder MapAttachmentEndpoints(this IEndpointRouteBuilder app)
    {

        RouteGroupBuilder group = app.MapGroup("/api/sensors/{sensorId:guid}/attachments");

        // this groups the attachment endpoints under common route
        group.MapGet("/", async (Guid sensorId, SmartXDbContext dbContext, CancellationToken ct) =>
        {
            List<AttachmentEntity> entities = await dbContext.Attachments
                .AsNoTracking()
                .Where(a => a.SensorId == sensorId)
                .ToListAsync(ct);

            List<AttachmentDto> dtos = new List<AttachmentDto>();
            for (int i = 0; i < entities.Count; i++)
            {
                AttachmentEntity entity = entities[i];
                dtos.Add(new AttachmentDto
                {
                    Id = entity.Id,
                    SensorId = entity.SensorId,
                    OriginalFileName = entity.OriginalFileName,
                    ContentType = entity.ContentType,
                    SizeBytes = entity.SizeBytes,
                    UploadedUtc = entity.UploadedUtc
                });
            }

            return Results.Ok(dtos);
        });

        // this endpoint retrieves the content of a specific attachment and will decrypt it if needed
        group.MapGet("/{attachmentId:int}/content", async (Guid sensorId, int attachmentId, SmartXDbContext dbContext, IOptions<AttachmentOptions> options, CancellationToken ct) =>
        {
            AttachmentEntity? entity = await dbContext.Attachments
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == attachmentId && a.SensorId == sensorId, ct);

            if (entity == null || !File.Exists(entity.StoredPath))
            {
                return Results.NotFound(new { error = "attachment record or file not found" });
            }

            if (!entity.IsEncrypted)
            {
                FileStream rawStream = File.OpenRead(entity.StoredPath);
                return Results.File(rawStream, entity.ContentType, entity.OriginalFileName);
            }

            byte[] key = Convert.FromBase64String(options.Value.EncryptionKey);
            FileStream fileStream = File.OpenRead(entity.StoredPath);

            byte[] iv = new byte[16];
            int readIvBytes = await fileStream.ReadAsync(iv, 0, 16, ct);
            if (readIvBytes < 16)
            {
                fileStream.Dispose();
                return Results.BadRequest(new { error = "corrupted encrypted file header" });
            }

            Aes aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            // returns as a cryptostream, decrypts file as read
            CryptoStream cryptoStream = new CryptoStream(fileStream, aes.CreateDecryptor(), CryptoStreamMode.Read);
            return Results.File(cryptoStream, entity.ContentType, entity.OriginalFileName);
        });

        // this endpoint handles uploading of new attachments it encrpts them and saves locally, adding a db record
        group.MapPost("/", async (Guid sensorId, HttpRequest request, SmartXDbContext dbContext, IWebHostEnvironment env, IOptions<AttachmentOptions> options, CancellationToken ct) =>
        {
            string? tempPath = null;
            try
            {
                if (!request.HasFormContentType || request.Form.Files.Count == 0)
                {
                    return Results.BadRequest(new { error = "no file provided in multipart upload" });
                }

                SensorEntity? sensor = await dbContext.Sensors.FirstOrDefaultAsync(s => s.Id == sensorId, ct);
                if (sensor == null)
                {
                    return Results.NotFound(new { error = "sensor not found" });
                }

                IFormFile file = request.Form.Files[0];
                if (file.Length > MaxFileSizeBytes)
                {
                    return Results.BadRequest(new { error = "file size exceeds 10 MB limit" });
                }

                string extension = Path.GetExtension(file.FileName);
                if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
                {
                    return Results.BadRequest(new { error = "file extension not permitted" });
                }

                string uploadsDir = Path.Combine(env.ContentRootPath, "uploads", sensorId.ToString());
                if (!Directory.Exists(uploadsDir))
                {
                    Directory.CreateDirectory(uploadsDir);
                }

                string storedFileName = $"{Guid.NewGuid()}_{file.FileName}";
                string finalPath = Path.Combine(uploadsDir, storedFileName);
                tempPath = Path.Combine(uploadsDir, $"{Guid.NewGuid()}.tmp");
                string detectedContentType = ResolveContentType(file.FileName);

                byte[] key = Convert.FromBase64String(options.Value.EncryptionKey);

                // encrypts the file and writes to a temporary file, prefixes the iv to start of file
                using (Aes aes = Aes.Create())
                {
                    aes.Key = key;
                    aes.GenerateIV();
                    byte[] iv = aes.IV;

                    using (FileStream fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await fileStream.WriteAsync(iv, 0, iv.Length, ct);

                        using (CryptoStream cryptoStream = new CryptoStream(fileStream, aes.CreateEncryptor(), CryptoStreamMode.Write))
                        {
                            using (Stream inputStream = file.OpenReadStream())
                            {
                                await inputStream.CopyToAsync(cryptoStream, ct);
                            }
                            await cryptoStream.FlushFinalBlockAsync(ct);
                        }
                    }
                }

                AttachmentEntity entity = new AttachmentEntity
                {
                    SensorId = sensorId,
                    StoredPath = finalPath,
                    OriginalFileName = file.FileName,
                    ContentType = detectedContentType,
                    SizeBytes = file.Length,
                    UploadedUtc = DateTime.UtcNow,
                    IsEncrypted = true
                };

                dbContext.Attachments.Add(entity);
                await dbContext.SaveChangesAsync(ct);

                File.Move(tempPath, finalPath, overwrite: true);
                tempPath = null;

                AttachmentDto dto = new AttachmentDto
                {
                    Id = entity.Id,
                    SensorId = entity.SensorId,
                    OriginalFileName = entity.OriginalFileName,
                    ContentType = entity.ContentType,
                    SizeBytes = entity.SizeBytes,
                    UploadedUtc = entity.UploadedUtc
                };

                return Results.Created($"/api/sensors/{sensorId}/attachments/{entity.Id}", dto);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AttachmentEndpoints] Error uploading attachment: {ex}");
                return Results.Problem(detail: "the attachment could not be saved", statusCode: 500);
            }
            finally
            {
                if (tempPath != null && File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch
                    {
                    }
                }
            }
        });

        return app;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method maps file extensions to std file types
    private static string ResolveContentType(string fileName)
    {

        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        switch (ext)
        {
            case ".txt":
            case ".log":
            case ".cfg":
            case ".ini":
                return "text/plain";

            case ".json":
                return "application/json";

            case ".yaml":
            case ".yml":
                return "application/yaml";

            case ".png":
                return "image/png";

            case ".jpg":
            case ".jpeg":
                return "image/jpeg";

            case ".pdf":
                return "application/pdf";

            default:
                return "application/octet-stream";
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\