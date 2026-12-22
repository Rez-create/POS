using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;


namespace POSInventorySystem
{
    public class SalesHelper
    {
        static string cs = ConfigurationManager.ConnectionStrings["POSInventory"].ConnectionString;

        // Admins and managers can review all sales; cashiers are limited to their own.
        public static bool IsPrivileged(object role)
        {
            string r = Convert.ToString(role);
            return r == "Admin" || r == "Manager";
        }

        // owner, admin or manager only
        public static bool CanView(object sessionUserId, object sessionRole, int saleOwnerId)
        {
            return IsPrivileged(sessionRole) || Convert.ToInt32(sessionUserId) == saleOwnerId;
        }

        public static DataTable GetSale(int saleId)
        {
            using (SqlConnection con = new SqlConnection(cs))
            {
                SqlDataAdapter da = new SqlDataAdapter(
                    "select s.SaleId, s.UserId, s.SaleDate, s.TotalAmount, s.PaymentMethod, s.AmountPaid, s.ChangeDue, u.FullName " +
                    "from Sales s left join Users u on u.UserId = s.UserId where s.SaleId = @id", con);
                da.SelectCommand.Parameters.AddWithValue("@id", saleId);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable GetItems(int saleId)
        {
            using (SqlConnection con = new SqlConnection(cs))
            {
                SqlDataAdapter da = new SqlDataAdapter(
                    "select si.SaleItemId, p.Name, si.Quantity, si.UnitPrice, si.Total " +
                    "from SaleItems si join Products p on p.ProductId = si.ProductId where si.SaleId = @id " +
                    "order by si.SaleItemId", con);
                da.SelectCommand.Parameters.AddWithValue("@id", saleId);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }
    }
}