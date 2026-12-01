using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace POSInventorySystem
{
    public partial class _Default : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                string connectionString =
                    ConfigurationManager.ConnectionStrings["POSInventory"].ConnectionString;

                using (var connection = new SqlConnection(connectionString))
                {
                    var categories = new SqlDataAdapter(
                        "SELECT CategoryId, Name, Description, IsActive, CreatedAt " +
                        "FROM dbo.Categories ORDER BY Name",
                        connection);

                    var categoryTable = new DataTable();
                    categories.Fill(categoryTable);
                    CategoriesGrid.DataSource = categoryTable;
                    CategoriesGrid.DataBind();

                    var products = new SqlDataAdapter(
                        "SELECT ProductId, SKU, Name, UnitPrice, QuantityInStock " +
                        "FROM dbo.Products ORDER BY Name",
                        connection);

                    var productTable = new DataTable();
                    products.Fill(productTable);
                    ProductsGrid.DataSource = productTable;
                    ProductsGrid.DataBind();
                }
            }
        }
    }
}