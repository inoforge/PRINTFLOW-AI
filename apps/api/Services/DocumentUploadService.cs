using System.IO.Compression;
using System.Security.Cryptography;
using PrintFlow.Api.Data;
using PrintFlow.Api.Models;

namespace PrintFlow.Api.Services;

public sealed class DocumentUploadService(
    PrintFlowDbContext database,
    IWebHostEnvironment environment,
    IConfiguration configuration)
{
    private const long MaximumFileSize = 25 * 1024 * 1024;
    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".docx", ".jpg", ".jpeg", ".png" };

    public async Task<UploadedDocument> SaveAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > MaximumFileSize)
        {
            throw new InvalidDataException("File must be between 1 byte and 25 MB.");
        }

        var extension = Path.GetExtension(file.FileName);
        if (!SupportedExtensions.Contains(extension))
        {
            throw new InvalidDataException("Supported formats are PDF, DOCX, JPG, JPEG, and PNG.");
        }

        await using var input = file.OpenReadStream();
        using var buffer = new MemoryStream(checked((int)file.Length));
        await input.CopyToAsync(buffer, cancellationToken);
        var content = buffer.ToArray();
        var canonicalType = ValidateSignature(extension, content);

        var id = Guid.NewGuid();
        var storageKey = $"{id:N}{extension.ToLowerInvariant()}";
        var configuredRoot = configuration["FileStorage:RootPath"] ?? "App_Data/uploads";
        var storageRoot = Path.GetFullPath(Path.IsPathRooted(configuredRoot)
            ? configuredRoot
            : Path.Combine(environment.ContentRootPath, configuredRoot));
        Directory.CreateDirectory(storageRoot);
        var destination = Path.Combine(storageRoot, storageKey);

        await using (var output = new FileStream(
            destination,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            FileOptions.Asynchronous | FileOptions.WriteThrough))
        {
            await output.WriteAsync(content, cancellationToken);
        }

        try
        {
            var document = new UploadedDocument
            {
                Id = id,
                OriginalFileName = CleanFileName(file.FileName),
                ContentType = canonicalType,
                StorageKey = storageKey,
                Sha256 = Convert.ToHexString(SHA256.HashData(content)),
                SizeBytes = content.LongLength
            };
            database.UploadedDocuments.Add(document);
            await database.SaveChangesAsync(cancellationToken);
            return document;
        }
        catch
        {
            File.Delete(destination);
            throw;
        }
    }

    public static string ValidateSignature(string extension, byte[] content)
    {
        if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            if (content.Length < 5 || !content.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
            {
                throw new InvalidDataException("The file content is not a valid PDF signature.");
            }

            return "application/pdf";
        }

        if (extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
            if (content.Length < signature.Length || !content.AsSpan(0, signature.Length).SequenceEqual(signature))
            {
                throw new InvalidDataException("The file content is not a valid PNG signature.");
            }

            return "image/png";
        }

        if (extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
        {
            if (content.Length < 3 || content[0] != 0xff || content[1] != 0xd8 || content[2] != 0xff)
            {
                throw new InvalidDataException("The file content is not a valid JPEG signature.");
            }

            return "image/jpeg";
        }

        if (extension.Equals(".docx", StringComparison.OrdinalIgnoreCase))
        {
            if (content.Length < 4 || content[0] != 0x50 || content[1] != 0x4b)
            {
                throw new InvalidDataException("The file content is not a valid DOCX archive.");
            }

            try
            {
                using var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
                if (archive.GetEntry("[Content_Types].xml") is null
                    || archive.GetEntry("word/document.xml") is null)
                {
                    throw new InvalidDataException("The uploaded ZIP archive is not a valid DOCX document.");
                }
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch (IOException exception)
            {
                throw new InvalidDataException("The DOCX archive is malformed.", exception);
            }

            return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
        }

        throw new InvalidDataException("Unsupported document format.");
    }

    private static string CleanFileName(string name)
    {
        var clean = Path.GetFileName(name)
            .Where(character => !char.IsControl(character))
            .ToArray();
        var result = new string(clean).Trim();
        return result.Length <= 255 ? result : result[..255];
    }
}
