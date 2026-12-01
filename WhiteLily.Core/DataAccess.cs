using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;

namespace WhiteLily.Crm
{
    public interface IAuthService
    {
        bool CheckUser(string login, string pass);
    }

    public interface IOrderReader
    {
        IReadOnlyList<OrderView> GetOrdersWithUsers(DateTime from, DateTime to);
    }

    public static class PasswordHasher
    {
        public const int DefaultIterations = 100000;
        public static byte[] Hash(string password, byte[] salt, int iterations)
        {
            if (password == null)
            {
                throw new ArgumentNullException(nameof(password));
            }

            if (salt == null || salt.Length < 16)
            {
                throw new ArgumentException("Недостаточная длина соли.", nameof(salt));
            }

            if (iterations < DefaultIterations)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations));
            }

            using (var algorithm = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return algorithm.GetBytes(32);
            }
        }

        public static bool Verify(string password, byte[] salt, int iterations, byte[] expected)
        {
            byte[] actual = Hash(password, salt, iterations);
            if (expected == null || actual.Length != expected.Length)
            {
                return false;
            }

            int difference = 0;
            for (int index = 0; index < actual.Length; index++)
            {
                difference |= actual[index] ^ expected[index];
            }

            return difference == 0;
        }
    }

    public sealed class AuthService : IAuthService
    {
        private readonly string _connectionString;
        public AuthService(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public bool CheckUser(string login, string pass)
        {
            if (string.IsNullOrWhiteSpace(login) || login.Length > 50 || string.IsNullOrEmpty(pass))
            {
                return false;
            }

            const string query = "SELECT PasswordHash, PasswordSalt, PasswordIterations FROM dbo.Polzovateli WHERE Login = @login";
            using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@login", SqlDbType.NVarChar, 50).Value = login;
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader(CommandBehavior.SingleRow))
                    {
                        if (!reader.Read())
                        {
                            return false;
                        }

                        return PasswordHasher.Verify(pass, (byte[])reader["PasswordSalt"], (int)reader["PasswordIterations"], (byte[])reader["PasswordHash"]);
                    }
                }
        }
    }

    public sealed class SqlOrderRepository : IOrderReader
    {
        private readonly string _connectionString;
        private readonly PricingCalculator _pricing = new PricingCalculator();
        public SqlOrderRepository(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public int LastQueryCount { get; private set; }

        public IReadOnlyList<OrderView> GetOrdersWithUsers(DateTime from, DateTime to)
        {
            if (from >= to)
            {
                throw new ArgumentException("Неверный интервал дат.");
            }

            const string query = "SELECT o.OrderId, u.FIO, o.OrderDate, o.TotalAmount FROM dbo.FlowerOrders AS o INNER JOIN dbo.Polzovateli AS u ON u.Id = o.UserId WHERE o.OrderDate >= @from AND o.OrderDate < @to ORDER BY o.OrderId";
            var results = new List<OrderView>();
            LastQueryCount = 0;
            using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@from", SqlDbType.DateTime2).Value = from;
                    command.Parameters.Add("@to", SqlDbType.DateTime2).Value = to;
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        LastQueryCount++;
                        while (reader.Read())
                        {
                            decimal amount = reader.GetDecimal(3);
                            results.Add(new OrderView{OrderId = reader.GetInt32(0), Employee = reader.GetString(1), OrderDate = reader.GetDateTime(2), TotalAmount = amount, AmountToPay = _pricing.Calculate(amount)});
                        }
                    }
                }

            return results;
        }
    }
}
