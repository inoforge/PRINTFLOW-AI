using Microsoft.EntityFrameworkCore;
using PrintFlow.Api.Data;
using PrintFlow.Api.Models;

namespace PrintFlow.Api.Services;

public sealed class PricingService(PrintFlowDbContext database)
{
    public async Task<PriceBreakdown> CalculateAsync(
        int pageCount,
        int copies,
        bool isColour,
        PaperSizeOption paperSize,
        bool duplex,
        CancellationToken cancellationToken = default)
    {
        if (pageCount is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(pageCount), "Page count must be between 1 and 500.");
        }

        if (copies is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(copies), "Copies must be between 1 and 100.");
        }

        var rules = await database.PricingConfigurations
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == 1, cancellationToken)
            ?? new PricingConfiguration();

        var quote = new CreatePrintQuoteRequest(
            "",
            "",
            Guid.Empty,
            pageCount,
            copies,
            isColour,
            paperSize,
            duplex,
            PageOrientation.Portrait);
        return Calculate(rules, quote).Breakdown;
    }

    public static PrintQuoteResponse Calculate(PricingConfiguration rules, CreatePrintQuoteRequest request)
    {
        if (request.PageCount is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(request.PageCount), "Page count must be between 1 and 500.");
        }

        if (request.Copies is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Copies), "Copies must be between 1 and 100.");
        }

        var printedPages = checked(request.PageCount * request.Copies);
        var physicalSheets = request.Duplex
            ? checked(((request.PageCount + 1) / 2) * request.Copies)
            : printedPages;
        var pageRate = request.IsColour ? rules.ColourPageRate : rules.BlackAndWhitePageRate;
        var printedPagesCharge = printedPages * pageRate;
        var paperRate = request.PaperSize switch
        {
            PaperSizeOption.A3 => rules.PaperSheetRate + rules.A3PaperSurcharge,
            PaperSizeOption.A5 => Math.Max(0m, rules.PaperSheetRate - rules.A5PaperDiscount),
            _ => rules.PaperSheetRate
        };
        var paperCharge = physicalSheets * paperRate;
        var subtotal = Math.Max(rules.MinimumOrderCharge, printedPagesCharge + paperCharge);
        var tax = decimal.Round(subtotal * rules.TaxRate, 2, MidpointRounding.AwayFromZero);

        return new PrintQuoteResponse(
            new PriceBreakdown(
                printedPagesCharge,
                paperCharge,
                subtotal,
                tax,
                subtotal + tax,
                rules.Currency,
                rules.Version),
            physicalSheets);
    }
}
