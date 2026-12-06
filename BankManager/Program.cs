/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: Entry point. Sets US dollar formatting, opens the SQLite
 *          database (creating and seeding it on the first run), loads the
 *          bank from it, and hands both to BankApp, which runs the menu.
 */

using System.Globalization;
using BankManager.Data;
using BankManager.Interfaces;
using BankManager.Models;
using BankManager.UI;

namespace BankManager
{
    public class Program
    {
        // The database file is created in the folder the app runs from
        private const string DatabaseFile = "cedar_ledger.db";

        public static void Main()
        {
            // US dollar formatting everywhere, whatever the machine's region setting
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            try
            {
                // INTERFACE: the variable is IBankRepository; SQLite is the
                // implementation chosen here and nowhere else.
                IBankRepository repository = new SqliteBankRepository(DatabaseFile);

                // READ: the bank comes from the database
                Bank bank = repository.LoadBank();

                // CONSTRUCTOR: BankApp receives the bank and the repository
                BankApp app = new BankApp(bank, repository);
                app.Run();
            }
            catch (Exception ex)
            {
                ConsoleUI.ShowError($"The database could not be opened: {ex.Message}");
                ConsoleUI.ShowError($"Check that {DatabaseFile} is not open in another program, then try again.");
            }
        }
    }
}
