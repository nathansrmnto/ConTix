using ConTix.Models;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace ConTix.Services;

public sealed class TicketPdfService(QrCodeService qrCodeService)
{
    public byte[] Create(Ticket ticket)
    {
        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
        var document = new PdfDocument();
        var page = document.AddPage();
        var graphics = XGraphics.FromPdfPage(page);
        var titleFont = new XFont("Arial", 22, XFontStyleEx.Bold);
        var headingFont = new XFont("Arial", 12, XFontStyleEx.Bold);
        var bodyFont = new XFont("Arial", 11, XFontStyleEx.Regular);
        var green = XBrushes.DarkGreen;

        graphics.DrawString("ConTix", titleFont, green, new XPoint(40, 55));
        graphics.DrawString("SIMULATED TICKET", headingFont, XBrushes.DarkRed, new XPoint(40, 85));
        graphics.DrawString(ticket.OrderItem.ConcertTitle, headingFont, XBrushes.Black, new XPoint(40, 125));
        graphics.DrawString(ticket.OrderItem.Artist, bodyFont, XBrushes.Black, new XPoint(40, 150));
        graphics.DrawString(ticket.OrderItem.Venue, bodyFont, XBrushes.Black, new XPoint(40, 175));
        graphics.DrawString(
            ticket.OrderItem.EventDateUtc.ToString("ddd, dd MMM yyyy hh:mm tt 'UTC'"),
            bodyFont,
            XBrushes.Black,
            new XPoint(40, 200));
        graphics.DrawString(
            $"{ticket.OrderItem.TicketCategoryName} · {ticket.HolderName ?? "Ticket holder"}",
            bodyFont,
            XBrushes.Black,
            new XPoint(40, 225));
        graphics.DrawString(
            $"Order {ticket.OrderItem.Order.Reference}",
            bodyFont,
            XBrushes.Black,
            new XPoint(40, 250));
        graphics.DrawString(
            $"Ticket code: {ticket.Code}",
            bodyFont,
            XBrushes.Black,
            new XPoint(40, 275));
        graphics.DrawString(
            "This is a simulated ticket. It has no real-world admission value.",
            bodyFont,
            XBrushes.DarkRed,
            new XPoint(40, 305));

        var qrBytes = qrCodeService.CreateBmp(ticket.Code);
        using var qrStream = new MemoryStream(qrBytes);
        var qrImage = XImage.FromStream(qrStream);
        graphics.DrawImage(qrImage, 390, 110, 150, 150);

        using var stream = new MemoryStream();
        document.Save(stream);
        return stream.ToArray();
    }
}
