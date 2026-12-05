using Nexus.Application.Abstractions;
using QRCoder;

namespace Nexus.Infrastructure.Network;

/// <summary>Gera QR Codes em SVG localmente, sem serviços externos.</summary>
internal sealed class QrCodeRenderer : IQrCodeRenderer
{
    public string RenderSvg(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        var svg = new SvgQRCode(data);
        return svg.GetGraphic(4, "#111418", "#F4EBDD", drawQuietZones: true);
    }
}
