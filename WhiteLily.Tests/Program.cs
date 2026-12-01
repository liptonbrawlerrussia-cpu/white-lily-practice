using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using WhiteLily.Crm;
using WhiteLily.InventoryModule;

namespace WhiteLily.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;
        private static readonly List<string> _lines = new List<string>();
        private const string BeforeConnection = @"Data Source=(localdb)\PracticePM03;Initial Catalog=WhiteLily_CRM_Defective;Integrated Security=True;Connect Timeout=10";
        private const string AfterConnection = @"Data Source=(localdb)\PracticePM03;Initial Catalog=WhiteLily_CRM_Reviewed;Integrated Security=True;Connect Timeout=10";
        [STAThread]
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Run("Inventory receive and issue", TestInventory);
            Run("Inventory failures are atomic", TestInventoryFailures);
            Run("Five inventory classes and repository abstraction", TestArchitecture);
            Run("Discount boundary values and decimal rounding", TestPricing);
            Run("Original discount defect reproduced", TestOriginalPricing);
            Run("Monthly report expected values", TestReport);
            Run("Monthly report preserved on 100 randomized inputs", TestReportEquivalence);
            Run("Password hash verification and individual salt", TestPasswordHash);
            Run("MainForm validates before querying", TestUiValidation);
            Run("MainForm handles database failure", TestUiFailure);
            Run("MainForm controls fit minimum size", TestUiLayout);
            if (args.Contains("--database"))
            {
                Run("SQL injection before succeeds and after is blocked", TestSqlInjection);
                Run("Authentication valid, wrong, blank and overlength", TestAuthentication);
                Run("SQL parameters preserve apostrophe, hyphens and semicolon", TestSpecialCharacters);
                Run("N+1 and JOIN return equal order ids and amounts", TestJoin);
                Run("Stored procedure updates status and writes audit", TestProcedure);
                Run("Stored procedure rejects missing order", TestMissingOrder);
            }

            string summary = "PASSED=" + _passed + "; FAILED=" + _failed;
            Console.WriteLine(summary);
            _lines.Add(summary);
            int outIndex = Array.IndexOf(args, "--output");
            if (outIndex >= 0 && outIndex + 1 < args.Length)
            {
                File.WriteAllLines(args[outIndex + 1], _lines, Encoding.UTF8);
            }

            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                string line = "PASS | " + name;
                Console.WriteLine(line);
                _lines.Add(line);
            }
            catch (Exception error)
            {
                _failed++;
                string line = "FAIL | " + name + " | " + error;
                Console.WriteLine(line);
                _lines.Add(line);
            }
        }

        private static void Equal<T>(T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception("Expected " + expected + "; actual " + actual);
            }
        }

        private static void Throws<T>(Action action)
            where T : Exception
        {
            try
            {
                action();
            }
            catch (T)
            {
                return;
            }

            throw new Exception("Expected exception " + typeof(T).Name);
        }

        private static void TestInventory()
        {
            var repository = new InventoryRepository();
            repository.Add(new InventoryItem("A1", "Роза", 10));
            var service = new InventoryService(repository);
            service.Apply(new StockMovement("a1", 5));
            service.Apply(new StockMovement("A1", -3));
            Equal(12, repository.Find("A1").Quantity);
            Equal(12, new InventoryReport(repository).GetTotalQuantity());
        }

        private static void TestInventoryFailures()
        {
            var repository = new InventoryRepository();
            repository.Add(new InventoryItem("A1", "Роза", 2));
            var service = new InventoryService(repository);
            Throws<InvalidOperationException>(() => service.Apply(new StockMovement("A1", -3)));
            Equal(2, repository.Find("A1").Quantity);
            Throws<InvalidOperationException>(() => repository.Add(new InventoryItem("a1", "Дубль", 1)));
            Throws<KeyNotFoundException>(() => service.Apply(new StockMovement("missing", 1)));
            Throws<ArgumentOutOfRangeException>(() => new InventoryItem("X", "X", -1));
            Throws<ArgumentException>(() => new InventoryItem(" ", "X", 0));
        }

        private static void TestArchitecture()
        {
            Type[] types = typeof(InventoryService).Assembly.GetTypes().Where(type => type.Namespace == "WhiteLily.InventoryModule").ToArray();
            Equal(5, types.Count(type => type.IsClass && !type.Name.Contains("<>")));
            Equal(true, typeof(IInventoryRepository).IsAssignableFrom(typeof(InventoryRepository)));
            Equal(typeof(IInventoryRepository), typeof(InventoryService).GetConstructors()[0].GetParameters()[0].ParameterType);
        }

        private static void TestPricing()
        {
            var calculator = new PricingCalculator();
            decimal[, ] cases = {{0m, 0m}, {1999.99m, 1999.99m}, {2000m, 1900m}, {2000.10m, 1900.10m}, {4999.99m, 4749.99m}, {5000m, 4500m}, {5000.01m, 4500.01m}};
            for (int index = 0; index < cases.GetLength(0); index++)
            {
                Equal(cases[index, 1], calculator.Calculate(cases[index, 0]));
            }

            Throws<ArgumentOutOfRangeException>(() => calculator.Calculate(-0.01m));
        }

        private static void TestOriginalPricing()
        {
            var calculator = new WhiteLily.Before.PricingCalculator();
            Equal(2000d, calculator.Calculate(2000d));
            Equal(4750d, calculator.Calculate(5000d));
        }

        private static List<OrderRecord> SampleOrders()
        {
            return new List<OrderRecord>{new OrderRecord{OrderDate = new DateTime(2026, 12, 1), TotalAmount = 100m, Status = "New"}, new OrderRecord{OrderDate = new DateTime(2026, 12, 31, 23, 59, 59), TotalAmount = 200m, Status = "COMPLETED"}, new OrderRecord{OrderDate = new DateTime(2026, 12, 2), TotalAmount = 50m, Status = "Cancelled"}, new OrderRecord{OrderDate = new DateTime(2026, 12, 3), TotalAmount = 0m, Status = null}, new OrderRecord{OrderDate = new DateTime(2027, 1, 1), TotalAmount = 900m, Status = "New"}, new OrderRecord{OrderDate = new DateTime(2026, 12, 4), TotalAmount = -10m, Status = "New"}, null};
        }

        private static void TestReport()
        {
            MonthlyReport report = new ReportGenerator(SampleOrders(), 2026, 12).BuildMonthly();
            Equal("count=4; total=350.00; new=1; completed=1; cancelled=1; other=1", report.ToString());
            Equal(0, new ReportGenerator(new OrderRecord[0], 2026, 12).BuildMonthly().Count);
            Throws<ArgumentOutOfRangeException>(() => new ReportGenerator(SampleOrders(), 2026, 13));
        }

        private static void TestReportEquivalence()
        {
            var random = new Random(421);
            string[] statuses = {"New", "nEW", "Completed", "COMPLETED", "Cancelled", "cancelled", null, "Pending"};
            for (int round = 0; round < 100; round++)
            {
                var orders = new List<OrderRecord>();
                for (int index = 0; index < 60; index++)
                {
                    orders.Add(new OrderRecord{OrderDate = new DateTime(2025, 1, 1).AddDays(random.Next(1095)), TotalAmount = random.Next(-100, 10000) / 100m, Status = statuses[random.Next(statuses.Length)]});
                }

                orders.Add(null);
                Equal(new WhiteLily.Before.ReportGenerator(orders, 2026, 12).BuildMonthly().ToString(), new ReportGenerator(orders, 2026, 12).BuildMonthly().ToString());
            }
        }

        private static void TestPasswordHash()
        {
            byte[] salt = Enumerable.Range(1, 16).Select(index => (byte)index).ToArray();
            byte[] hash = PasswordHasher.Hash("demo", salt, 100000);
            Equal(true, PasswordHasher.Verify("demo", salt, 100000, hash));
            Equal(false, PasswordHasher.Verify("wrong", salt, 100000, hash));
            salt[0]++;
            Equal(false, hash.SequenceEqual(PasswordHasher.Hash("demo", salt, 100000)));
        }

        private static Control ControlByName(Form form, string name)
        {
            return form.Controls.Find(name, true).Single();
        }

        private static void TestUiValidation()
        {
            var fake = new FakeGateway();
            using (var form = new WhiteLily.App.MainForm(fake, fake))
            {
                typeof(WhiteLily.App.MainForm).GetMethod("SignInClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(form, new object[]{null, EventArgs.Empty});
                Equal(0, fake.Calls);
                Equal("Заполните логин и пароль.", ControlByName(form, "StatusLabel").Text);
            }
        }

        private static void TestUiFailure()
        {
            var fake = new FakeGateway{Fail = true};
            using (var form = new WhiteLily.App.MainForm(fake, fake))
            {
                ControlByName(form, "LoginInput").Text = "admin";
                ControlByName(form, "PasswordInput").Text = "demo";
                typeof(WhiteLily.App.MainForm).GetMethod("SignInClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(form, new object[]{null, EventArgs.Empty});
                Equal(1, fake.Calls);
                Equal(true, ControlByName(form, "StatusLabel").Text.StartsWith("База данных недоступна."));
            }
        }

        private static void TestUiLayout()
        {
            var fake = new FakeGateway();
            using (var form = new WhiteLily.App.MainForm(fake, fake))
            {
                form.Size = form.MinimumSize;
                form.CreateControl();
                form.PerformLayout();
                foreach (string name in new[]{"LoginInput", "PasswordInput", "SignInButton", "LoadOrdersButton", "OrdersGrid"})
                {
                    Control control = ControlByName(form, name);
                    Equal(true, control.Width > 0 && control.Height > 0 && control.Right <= control.Parent.ClientSize.Width);
                }
            }
        }

        private static void TestSqlInjection()
        {
            Equal(true, new WhiteLily.Before.AuthService(BeforeConnection).CheckUser("admin' OR 1=1 --", "wrong"));
            Equal(false, new AuthService(AfterConnection).CheckUser("admin' OR 1=1 --", "wrong"));
        }

        private static void TestAuthentication()
        {
            var auth = new AuthService(AfterConnection);
            Equal(true, new WhiteLily.Before.AuthService(BeforeConnection).CheckUser("admin", "admin123"));
            Equal(false, new WhiteLily.Before.AuthService(BeforeConnection).CheckUser("admin", "wrong"));
            Equal(false, auth.CheckUser("admin", ""));
            Equal(false, auth.CheckUser("admin", null));
            Equal(true, auth.CheckUser("admin", "admin123"));
            Equal(false, auth.CheckUser("admin", "wrong"));
            Equal(false, auth.CheckUser("", "admin123"));
            Equal(false, auth.CheckUser(new string ('x', 51), "demo"));
            Equal(false, auth.CheckUser(null, "demo"));
        }

        private static void TestSpecialCharacters()
        {
            var auth = new AuthService(AfterConnection);
            foreach (string login in new[]{"O'Brien", "two--dash", "semi;colon"})
            {
                Equal(true, auth.CheckUser(login, "demo123"));
                Equal(false, auth.CheckUser(login, "bad'-- ;"));
            }
        }

        private static void TestJoin()
        {
            var before = new WhiteLily.Before.OrderReader(BeforeConnection);
            var after = new SqlOrderRepository(AfterConnection);
            DateTime from = new DateTime(2026, 1, 1), to = new DateTime(2027, 1, 1);
            string[] oldRows = before.GetSpisokZakazovIKlientov(from, to).OrderBy(order => order.OrderId).Select(order => order.OrderId + ":" + order.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture)).ToArray();
            string[] newRows = after.GetOrdersWithUsers(from, to).Select(order => order.OrderId + ":" + order.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture)).ToArray();
            Equal(true, oldRows.SequenceEqual(newRows));
            Equal(true, before.LastQueryCount > 1);
            Equal(1, after.LastQueryCount);
            string result = "N+1 queries=" + before.LastQueryCount + "; JOIN queries=" + after.LastQueryCount + "; equal rows=" + newRows.Length;
            Console.WriteLine(result);
            _lines.Add(result);
        }

        private static void TestProcedure()
        {
            using (var connection = new SqlConnection(AfterConnection))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                    using (var command = new SqlCommand("EXEC dbo.sp_UpdateOrderStatus @oId=1,@newStatus=N'New'; SELECT COUNT(*) FROM dbo.FlowerOrders o INNER JOIN dbo.AuditLog a ON a.OrderId=o.OrderId WHERE o.OrderId=1 AND o.Status=N'New';", connection, transaction))
                    {
                        Equal(true, Convert.ToInt32(command.ExecuteScalar()) >= 1);
                        transaction.Rollback();
                    }
            }
        }

        private static void TestMissingOrder()
        {
            using (var connection = new SqlConnection(AfterConnection))
                using (var command = new SqlCommand("EXEC dbo.sp_UpdateOrderStatus @oId=-1,@newStatus=N'Completed';", connection))
                {
                    connection.Open();
                    Throws<SqlException>(() => command.ExecuteNonQuery());
                }
        }
    }

    internal sealed class FakeGateway : IAuthService, IOrderReader
    {
        public int Calls { get; private set; }

        public bool Fail { get; set; }

        public bool CheckUser(string login, string pass)
        {
            Calls++;
            if (Fail)
            {
                throw new InvalidOperationException("Test database unavailable");
            }

            return false;
        }

        public IReadOnlyList<OrderView> GetOrdersWithUsers(DateTime from, DateTime to)
        {
            return new OrderView[0];
        }
    }
}
