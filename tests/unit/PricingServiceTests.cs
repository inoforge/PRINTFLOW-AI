using PrintFlow.Api.Models;
using PrintFlow.Api.Services;

namespace PrintFlow.Api.Tests;

public sealed class PricingServiceTests
{
    [Fact]
    public void DuplexCopiesRoundPaperUpPerCopyAndTaxIsIncluded()
    {
        var rules = new PricingConfiguration
        {
            Version = 7,
            Currency = "TZS",
            BlackAndWhitePageRate = 200m,
            PaperSheetRate = 100m,
            MinimumOrderCharge = 300m,
            TaxRate = 0.18m
        };
        var request = new CreatePrintQuoteRequest(
            "Customer",
            "customer@example.com",
            Guid.NewGuid(),
            PageCount: 3,
            Copies: 2,
            IsColour: false,
            PaperSize: PaperSizeOption.A4,
            Duplex: true,
            Orientation: PageOrientation.Portrait);

        var result = PricingService.Calculate(rules, request);

        Assert.Equal(4, result.PhysicalSheets);
        Assert.Equal(1200m, result.Breakdown.PrintedPagesCharge);
        Assert.Equal(400m, result.Breakdown.PaperCharge);
        Assert.Equal(1600m, result.Breakdown.Subtotal);
        Assert.Equal(288m, result.Breakdown.Tax);
        Assert.Equal(1888m, result.Breakdown.Total);
        Assert.Equal(7, result.Breakdown.PricingVersion);
    }

    [Fact]
    public void PaperSizeAndMinimumOrderAreApplied()
    {
        var rules = new PricingConfiguration
        {
            Currency = "TZS",
            BlackAndWhitePageRate = 100m,
            PaperSheetRate = 100m,
            A3PaperSurcharge = 50m,
            A5PaperDiscount = 20m,
            MinimumOrderCharge = 300m
        };
        var request = new CreatePrintQuoteRequest(
            "Customer",
            "customer@example.com",
            Guid.NewGuid(),
            PageCount: 1,
            Copies: 1,
            IsColour: false,
            PaperSize: PaperSizeOption.A3,
            Duplex: false,
            Orientation: PageOrientation.Landscape);

        var result = PricingService.Calculate(rules, request);

        Assert.Equal(150m, result.Breakdown.PaperCharge);
        Assert.Equal(300m, result.Breakdown.Subtotal);
        Assert.Equal(1, result.PhysicalSheets);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(501, 1)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void RejectsOutOfRangePagesAndCopies(int pages, int copies)
    {
        var request = new CreatePrintQuoteRequest(
            "Customer",
            "customer@example.com",
            Guid.NewGuid(),
            pages,
            copies,
            false,
            PaperSizeOption.A4,
            false,
            PageOrientation.Portrait);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PricingService.Calculate(new PricingConfiguration(), request));
    }
}
