using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using POSInventorySystem.Helpers;

namespace POSInventorySystem
{
    public partial class Users : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["POSInventory"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Auth.RequireRole(this, "Admin");
            if (!IsPostBack) BindUsers();
        }

        protected void btnCreateUser_Click(object sender, EventArgs e)
        {
            Page.Validate("CreateUser");
            if (!Page.IsValid) return;

            string fullName = txtFullName.Text.Trim();
            string username = txtUsername.Text.Trim();
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;
            string role = ddlNewRole.SelectedValue;

            if (fullName.Length == 0 || fullName.Length > 100 || username.Length == 0 || username.Length > 50 ||
                email.Length == 0 || email.Length > 100 || password.Length < 8 || password.Length > 128 || !IsAllowedRole(role))
            {
                ShowMessage("Check the user details and try again.", false);
                return;
            }

            try
            {
                using (var connection = new SqlConnection(ConnectionString))
                {
                    connection.Open();
                    using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                    {
                        using (var command = new SqlCommand(
                            "SELECT COUNT(*) FROM dbo.Users WITH (TABLOCKX, HOLDLOCK) WHERE Username = @Username OR Email = @Email",
                            connection, transaction))
                        {
                            command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = username;
                            command.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
                            if (Convert.ToInt32(command.ExecuteScalar()) > 0)
                            {
                                transaction.Rollback();
                                ShowMessage("That username or email is already in use.", false);
                                return;
                            }
                        }

                        int userId;
                        using (var command = new SqlCommand(
                            "SELECT ISNULL(MAX(UserId), 0) + 1 FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)",
                            connection, transaction))
                        {
                            userId = Convert.ToInt32(command.ExecuteScalar());
                        }

                        using (var command = new SqlCommand(
                            "INSERT INTO dbo.Users (UserId, FullName, Username, Email, Password, Role, IsActive, CreatedAt) " +
                            "VALUES (@UserId, @FullName, @Username, @Email, @Password, @Role, 1, GETDATE())",
                            connection, transaction))
                        {
                            command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                            command.Parameters.Add("@FullName", SqlDbType.VarChar, 100).Value = fullName;
                            command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = username;
                            command.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
                            command.Parameters.Add("@Password", SqlDbType.VarChar, 256).Value = PasswordHasher.HashPassword(password);
                            command.Parameters.Add("@Role", SqlDbType.VarChar, 20).Value = role;
                            command.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                }

                txtFullName.Text = string.Empty;
                txtUsername.Text = string.Empty;
                txtEmail.Text = string.Empty;
                txtPassword.Text = string.Empty;
                ShowMessage("User created.", true);
                BindUsers();
            }
            catch (SqlException ex)
            {
                ShowMessage("Could not create the user: " + ex.Message, false);
            }
        }

        protected void gvUsers_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int userId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out userId)) return;

            try
            {
                if (e.CommandName == "ChangeRole")
                {
                    GridViewRow row = (GridViewRow)((Control)e.CommandSource).NamingContainer;
                    DropDownList roleList = (DropDownList)row.FindControl("ddlRole");
                    ChangeRole(userId, roleList.SelectedValue);
                }
                else if (e.CommandName == "DeactivateUser")
                {
                    SetUserActive(userId, false);
                }
                else if (e.CommandName == "ActivateUser")
                {
                    SetUserActive(userId, true);
                }

                BindUsers();
            }
            catch (SqlException ex)
            {
                ShowMessage("Could not update the user: " + ex.Message, false);
            }
            catch (InvalidOperationException ex)
            {
                ShowMessage(ex.Message, false);
            }
        }

        private void ChangeRole(int userId, string newRole)
        {
            if (!IsAllowedRole(newRole)) throw new InvalidOperationException("Select a valid role.");

            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    string currentRole;
                    bool isActive;
                    using (var command = new SqlCommand(
                        "SELECT Role, IsActive FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserId = @UserId",
                        connection, transaction))
                    {
                        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (!reader.Read()) throw new InvalidOperationException("User was not found.");
                            currentRole = Convert.ToString(reader["Role"]);
                            isActive = Convert.ToBoolean(reader["IsActive"]);
                        }
                    }

                    if (isActive && currentRole == "Admin" && newRole != "Admin" && CountActiveAdmins(connection, transaction) <= 1)
                        throw new InvalidOperationException("At least one active administrator must remain.");

                    using (var command = new SqlCommand(
                        "UPDATE dbo.Users SET Role = @Role WHERE UserId = @UserId", connection, transaction))
                    {
                        command.Parameters.Add("@Role", SqlDbType.VarChar, 20).Value = newRole;
                        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                        command.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
            }

            ShowMessage("User role updated.", true);
        }

        private void SetUserActive(int userId, bool isActive)
        {
            if (!isActive && Auth.CurrentUserId == userId)
                throw new InvalidOperationException("You cannot deactivate your own account.");

            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    string role;
                    bool currentlyActive;
                    using (var command = new SqlCommand(
                        "SELECT Role, IsActive FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserId = @UserId",
                        connection, transaction))
                    {
                        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (!reader.Read()) throw new InvalidOperationException("User was not found.");
                            role = Convert.ToString(reader["Role"]);
                            currentlyActive = Convert.ToBoolean(reader["IsActive"]);
                        }
                    }

                    if (currentlyActive == isActive)
                    {
                        transaction.Commit();
                        ShowMessage(isActive ? "User is already active." : "User is already inactive.", true);
                        return;
                    }

                    if (!isActive && role == "Admin" && CountActiveAdmins(connection, transaction) <= 1)
                        throw new InvalidOperationException("At least one active administrator must remain.");

                    using (var command = new SqlCommand(
                        "UPDATE dbo.Users SET IsActive = @IsActive WHERE UserId = @UserId", connection, transaction))
                    {
                        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive;
                        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                        command.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
            }

            ShowMessage(isActive ? "User activated." : "User deactivated.", true);
        }

        // Call within the role/status transaction so the last-admin check cannot race another administrator change.
        private static int CountActiveAdmins(SqlConnection connection, SqlTransaction transaction)
        {
            using (var command = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE Role = 'Admin' AND IsActive = 1",
                connection, transaction))
            {
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private void BindUsers()
        {
            using (var connection = new SqlConnection(ConnectionString))
            using (var adapter = new SqlDataAdapter(
                "SELECT UserId, FullName, Username, Email, Role, IsActive, CreatedAt FROM dbo.Users ORDER BY UserId", connection))
            {
                var users = new DataTable();
                adapter.Fill(users);
                gvUsers.DataSource = users;
                gvUsers.DataBind();
            }
        }

        private static bool IsAllowedRole(string role)
        {
            return role == "Admin" || role == "Manager" || role == "Cashier";
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(text);
            lblMessage.ForeColor = success ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        }
    }
}
