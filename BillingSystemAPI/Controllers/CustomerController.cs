
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using System.Runtime.InteropServices;

namespace BillingSystemAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CustomerController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public CustomerController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult GetCustomers()
        {
            var customers = new List<object>();

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string query = @"SELECT CustomerID, FullName,
                                 Address, ContactNumber, Email,
                                 Balance, Status
                                 FROM Customers";

                using (var cmd = new MySqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        customers.Add(new
                        {
                            CustomerID = reader["CustomerID"],
                            FullName = reader["FullName"],
                            Address = reader["Address"],
                            ContactNumber = reader["ContactNumber"],
                            Email = reader["Email"],
                            Balance = reader["Balance"],
                            Status = reader["Status"]
                        });
                    }
                }
            }

            return Ok(customers);
        }
    }
}
