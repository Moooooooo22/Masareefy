using System;
using System.Threading.Tasks;
using Masareefy.Helpers;

namespace Masareefy.Networking
{
    // Optional application connection. No financial details are broadcast.
    public static class AppNetwork
    {
        public static ExpenseNotificationClient Client { get; } = new ExpenseNotificationClient();
        public static async Task NotifyExpenseAddedAsync(string userName)
        {
            if (!Client.IsConnected) return;
            try { await Client.SendAsync("EXPENSE_ADDED | " + userName + " | A new expense was saved."); }
            catch (Exception ex) { ErrorLog.Write("Expense notification", ex); }
        }
    }
}
