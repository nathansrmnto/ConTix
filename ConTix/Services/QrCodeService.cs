using QRCoder;

namespace ConTix.Services;

public sealed class QrCodeService
{
    public byte[] CreatePng(string value)
    {
        var generator = new QRCodeGenerator();
        var qrCodeData = generator.CreateQrCode(
            value,
            QRCodeGenerator.ECCLevel.Q);
        var qrCode = new PngByteQRCode(qrCodeData);
        return qrCode.GetGraphic(20);
    }

    public byte[] CreateBmp(string value)
    {
        var generator = new QRCodeGenerator();
        var qrCodeData = generator.CreateQrCode(
            value,
            QRCodeGenerator.ECCLevel.Q);
        var qrCode = new BitmapByteQRCode(qrCodeData);
        return qrCode.GetGraphic(20);
    }
}
