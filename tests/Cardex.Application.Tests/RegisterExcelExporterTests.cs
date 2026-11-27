using Cardex.Application.DTOs;
using Cardex.Application.Services;
using ClosedXML.Excel;

namespace Cardex.Application.Tests;

public class RegisterExcelExporterTests
{
    private static CardRequestRow Row(int number, RequestLane lane, string? last4 = "0042") => new()
    {
        Number = number,
        StatusLabel = "Issued",
        TypeLabel = "New card",
        HolderName = "Jan Novák",
        CompanyName = "HC Sparta Praha",
        CardTypeName = "Visa",
        WeeklyLimitTotal = 50000m,
        CardLast4 = last4,
        CreatedAt = new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2026, 3, 5, 12, 0, 0, DateTimeKind.Utc),
        Lane = lane
    };

    private static IXLWorksheet Open(byte[] bytes) => new XLWorkbook(new MemoryStream(bytes)).Worksheet("Register");

    [Fact]
    public void Build_WritesTypedCells()
    {
        var sheet = Open(RegisterExcelExporter.Build([Row(7, RequestLane.Issued)]));

        Assert.Equal("Number", sheet.Cell(1, 1).GetString());
        Assert.Equal(7, sheet.Cell(2, 1).GetDouble());
        Assert.Equal(50000, sheet.Cell(2, 7).GetDouble());
        Assert.Equal("0042", sheet.Cell(2, 8).GetString());
        Assert.Equal(XLDataType.DateTime, sheet.Cell(2, 9).DataType);
    }

    [Fact]
    public void Build_ColorsIssuedAndOpenRowsDifferently()
    {
        var sheet = Open(RegisterExcelExporter.Build([Row(1, RequestLane.Issued), Row(2, RequestLane.InApproval)]));

        Assert.NotEqual(sheet.Cell(2, 1).Style.Fill.BackgroundColor, sheet.Cell(3, 1).Style.Fill.BackgroundColor);
    }

    [Fact]
    public void Build_WithNoRows_StillHasHeader()
    {
        var sheet = Open(RegisterExcelExporter.Build([]));

        Assert.Equal("Updated", sheet.Cell(1, 10).GetString());
        Assert.True(sheet.Cell(2, 1).IsEmpty());
    }
}
