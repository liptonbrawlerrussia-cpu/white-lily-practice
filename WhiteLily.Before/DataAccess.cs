using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using WhiteLily.Crm;
namespace WhiteLily.Before
{
    public sealed class AuthService
    {
        private string connStr;
        public AuthService(string connectionString) { connStr = connectionString; }
        public bool CheckUser(string login, string pass)
        {
            SqlConnection conn = new SqlConnection(connStr);
            conn.Open();
            string query = "SELECT * FROM Polzovateli WHERE Login = '" + login + "' AND Password = '" + pass + "'";
            SqlCommand cmd = new SqlCommand(query, conn);
            try
            {
                SqlDataReader reader = cmd.ExecuteReader();
                if (reader.HasRows) { return true; }
                else { return false; }
            }
            catch (Exception ex) { }
            return false;
        }
    }
    public sealed class OrderReader
    {
        private readonly string _connectionString;
        public OrderReader(string connectionString) { _connectionString = connectionString; }
        public int LastQueryCount { get; private set; }
        public List<OrderView> GetSpisokZakazovIKlientov(DateTime from, DateTime to)
        {
            var results = new List<OrderView>(); LastQueryCount = 0;
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                var users = new Dictionary<int, string>();
                using (var command = new SqlCommand("SELECT Id, FIO FROM Polzovateli", connection))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    LastQueryCount++;
                    while (reader.Read()) { users.Add(reader.GetInt32(0), reader.GetString(1)); }
                }
                foreach (KeyValuePair<int, string> user in users)
                {
                    using (var command = new SqlCommand("SELECT OrderId, OrderDate, TotalAmount FROM FlowerOrders WHERE UserId = " + user.Key, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        LastQueryCount++;
                        while (reader.Read())
                        {
                            DateTime date = reader.GetDateTime(1);
                            if (date >= from && date < to)
                            { results.Add(new OrderView { OrderId = reader.GetInt32(0), Employee = user.Value, OrderDate = date, TotalAmount = Convert.ToDecimal(reader.GetValue(2)) }); }
                        }
                    }
                }
            }
            return results;
        }
    }
}
