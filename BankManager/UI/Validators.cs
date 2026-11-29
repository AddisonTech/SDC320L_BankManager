/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    11/29/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 3
 *
 * Purpose: Validators check and clean up text the user types for customer
 *          details. Each method returns the cleaned value, or null when the
 *          input isn't valid, so InputHelper.ReadText can keep asking.
 */

namespace BankManager.UI
{
    public static class Validators
    {
        // Letters, spaces, apostrophes, hyphens, and periods, up to 40 characters
        public static string? Name(string input)
        {
            return input.Length <= 40 && input.All(ch => char.IsLetter(ch) || " '-.".Contains(ch))
                ? input
                : null;
        }

        public static string? Street(string input)
        {
            return input.Length <= 60 ? input : null;
        }

        public static string? City(string input)
        {
            return input.Length <= 40 && input.All(ch => char.IsLetter(ch) || " '-.".Contains(ch))
                ? input
                : null;
        }

        // Two letters, stored upper case
        public static string? State(string input)
        {
            return input.Length == 2 && input.All(char.IsLetter) ? input.ToUpperInvariant() : null;
        }

        // Five digits
        public static string? Zip(string input)
        {
            return input.Length == 5 && input.All(char.IsDigit) ? input : null;
        }

        // Any 10-digit phone number, stored as (864) 555-0142
        public static string? Phone(string input)
        {
            string digits = new string(input.Where(char.IsDigit).ToArray());
            return digits.Length == 10
                ? $"({digits.Substring(0, 3)}) {digits.Substring(3, 3)}-{digits.Substring(6)}"
                : null;
        }

        // Something@something.something with no spaces, stored lower case
        public static string? Email(string input)
        {
            int at = input.IndexOf('@');
            int dot = input.LastIndexOf('.');
            bool valid = at > 0 && dot > at + 1 && dot < input.Length - 1 && !input.Contains(' ');
            return valid ? input.ToLowerInvariant() : null;
        }
    }
}
