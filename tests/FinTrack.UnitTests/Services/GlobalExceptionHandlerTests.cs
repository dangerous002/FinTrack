using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Services;

namespace FinTrack.UnitTests.Services;

public class GlobalExceptionHandlerTests
{
    [Fact]
    public void GetUserMessage_BusinessRuleException_ReturnsItsMessage()
    {
        var exception = new BusinessRuleException("Сумма должна быть больше нуля.");

        var message = GlobalExceptionHandler.GetUserMessage(exception);

        Assert.Equal("Сумма должна быть больше нуля.", message);
    }

    [Fact]
    public void GetUserMessage_UnknownException_HidesTechnicalDetails()
    {
        var exception = new InvalidOperationException("secret stack details");

        var message = GlobalExceptionHandler.GetUserMessage(exception);

        Assert.Equal(GlobalExceptionHandler.GenericMessage, message);
    }

    [Fact]
    public void GetUserMessage_AggregateException_UnwrapsInnerBusinessRule()
    {
        var exception = new AggregateException(new BusinessRuleException("Счёт архивный."));

        var message = GlobalExceptionHandler.GetUserMessage(exception);

        Assert.Equal("Счёт архивный.", message);
    }
}