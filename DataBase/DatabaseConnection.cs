using System;
using MySql.Data.MySqlClient;
namespace BillingSystem.Database
{
    public class DatabaseConnection
    {
        private const string SERVER = "192.168.1.29";
        private const string DATABASE = "BillingDB";
        private const string UID = "billing_user";
        private const string PASSWORD = "Admin123!"; // Put the local MySQL root password here
        private static string ConnectionString =>
            $"server={SERVER};database={DATABASE};uid={UID};pwd={PASSWORD};";
        public static MySqlConnection GetConnection()
        {
            return new MySqlConnection(ConnectionString);
        }
        
        public static bool TestConnection()
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}