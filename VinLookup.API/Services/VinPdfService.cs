using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using VinLookup.API.DTOs;
using VinLookup.API.Interfaces;

namespace VinLookup.API.Services;

public class VinPdfService : IVinPdfService
{
    public byte[] Generate(VinResultDto result) => Document.Create(document => document.Page(page =>
    {
        page.Size(PageSizes.A4);
        page.Margin(40);
        page.DefaultTextStyle(t => t.FontSize(10));

        page.Header().PaddingBottom(15).Column(column =>
        {
            column.Item().Text("VIN report").FontSize(20).Bold();
            column.Item().Text($"VIN: {result.Vin}").FontSize(12);
            column.Item().Text("Date: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC")
                .FontColor(Colors.Grey.Darken1);
        });

        page.Content().Column(column =>
        {
            column.Spacing(8);
            ComposeWarnings(column, result);
            ComposeFields(column, result);
            ComposeRecalls(column, result);
        });

        page.Footer().AlignCenter().Text(text =>
        {
            text.Span("Source: NHTSA. Page ");
            text.CurrentPageNumber();
            text.Span(" of ");
            text.TotalPages();
        });
    })).GeneratePdf();

    private static void ComposeWarnings(ColumnDescriptor column, VinResultDto result)
    {
        foreach (var warning in result.Warnings)
            column.Item().Background(Colors.Yellow.Lighten4).Padding(8).Text("Warning: " + warning);
    }

    private static void ComposeFields(ColumnDescriptor column, VinResultDto result)
    {
        column.Item().Text("Vehicle").FontSize(14).Bold();
        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(1);
                columns.RelativeColumn(2);
            });

            foreach (var field in result.Fields)
            {
                table.Cell().Element(Cell).Text(field.Label).SemiBold();
                table.Cell().Element(Cell).Text(field.Value);
            }
        });

        if (result.MissingFields.Count > 0)
            column.Item().Text("Not known: " + string.Join(", ", result.MissingFields)).FontColor(Colors.Grey.Darken1);

        static IContainer Cell(IContainer cell) =>
            cell.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4);
    }

    private static void ComposeRecalls(ColumnDescriptor column, VinResultDto result)
    {
        column.Item().PaddingTop(8).Text("Recalls").FontSize(14).Bold();

        if (!result.RecallsChecked)
        {
            column.Item().Text("Recalls could not be checked");
            return;
        }

        if (result.Recalls.Count == 0)
        {
            column.Item().Text("No recalls found in NHTSA data");
            column.Item().Text("NHTSA may not recognise every model name; check with an official dealer.")
                .FontColor(Colors.Grey.Darken1);
            return;
        }

        foreach (var recall in result.Recalls)
        {
            column.Item().Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(8).Column(card =>
            {
                card.Spacing(3);
                var date = recall.ReportReceivedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "unknown date";
                card.Item().Text($"{recall.CampaignNumber} ({date})").Bold();
                ComposeRecallLine(card, "Component", recall.Component);
                ComposeRecallLine(card, "Summary", recall.Summary);
                ComposeRecallLine(card, "Remedy", recall.Remedy);
            });
        }
    }

    private static void ComposeRecallLine(ColumnDescriptor card, string label, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        card.Item().Text(text =>
        {
            text.Span(label + ": ").SemiBold();
            text.Span(value);
        });
    }
}
