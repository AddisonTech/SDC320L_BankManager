/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: ConsoleUI handles every fixed message the user sees: the
 *          project header, the welcome and instructions, the main menu,
 *          and status messages. Keeping it in one class means the screens
 *          look the same everywhere.
 */

namespace BankManager.UI
{
    public static class ConsoleUI
    {
        public const int Width = 100;

        public static void ShowHeader()
        {
            Line('=');
            Center("SDC320L COURSE PROJECT  |  WEEK 4  |  Database Interactions (SQLite)");
            Center("Cedar Ledger Bank Account Manager");
            Center("Developed by Addison Smith (addsmi1720)");
            Line('=');
        }

        public static void ShowWelcome()
        {
            Console.WriteLine();
            Console.WriteLine("  Welcome to Cedar Ledger Bank's account manager.");
            Console.WriteLine("  \"A penny saved is a penny earned. A penny logged is a penny you can prove.\"");
            Console.WriteLine();
            Console.WriteLine("  How it works:");
            Console.WriteLine("    - Pick an option from the menu by typing its number and pressing Enter.");
            Console.WriteLine("    - Most screens ask you to pick a customer by ID, then an account by number.");
            Console.WriteLine("    - You will see any fee, penalty, or payout before you confirm with Y.");
            Console.WriteLine("    - When updating a customer, press Enter to keep the value in [brackets].");
            Console.WriteLine("    - Anywhere else, press Enter on a blank prompt to cancel.");
            Console.WriteLine("    - Every change is saved to the SQLite database right away, so it is still");
            Console.WriteLine("      there the next time you open the application.");
            Console.WriteLine("    - The tag beside each menu option shows its database operation:");
            Console.WriteLine("      Create, Read, Update, or Delete.");
            Console.WriteLine("    - Type Q (or Quit / Exit) at the menu to close the application.");
            Console.WriteLine();
        }

        public static void ShowMainMenu()
        {
            Line('-');
            Console.WriteLine("  MAIN MENU");
            Line('-');
            Console.WriteLine("    VIEW");
            MenuItem("1", "View all accounts for all customers", "Read");
            MenuItem("2", "View accounts for one customer", "Read");
            MenuItem("3", "View customer directory", "Read");
            MenuItem("4", "View an account's transaction history", "Read");
            Console.WriteLine("    TRANSACTIONS");
            MenuItem("5", "Make a deposit", "Update");
            MenuItem("6", "Make a withdrawal", "Update");
            MenuItem("7", "Month-end interest and processing", "Update");
            Console.WriteLine("    CUSTOMERS AND ACCOUNTS");
            MenuItem("8", "Add a new customer", "Create");
            MenuItem("9", "Update customer information", "Update");
            MenuItem("10", "Open a new account", "Create");
            MenuItem("11", "Close an account", "Delete");
            MenuItem("12", "Remove a customer", "Delete");
            Console.WriteLine("    DATABASE");
            MenuItem("13", "View database information", "Read");
            Console.WriteLine();
            Console.WriteLine("    [Q]  Quit");
            Line('-');
        }

        public static void ShowSectionTitle(string title)
        {
            Console.WriteLine();
            Console.WriteLine($"  {title.ToUpperInvariant()}");
            Line('-');
        }

        public static void ShowError(string message)
        {
            WriteColor($"  ! {message}", ConsoleColor.Red);
        }

        public static void ShowWarning(string message)
        {
            WriteColor($"  * {message}", ConsoleColor.Yellow);
        }

        public static void ShowSuccess(string message)
        {
            WriteColor($"  + {message}", ConsoleColor.Green);
        }

        // Shows which SQL statements just ran, so each screen makes its
        // database work visible
        public static void ShowDatabase(string message)
        {
            WriteColor($"  > Database: {message}", ConsoleColor.Cyan);
        }

        public static void ShowGoodbye()
        {
            Console.WriteLine();
            Line('=');
            Center("Thanks for banking with Cedar Ledger. Session closed.");
            Line('=');
        }

        public static void Pause()
        {
            Console.WriteLine();
            Console.Write("  Press Enter to return to the menu...");
            Console.ReadLine();
        }

        // Clears the screen when a real console is attached. Redirected output
        // (tests, piping) throws on Clear, so that case is skipped.
        public static void ClearScreen()
        {
            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }
        }

        public static void Line(char c)
        {
            Console.WriteLine(new string(c, Width));
        }

        // ACCESS: private helpers, only used inside this class
        private static void MenuItem(string key, string text, string operation)
        {
            Console.WriteLine($"    {"[" + key + "]",-5}{text,-44}({operation})");
        }

        private static void Center(string text)
        {
            int pad = Math.Max(0, (Width - text.Length) / 2);
            Console.WriteLine(new string(' ', pad) + text);
        }

        private static void WriteColor(string text, ConsoleColor color)
        {
            ConsoleColor previous = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(text);
            Console.ForegroundColor = previous;
        }
    }
}
