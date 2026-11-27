using Cardex.Application.DTOs;
using ClosedXML.Excel;

namespace Cardex.Application.Services;

/// <summary>
/// Builds the register export as a real Excel workbook (typed dates and numbers, filter, frozen header,
/// row colours like the grid: green = issued, orange = open request). Card numbers are last 4 digits only.
/// </summary>
public static class RegisterExcelExporter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly string[] Headers =
        ["Number", "Status", "Type", "Holder", "Company", "Card type", "Weekly limit", "Card (last 4)", "Created", "Updated"];

    public static byte[] Build(IEnumerable<CardRequestRow> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Register");

        for (var c = 0; c < Headers.Length; c++)
            sheet.Cell(1, c + 1).Value = Headers[c];

        var header = sheet.Range(1, 1, 1, Headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#002C5A");
        header.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        var r = 1;
        foreach (var row in rows)
        {
            r++;
            sheet.Cell(r, 1).Value = row.Number;
            sheet.Cell(r, 2).Value = row.StatusLabel;
            sheet.Cell(r, 3).Value = row.TypeLabel;
            sheet.Cell(r, 4).Value = row.HolderName;
            sheet.Cell(r, 5).Value = row.CompanyName;
            sheet.Cell(r, 6).Value = row.CardTypeName;
            sheet.Cell(r, 7).Value = row.WeeklyLimitTotal;
            // Text, so leading zeros survive.
            sheet.Cell(r, 8).SetValue(row.CardLast4 ?? "");
            sheet.Cell(r, 9).Value = row.CreatedAt.ToLocalTime().Date;
            sheet.Cell(r, 10).Value = row.UpdatedAt.ToLocalTime().Date;

            var color = RowColor(row.Lane);
            if (color is not null)
                sheet.Range(r, 1, r, Headers.Length).Style.Fill.BackgroundColor = color;
        }

        sheet.Column(1).Style.NumberFormat.Format = "0";
        sheet.Column(7).Style.NumberFormat.Format = "#,##0";
        sheet.Column(9).Style.NumberFormat.Format = "yyyy-mm-dd";
        sheet.Column(10).Style.NumberFormat.Format = "yyyy-mm-dd";
        sheet.Column(1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        sheet.Column(8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

        if (r > 1)
            sheet.Range(1, 1, r, Headers.Length).SetAutoFilter();
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents(1, Math.Min(r, 500));

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static XLColor? RowColor(RequestLane lane) => lane switch
    {
        RequestLane.Issued => XLColor.FromHtml("#ECFDF5"),
        RequestLane.ToProcess or RequestLane.InApproval => XLColor.FromHtml("#FFF3E0"),
        RequestLane.Blocked => XLColor.FromHtml("#FEF2F2"),
        _ => null
    };
}
