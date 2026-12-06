/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: SampleData holds the realistic starting data that seeds the
 *          SQLite database the first time the application runs: four
 *          customers, nine accounts, and recent transaction history for
 *          each account. After that first run everything comes from the
 *          database instead.
 */

using System.Globalization;
using BankManager.Models;

namespace BankManager.Data
{
    // ACCESS: static class. It only hands out starting data, so it never
    // needs to be instantiated.
    public static class SampleData
    {
        public static Bank CreateBank()
        {
            // COMPOSITION: each Customer is built with its own Address object,
            // then given its Accounts.
            Customer marcus = new Customer(101, "Marcus", "Whitfield", "(864) 555-0142", "mwhitfield@example.com",
                new Address("118 Laurel Creek Rd", "Belton", "SC", "29627"));
            // CONSTRUCTORS: the full constructor of each account type
            marcus.AddAccount(new CheckingAccount("CHK-100245", 2847.16m, new DateTime(2021, 3, 8), 500m, 12m, 1500m));
            marcus.AddAccount(new SavingsAccount("SAV-200318", 14250.00m, new DateTime(2021, 3, 8), 0.0425m, 6, 1));
            marcus.AddAccount(new CertificateOfDeposit("CD-300077", 10000.00m, new DateTime(2025, 6, 1), 0.0465m, 24));

            Customer elena = new Customer(102, "Elena", "Castillo", "(864) 555-0187", "ecastillo@example.com",
                new Address("42 Mill Village Ln", "Williamston", "SC", "29697"));
            elena.AddAccount(new CheckingAccount("CHK-100391", 612.40m, new DateTime(2023, 9, 14), 250m, 12m, 1500m));
            elena.AddAccount(new SavingsAccount("SAV-200455", 3305.72m, new DateTime(2024, 1, 2), 0.0410m, 6, 6));

            Customer darnell = new Customer(103, "Darnell", "Price", "(803) 555-0119", "dprice@example.com",
                new Address("907 Gervais St Apt 3B", "Columbia", "SC", "29201"));
            darnell.AddAccount(new CheckingAccount("CHK-100512", 5120.88m, new DateTime(2019, 11, 20), 1000m, 15m, 2500m));
            darnell.AddAccount(new CertificateOfDeposit("CD-300104", 25000.00m, new DateTime(2026, 2, 15), 0.0480m, 12));

            Customer june = new Customer(104, "June", "Halvorsen", "(864) 555-0163", "jhalvorsen@example.com",
                new Address("15 Ridgecrest Dr", "Anderson", "SC", "29621"));
            june.AddAccount(new SavingsAccount("SAV-200602", 48900.10m, new DateTime(2018, 5, 30), 0.0425m, 6, 2));
            june.AddAccount(new CertificateOfDeposit("CD-300021", 15000.00m, new DateTime(2024, 9, 1), 0.0450m, 18));

            // CONSTRUCTORS: the Bank constructor that takes existing customers
            return new Bank("Cedar Ledger Bank", new[] { marcus, elena, darnell, june });
        }

        // Recent activity for the Transactions table. Amounts are signed
        // (money in is positive). The first row of each account is worked out
        // here so every history adds up exactly to the account's balance:
        // a "Balance forward" row from 10/31/2026 for accounts with recent
        // activity, or the "Opening deposit" for CDs.
        public static IReadOnlyList<TransactionRecord> CreateHistory(Bank bank)
        {
            var activity = new (string Account, string PostedAt, string Type, decimal Amount)[]
            {
                ("CHK-100245", "2026-11-02 08:14:00", "Deposit",     2450.00m),
                ("CHK-100245", "2026-11-05 10:32:00", "Withdrawal", -1375.00m),
                ("CHK-100245", "2026-11-18 16:47:00", "Withdrawal",  -212.48m),
                ("SAV-200318", "2026-11-30 23:59:00", "Interest",      52.06m),
                ("SAV-200318", "2026-12-03 12:05:00", "Withdrawal",  -500.00m),

                ("CHK-100391", "2026-11-07 09:01:00", "Deposit",     1180.00m),
                ("CHK-100391", "2026-11-12 14:22:00", "Withdrawal",  -845.00m),
                ("CHK-100391", "2026-11-26 18:40:00", "Withdrawal",   -96.35m),
                ("CHK-100391", "2026-11-30 23:59:00", "Monthly fee",  -12.00m),
                ("SAV-200455", "2026-11-30 23:59:00", "Interest",      12.04m),
                ("SAV-200455", "2026-12-01 09:15:00", "Withdrawal",   -40.00m),
                ("SAV-200455", "2026-12-02 11:30:00", "Withdrawal",   -25.00m),
                ("SAV-200455", "2026-12-02 17:45:00", "Withdrawal",   -60.00m),
                ("SAV-200455", "2026-12-03 13:10:00", "Withdrawal",   -20.00m),
                ("SAV-200455", "2026-12-04 08:55:00", "Withdrawal",   -35.00m),
                ("SAV-200455", "2026-12-05 15:20:00", "Withdrawal",   -50.00m),

                ("CHK-100512", "2026-11-03 07:58:00", "Deposit",     3200.00m),
                ("CHK-100512", "2026-11-15 11:12:00", "Withdrawal", -1850.00m),
                ("CHK-100512", "2026-11-22 19:03:00", "Withdrawal",  -418.27m),

                ("SAV-200602", "2026-11-30 23:59:00", "Interest",     177.87m),
                ("SAV-200602", "2026-12-01 10:40:00", "Withdrawal", -1200.00m),
                ("SAV-200602", "2026-12-04 14:18:00", "Withdrawal",  -300.00m),
            };

            List<TransactionRecord> history = new List<TransactionRecord>();
            foreach (Account account in bank.Customers.SelectMany(c => c.Accounts))
            {
                var rows = activity.Where(a => a.Account == account.AccountNumber).ToList();
                decimal running = account.Balance - rows.Sum(r => r.Amount);

                if (rows.Count == 0)
                {
                    history.Add(new TransactionRecord(0, account.AccountNumber, account.DateOpened.AddHours(9),
                                                      "Opening deposit", running, 0m, running));
                }
                else
                {
                    history.Add(new TransactionRecord(0, account.AccountNumber, new DateTime(2026, 10, 31, 23, 59, 59),
                                                      "Balance forward", running, 0m, running));
                }

                foreach (var row in rows)
                {
                    running += row.Amount;
                    DateTime posted = DateTime.ParseExact(row.PostedAt, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                    history.Add(new TransactionRecord(0, account.AccountNumber, posted, row.Type, row.Amount, 0m, running));
                }
            }

            // Saved in date order so the TransactionId order matches time order
            return history.OrderBy(h => h.PostedAt).ToList();
        }
    }
}
