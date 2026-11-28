using PawnCloud.GeneralSetups;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.SharedFunctions
{
    public class SharedFunction
    {
        public string GenerateTicketNumber(int currentTicketCount, GeneralSetup generalSetup, DateTime pledgedDate,
            string ticketNumberFromUserInput, int currentTicketCountThisMonth, int sequenceOffset = 0)
        {
            try
            {
                string ticketNumber = "";
                string startingAlphabets = "AAAA";
                // Append the appendedString if it is not null or empty
                if (!string.IsNullOrEmpty(generalSetup.appendedString))
                {
                    ticketNumber += generalSetup.appendedString;
                }
                // Append the year and month if AppendYearMonth is true
                if (generalSetup.AppendYearMonth)
                {
                    ticketNumber += pledgedDate.ToString("yyyyMM");
                }
                var sequenceValue = (generalSetup.AppendYearMonth ? currentTicketCountThisMonth : currentTicketCount) + sequenceOffset;

                // Append the current ticket count
                switch(generalSetup.ticketIdMethod)
                {
                    case 1:
                        ticketNumber += (sequenceValue + 1).ToString("D4"); // D4 formats the number to 4 digits with leading zeros
                        break;
                    case 2:
                        for(int i = 0; i<=sequenceValue; i++)
                        {
                            startingAlphabets = IncrementCode(startingAlphabets);
                        }
                        ticketNumber += startingAlphabets;
                        break;
                    case 3:
                        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
                        string code = new string(
                                    Enumerable.Range(0, 4)
                                        .Select(_ => chars[Random.Shared.Next(chars.Length)])
                                        .ToArray()
                                );
                        ticketNumber += code;
                        break;
                    case 4:
                        ticketNumber = ticketNumberFromUserInput;
                        break;
                    case 5:
                        ticketNumber = GenerateCode(sequenceValue, 10);
                        break;
                    default:
                        ticketNumber = ticketNumberFromUserInput;
                        break;
                }
                return ticketNumber;
            }
            catch (Exception ex)
            {
                // Log the exception (you can use your preferred logging framework)
                Console.WriteLine($"Error generating ticket number: {ex.Message}");
            }
            return "";
        }

        public string GenerateAvailableTicketNumber(int currentTicketCount, GeneralSetup generalSetup, DateTime pledgedDate,
            string ticketNumberFromUserInput, int currentTicketCountThisMonth, IEnumerable<string> existingTicketNumbers)
        {
            if (generalSetup == null)
            {
                return "";
            }

            var existingNumbers = new HashSet<string>(existingTicketNumbers ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            var generatedNumbers = new HashSet<string>(StringComparer.Ordinal);
            var maximumAttempts = generalSetup.ticketIdMethod == 2 ? 26 * 26 * 26 * 26 : 100000;

            for (var sequenceOffset = 0; sequenceOffset < maximumAttempts; sequenceOffset++)
            {
                var ticketNumber = GenerateTicketNumber(currentTicketCount, generalSetup, pledgedDate,
                    ticketNumberFromUserInput, currentTicketCountThisMonth, sequenceOffset);

                if (!string.IsNullOrWhiteSpace(ticketNumber) && generatedNumbers.Add(ticketNumber)
                    && !existingNumbers.Contains(ticketNumber))
                {
                    return ticketNumber;
                }

                if (generalSetup.ticketIdMethod == 4)
                {
                    return "";
                }
            }

            return "";
        }
        private string IncrementCode(string code)
        {
            char[] chars = code.ToCharArray();

            for (int i = chars.Length - 1; i >= 0; i--)
            {
                if (chars[i] < 'Z')
                {
                    chars[i]++;
                    break;
                }

                chars[i] = 'A';
            }

            return new string(chars);
        }
        private string GenerateCode(int userValue, int length = 10)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

            byte[] randomBytes = RandomNumberGenerator.GetBytes(length);

            var result = new char[length];

            for (int i = 0; i < length; i++)
            {
                int index = (randomBytes[i] + userValue) % chars.Length;
                result[i] = chars[index];
            }

            return new string(result);
        }
    }
}
