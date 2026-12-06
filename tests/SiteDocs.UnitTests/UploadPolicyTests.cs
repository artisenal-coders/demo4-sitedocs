using Microsoft.Extensions.Options;
using SiteDocs.Application.Uploads;

namespace SiteDocs.UnitTests;

public class UploadPolicyTests
{
    private readonly UploadPolicy _policy = new(Options.Create(new UploadOptions { MaxBytes = 1024 }));

    [Fact]
    public void Accepts_a_real_pdf()
    {
        var result = _policy.Check("plan.pdf", 100, TestData.PdfBytes);

        Assert.True(result.IsSuccess);
        Assert.Equal("application/pdf", result.Value!.ContentType);
    }

    [Fact]
    public void Rejects_an_exe_renamed_to_pdf()
        => Assert.False(_policy.Check("plan.pdf", 100, "MZ\0\0"u8).IsSuccess);

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("page.html")]
    [InlineData("noextension")]
    public void Rejects_extensions_not_on_the_allowlist(string fileName)
        => Assert.False(_policy.Check(fileName, 100, TestData.PdfBytes).IsSuccess);

    [Theory]
    [InlineData(0)]
    [InlineData(1025)]
    public void Rejects_empty_and_oversized_files(long length)
        => Assert.False(_policy.Check("plan.pdf", length, TestData.PdfBytes).IsSuccess);

    [Fact]
    public void Extension_check_ignores_case()
        => Assert.True(_policy.Check("PLAN.PDF", 100, TestData.PdfBytes).IsSuccess);

    [Fact]
    public void Text_files_need_no_signature()
        => Assert.True(_policy.Check("notes.txt", 5, "hello"u8).IsSuccess);
}
