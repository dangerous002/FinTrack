using FinTrack.Application.Factories;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.UnitTests.Factories;

public class PositionFactoryTests
{
    [Fact]
    public void Create_CorrectData_FillsFieldsAndTrimsName()
    {
        var position = PositionFactory.Create(3, "  Сбербанк ", InstrumentType.Stock, 250m);

        Assert.Equal(3, position.PortfolioId);
        Assert.Equal("Сбербанк", position.Name);
        Assert.Equal(InstrumentType.Stock, position.InstrumentType);
        Assert.Equal(250m, position.CurrentPrice);
        Assert.False(position.IsArchived);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyName_Throws(string name)
    {
        Assert.Throws<BusinessRuleException>(
            () => PositionFactory.Create(1, name, InstrumentType.Stock, 100m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_NonPositivePrice_Throws(int price)
    {
        Assert.Throws<BusinessRuleException>(
            () => PositionFactory.Create(1, "Bitcoin", InstrumentType.Crypto, price));
    }

    [Fact]
    public void Create_UnknownInstrumentType_Throws()
    {
        Assert.Throws<BusinessRuleException>(
            () => PositionFactory.Create(1, "Что-то", (InstrumentType)99, 100m));
    }
}