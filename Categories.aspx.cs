
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI.WebControls;
using POSInventorySystem.Helpers;

namespace POSInventorySystem
{
    public partial class Categories : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["POSInventory"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Auth.RequireRole(this, Auth.ProductManagerRoles);
            if (!IsPostBack) BindCategories();
        }

        protected void btnAddCategory_Click(object sender, EventArgs e)
        {
            hfCategoryId.Value = string.Empty;
            txtCategoryName.Text = string.Empty;
            txtDescription.Text = string.Empty;
            pnlCategoryForm.Visible = true;
            lblMessage.Text = string.Empty;
        }

        // Create or update a category while preventing duplicate names within the transaction.
        protected void btnSaveCategory_Click(object sender, EventArgs e)
        {
            Page.Validate("Category");
            if (!Page.IsValid) return;

            string name = txtCategoryName.Text.Trim();
            string description = txtDescription.Text.Trim();
            if (name.Length == 0 || name.Length > 100 || description.Length > 250)
            {
                ShowMessage("Category name is required (up to 100 characters); description is limited to 250 characters.", false);
                return;
            }

            int categoryId;
            bool editing = int.TryParse(hfCategoryId.Value, out categoryId);
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var command = new SqlCommand(
                        "SELECT COUNT(*) FROM dbo.Categories WITH (UPDLOCK, HOLDLOCK) " +
                        "WHERE Name = @Name AND (@CategoryId IS NULL OR CategoryId <> @CategoryId)",
                        connection, transaction))
                    {
                        command.Parameters.Add("@Name", SqlDbType.VarChar, 100).Value = name;
                        command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = editing ? (object)categoryId : DBNull.Value;
                        if (Convert.ToInt32(command.ExecuteScalar()) > 0)
                        {
                            transaction.Rollback();
                            ShowMessage("A category with this name already exists.", false);
                            return;
                        }
                    }

                    if (editing)
                    {
                        using (var command = new SqlCommand(
                            "UPDATE dbo.Categories SET Name = @Name, Description = @Description WHERE CategoryId = @CategoryId",
                            connection, transaction))
                        {
                            AddCategoryParameters(command, name, description);
                            command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;
                            if (command.ExecuteNonQuery() == 0)
                            {
                                transaction.Rollback();
                                ShowMessage("Category was not found.", false);
                                return;
                            }
                        }
                    }
                    else
                    {
                        int newId;
                        using (var command = new SqlCommand(
                            "SELECT ISNULL(MAX(CategoryId), 0) + 1 FROM dbo.Categories WITH (TABLOCKX, HOLDLOCK)",
                            connection, transaction))
                        {
                            newId = Convert.ToInt32(command.ExecuteScalar());
                        }

                        using (var command = new SqlCommand(
                            "INSERT INTO dbo.Categories (CategoryId, Name, Description, IsActive, CreatedAt) " +
                            "VALUES (@CategoryId, @Name, @Description, 1, GETDATE())",
                            connection, transaction))
                        {
                            command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = newId;
                            AddCategoryParameters(command, name, description);
                            command.ExecuteNonQuery();
                        }
                    }

                    transaction.Commit();
                }
            }

            pnlCategoryForm.Visible = false;
            BindCategories();
            ShowMessage(editing ? "Category updated." : "Category added.", true);
        }

        protected void btnCancelCategory_Click(object sender, EventArgs e)
        {
            pnlCategoryForm.Visible = false;
            hfCategoryId.Value = string.Empty;
            txtCategoryName.Text = string.Empty;
            txtDescription.Text = string.Empty;
            lblMessage.Text = string.Empty;
        }

        protected void CategoriesGrid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int categoryId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out categoryId)) return;

            if (e.CommandName == "EditCategory")
            {
                using (var connection = new SqlConnection(ConnectionString))
                using (var command = new SqlCommand(
                    "SELECT Name, Description FROM dbo.Categories WHERE CategoryId = @CategoryId", connection))
                {
                    command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            ShowMessage("Category was not found.", false);
                            return;
                        }
                        hfCategoryId.Value = categoryId.ToString();
                        txtCategoryName.Text = Convert.ToString(reader["Name"]);
                        txtDescription.Text = reader["Description"] == DBNull.Value ? string.Empty : Convert.ToString(reader["Description"]);
                    }
                }

                pnlCategoryForm.Visible = true;
                lblMessage.Text = string.Empty;
                return;
            }

            if (e.CommandName == "DeactivateCategory")
            {
                ExecuteCategoryChange(
                    "UPDATE dbo.Categories SET IsActive = 0 WHERE CategoryId = @CategoryId",
                    categoryId, "Category deactivated.");
            }
            else if (e.CommandName == "ActivateCategory")
            {
                ExecuteCategoryChange(
                    "UPDATE dbo.Categories SET IsActive = 1 WHERE CategoryId = @CategoryId",
                    categoryId, "Category activated.");
            }
            else if (e.CommandName == "DeleteCategory")
            {
                DeleteCategory(categoryId);
            }
        }

        private void BindCategories()
        {
            const string sql =
                "SELECT c.CategoryId, c.Name, c.Description, c.IsActive, c.CreatedAt, " +
                "(SELECT COUNT(*) FROM dbo.Products p WHERE p.CategoryId = c.CategoryId) AS ProductCount " +
                "FROM dbo.Categories c ORDER BY c.CategoryId";

            using (var connection = new SqlConnection(ConnectionString))
            using (var adapter = new SqlDataAdapter(sql, connection))
            {
                var table = new DataTable();
                adapter.Fill(table);
                CategoriesGrid.DataSource = table;
                CategoriesGrid.DataBind();
            }
        }

        private void ExecuteCategoryChange(string sql, int categoryId, string successMessage)
        {
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;
                connection.Open();
                int affectedRows = command.ExecuteNonQuery();
                ShowMessage(affectedRows == 0 ? "Category was not found." : successMessage, affectedRows > 0);
            }

            BindCategories();
        }

        // Keep category references valid by deleting only categories that have no products.
        private void DeleteCategory(int categoryId)
        {
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var command = new SqlCommand(
                        "SELECT COUNT(*) FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE CategoryId = @CategoryId",
                        connection, transaction))
                    {
                        command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;
                        if (Convert.ToInt32(command.ExecuteScalar()) > 0)
                        {
                            transaction.Rollback();
                            ShowMessage("This category has products. Deactivate it instead of deleting it.", false);
                            return;
                        }
                    }

                    using (var command = new SqlCommand(
                        "DELETE FROM dbo.Categories WHERE CategoryId = @CategoryId", connection, transaction))
                    {
                        command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;
                        if (command.ExecuteNonQuery() == 0)
                        {
                            transaction.Rollback();
                            ShowMessage("Category was not found.", false);
                            return;
                        }
                    }

                    transaction.Commit();
                }
            }

            BindCategories();
            ShowMessage("Category deleted.", true);
        }

        private static void AddCategoryParameters(SqlCommand command, string name, string description)
        {
            command.Parameters.Add("@Name", SqlDbType.VarChar, 100).Value = name;
            command.Parameters.Add("@Description", SqlDbType.VarChar, 250).Value =
                description.Length == 0 ? (object)DBNull.Value : description;
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(text);
            lblMessage.ForeColor = success ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        }
    }
}
