using System.Globalization;
using System.Text;

namespace InvoiceFlow.Core.Documents;

public static class ZatcaQrCodeGenerator
{
    public static string Generate(SellerInfo seller, DateTime timestampUtc, decimal totalWithVat, decimal vatTotal)
    {
        using var stream = new MemoryStream();

        WriteField(stream, 1, seller.Name);
        WriteField(stream, 2, seller.VatNumber);
        WriteField(stream, 3, timestampUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
        WriteField(stream, 4, totalWithVat.ToString("0.00", CultureInfo.InvariantCulture));
        WriteField(stream, 5, vatTotal.ToString("0.00", CultureInfo.InvariantCulture));

        return Convert.ToBase64String(stream.ToArray());
    }

    private static void WriteField(Stream stream, byte tag, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        if (bytes.Length > 255)
            throw new ArgumentException($"QR field {tag} is longer than 255 bytes.");

        stream.WriteByte(tag);                 // T = which field (1–5)
        stream.WriteByte((byte)bytes.Length);  // L = how many bytes follow
        stream.Write(bytes);                   // V = the value itself
    }
}