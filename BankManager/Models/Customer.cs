/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: Customer is the COMPOSITION class. A customer is built from
 *          other objects: one Address and a list of Accounts. The customer
 *          owns its account list, and accounts are added, found, and removed
 *          only through the customer's own methods.
 */

namespace BankManager.Models
{
    public class Customer
    {
        // ACCESS: the ID never changes, so it has no setter
        public int CustomerId { get; }

        // ACCESS: public to read, private to change. Contact details change
        // only through UpdateDetails(), which validates them.
        public string FirstName { get; private set; }
        public string LastName { get; private set; }
        public string Phone { get; private set; }
        public string Email { get; private set; }

        // COMPOSITION: a Customer "has an" Address
        public Address MailingAddress { get; private set; }

        // COMPOSITION + ACCESS: the list is private. Outside code gets a
        // read-only view and must use AddAccount/RemoveAccount to change it.
        private readonly List<Account> _accounts = new List<Account>();
        public IReadOnlyList<Account> Accounts => _accounts;

        // CONSTRUCTOR: builds a customer with validated details
        public Customer(int customerId, string firstName, string lastName,
                        string phone, string email, Address mailingAddress)
        {
            CustomerId = customerId;
            FirstName = string.Empty;
            LastName = string.Empty;
            Phone = string.Empty;
            Email = string.Empty;
            MailingAddress = mailingAddress;
            UpdateDetails(firstName, lastName, phone, email, mailingAddress);
        }

        public string FullName => $"{FirstName} {LastName}";

        // The only way to change a customer's information after creation
        public void UpdateDetails(string firstName, string lastName, string phone, string email, Address mailingAddress)
        {
            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            {
                throw new ArgumentException("First and last name are required.");
            }

            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            Phone = phone.Trim();
            Email = email.Trim();
            MailingAddress = mailingAddress ?? throw new ArgumentNullException(nameof(mailingAddress));
        }

        // Any Account subtype can be added because each one "is an" Account
        public void AddAccount(Account account)
        {
            _accounts.Add(account);
        }

        // Removes the account and reports whether it was found
        public bool RemoveAccount(string accountNumber)
        {
            Account? account = FindAccount(accountNumber);
            return account != null && _accounts.Remove(account);
        }

        public Account? FindAccount(string accountNumber)
        {
            return _accounts.FirstOrDefault(a => a.AccountNumber.Equals(accountNumber, StringComparison.OrdinalIgnoreCase));
        }

        public decimal TotalBalance()
        {
            return _accounts.Sum(a => a.Balance);
        }
    }
}
