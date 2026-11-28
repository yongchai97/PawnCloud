using PawnCloud.GeneralSetups;
using PawnCloud.SharedFunctions;
using Shouldly;
using System;
using Xunit;

namespace PawnCloud.Tests.SharedFunctions;

public class SharedFunction_Tests
{
    [Fact]
    public void Numeric_ticket_numbers_should_skip_an_occupied_sequence()
    {
        var setup = new GeneralSetup { ticketIdMethod = 1, AppendYearMonth = false };

        var ticketNumber = new SharedFunction().GenerateAvailableTicketNumber(
            3, setup, new DateTime(2026, 11, 28), string.Empty, 3, new[] { "0004" });

        ticketNumber.ShouldBe("0005");
    }

    [Fact]
    public void Alphabetic_ticket_numbers_should_skip_an_occupied_sequence()
    {
        var setup = new GeneralSetup { ticketIdMethod = 2, AppendYearMonth = false };

        var ticketNumber = new SharedFunction().GenerateAvailableTicketNumber(
            3, setup, new DateTime(2026, 11, 28), string.Empty, 3, new[] { "AAAE" });

        ticketNumber.ShouldBe("AAAF");
    }

    [Fact]
    public void Manual_ticket_numbers_should_not_return_an_occupied_number()
    {
        var setup = new GeneralSetup { ticketIdMethod = 4, AppendYearMonth = false };

        var ticketNumber = new SharedFunction().GenerateAvailableTicketNumber(
            0, setup, new DateTime(2026, 11, 28), "MANUAL-001", 0, new[] { "MANUAL-001" });

        ticketNumber.ShouldBeEmpty();
    }
}