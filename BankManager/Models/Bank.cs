/*
 * Name:    Addison Smith (addsmi1720)
 * Date:    12/06/2026
 * Course:  SDC320L Advanced Object-Oriented Programming Using C# Lab
 * Project: Cedar Ledger Bank Account Manager - Week 4
 *
 * Purpose: Bank is the top-level container for the application. It is
 *          composed of Customers, hands out new customer IDs and account
 *          numbers, and finds customers by ID. At startup the SQLite
 *          repository builds the Bank from the database.
 */

namespace BankManager.Models
{
    public class Bank
    {
        public string Name { get; }

        // COMPOSITION + ACCESS: a Bank "has" Customers. The list is private;
        // new customers come in through the constructor or AddNewCustomer().
        private readonly List<Customer> _customers = new List<Customer>();
        public IReadOnlyList<Customer> Customers => _customers;

        // CONSTRUCTOR 1: an empty bank
        public Bank(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A bank name is required.", nameof(name));
            }
            Name = name;
        }

        // CONSTRUCTOR 2: a bank that starts with existing customers, used by
        // the SQLite repository when it loads the database. Chains to
        // constructor 1.
        public Bank(string name, IEnumerable<Customer> existingCustomers)
            : this(name)
        {
            foreach (Customer customer in existingCustomers)
            {
                AddCustomer(customer);
            }
        }

        // Creates a customer with the next free ID and adds it to the bank
        public Customer AddNewCustomer(string firstName, string lastName, string phone, string email, Address address)
        {
            int nextId = _customers.Count == 0 ? 101 : _customers.Max(c => c.CustomerId) + 1;
            Customer customer = new Customer(nextId, firstName, lastName, phone, email, address);
            AddCustomer(customer);
            return customer;
        }

        // Removes a customer who has no open accounts. Returns false if the
        // customer was not found or still has accounts.
        public bool RemoveCustomer(int customerId)
        {
            Customer? customer = FindCustomer(customerId);
            if (customer == null || customer.Accounts.Count > 0)
            {
                return false;
            }
            return _customers.Remove(customer);
        }

        public Customer? FindCustomer(int customerId)
        {
            return _customers.FirstOrDefault(c => c.CustomerId == customerId);
        }

        // Next unused account number for a prefix, e.g. CHK-100513.
        // Each account type has its own number series.
        public string NextAccountNumber(string prefix)
        {
            int seriesStart = prefix switch
            {
                CheckingAccount.NumberPrefix => 100000,
                SavingsAccount.NumberPrefix => 200000,
                CertificateOfDeposit.NumberPrefix => 300000,
                _ => throw new ArgumentException($"Unknown account prefix {prefix}.")
            };

            int highest = _customers
                .SelectMany(c => c.Accounts)
                .Select(a => a.AccountNumber)
                .Where(n => n.StartsWith(prefix + "-"))
                .Select(n => int.Parse(n.Substring(prefix.Length + 1)))
                .DefaultIfEmpty(seriesStart)
                .Max();

            return $"{prefix}-{highest + 1}";
        }

        // ACCESS: private. Callers can't add a customer with a duplicate ID.
        private void AddCustomer(Customer customer)
        {
            if (FindCustomer(customer.CustomerId) != null)
            {
                throw new InvalidOperationException($"Customer ID {customer.CustomerId} already exists.");
            }
            _customers.Add(customer);
        }
    }
}
