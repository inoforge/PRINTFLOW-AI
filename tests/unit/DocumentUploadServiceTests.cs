using System.IO.Compression;
using System.Text;
using PrintFlow.Api.Services;

namespace PrintFlow.Api.Tests;

public sealed class DocumentUploadServiceTests
{
    [Fact]
    public void RejectsMismatchedFileSignature()
    {
        var exception = Assert.Throws<InvalidDataException>(() =>
            DocumentUploadService.ValidateSignature(".pdf", Encoding.UTF8.GetBytes("not a PDF")));

        Assert.Contains("signature", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AcceptsDocxOnlyWhenRequiredOfficeEntriesExist()
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            archive.CreateEntry("[Content_Types].xml");
            archive.CreateEntry("word/document.xml");
        }

        var contentType = DocumentUploadService.ValidateSignature(".docx", buffer.ToArray());

        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            contentType);
    }
}
