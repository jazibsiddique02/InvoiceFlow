using System.Text;
using InvoiceFlow.Core.Documents;

namespace InvoiceFlow.Tests;

public class ZatcaQrCodeGeneratorTests
{
    private static readonly SellerInfo Seller = new("InvoiceFlow Demo Trading Co.", "300000000000003");

    [Fact]
    public void Generate_ProducesFiveTlvFieldsWithCorrectValues()
    {
        // Arrange
        var timestamp = new DateTime(2026, 12, 12, 10, 30, 0, DateTimeKind.Utc);

        // Act
        var base64 = ZatcaQrCodeGenerator.Generate(Seller, timestamp, 10439.13m, 1361.63m);
        var fields = DecodeTlv(base64);

        // Assert
        Assert.Equal(5, fields.Count);
        Assert.Equal("InvoiceFlow Demo Trading Co.", fields[1]);
        Assert.Equal("300000000000003", fields[2]);
        Assert.Equal("2026-12-12T10:30:00Z", fields[3]);
        Assert.Equal("10439.13", fields[4]);
        Assert.Equal("1361.63", fields[5]);
    }

    [Fact]
    public void Generate_WithArabicSellerName_KeepsTheTextCorrect()
    {
        var arabicSeller = Seller with { Name = "شركة فاتورة فلو التجارية" };

        var fields = DecodeTlv(ZatcaQrCodeGenerator.Generate(arabicSeller, DateTime.UtcNow, 115m, 15m));

        Assert.Equal("شركة فاتورة فلو التجارية", fields[1]);
    }

    [Fact]
    public void Generate_WithValueLongerThan255Bytes_Throws()
    {
        var badSeller = Seller with { VatNumber = new string('9', 300) };

        var error = Assert.Throws<ArgumentException>(
            () => ZatcaQrCodeGenerator.Generate(badSeller, DateTime.UtcNow, 100m, 15m));

        Assert.Contains("QR field 2", error.Message);
    }

    // Reads the QR text back: [tag 1 byte][length 1 byte][value ...] repeated
    private static Dictionary<int, string> DecodeTlv(string base64)
    {
        var bytes = Convert.FromBase64String(base64);
        var fields = new Dictionary<int, string>();
        var position = 0;

        while (position < bytes.Length)
        {
            int tag = bytes[position];
            int length = bytes[position + 1];
            fields[tag] = Encoding.UTF8.GetString(bytes, position + 2, length);
            position += 2 + length;
        }

        return fields;
    }
}