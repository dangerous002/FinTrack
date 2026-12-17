using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.UnitTests.Domain;

public class DealTests
{
    private static Deal Create(decimal quantity, decimal price) => new()
    {
        Type = DealType.Buy,
        Quantity = quantity,
        Price = price,
        Date = new DateOnly(2026, 11, 20)
    };

    [Fact]
    public void EnsureValid_CorrectDeal_DoesNotThrow()
    {
        Create(10m, 100m).EnsureValid(InstrumentType.Stock);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-1, 100)]
    [InlineData(5, 0)]
    [InlineData(5, -10)]
    public void EnsureValid_NonPositiveQuantityOrPrice_Throws(int quantity, int price)
    {
        var deal = Create(quantity, price);

        Assert.Throws<BusinessRuleException>(() => deal.EnsureValid(InstrumentType.Crypto));
    }

    [Theory]
    [InlineData(InstrumentType.Stock)]
    [InlineData(InstrumentType.Bond)]
    public void EnsureValid_FractionalQuantityForStockOrBond_Throws(InstrumentType type)
    {
        var deal = Create(1.5m, 100m);

        Assert.Throws<BusinessRuleException>(() => deal.EnsureValid(type));
    }

    [Theory]
    [InlineData(InstrumentType.Crypto)]
    [InlineData(InstrumentType.PreciousMetal)]
    public void EnsureValid_FractionalQuantityForCryptoOrMetal_IsAllowed(InstrumentType type)
    {
        Create(0.12345678m, 100m).EnsureValid(type);
    }

    [Fact]
    public void EnsureValid_TooManyFractionDigits_Throws()
    {
        var deal = Create(0.123456789m, 100m);

        Assert.Throws<BusinessRuleException>(() => deal.EnsureValid(InstrumentType.Crypto));
    }
}