/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    11/29/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 3
 *
 * Purpose: Entry point. Sets US dollar formatting, builds the bank from the
 *          sample data, and hands it to BankApp, which runs the menu.
 */

using System.Globalization;
using BankManager.Data;
using BankManager.UI;

namespace BankManager
{
    public class Program
    {
        public static void Main()
        {
            // US dollar formatting everywhere, whatever the machine's region setting
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            // CONSTRUCTOR: BankApp receives the bank it works with
            BankApp app = new BankApp(SampleData.CreateBank());
            app.Run();
        }
    }
}
