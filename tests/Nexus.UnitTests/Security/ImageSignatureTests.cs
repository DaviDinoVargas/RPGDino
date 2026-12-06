using Nexus.Application.Common;

namespace Nexus.UnitTests.Security;

public sealed class ImageSignatureTests
{
    [Fact]
    public void Detects_Png_Jpeg_Webp()
    {
        Assert.Equal(".png", ImageSignature.DetectExtension([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0]));
        Assert.Equal(".jpg", ImageSignature.DetectExtension([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Equal(".webp", ImageSignature.DetectExtension("RIFF\0\0\0\0WEBPVP8 "u8));
    }

    [Fact]
    public void Rejects_SvgAndExecutables()
    {
        Assert.Null(ImageSignature.DetectExtension("<svg onload=alert(1)>"u8));
        Assert.Null(ImageSignature.DetectExtension("MZ\x90\0"u8));
        Assert.Null(ImageSignature.DetectExtension([]));
    }
}
