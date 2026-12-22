using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using POSInventorySystem.Helpers;

namespace POSInventorySystem
{
    public partial class Sales : Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["POSInventory"].ConnectionString; }
        }

        private string SortExpression
        {
            get { return ViewState["SalesSortExpression"] as string ?? "SaleId"; }
            set { ViewState["SalesSortExpression"] = value; }
        }

        private string SortDirection
        {
            get { return ViewState["SalesSortDirection"] as string ?? "ASC"; }
            set { ViewState["SalesSortDirection"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Auth.RequireLogin(this);
            if (!IsPostBack) LoadSales();
        }

        // Validate filters before querying and keep every role limited to its permitted sales.
        private DataTable GetFilteredSales()
        {
            DateTime fromDate = DateTime.MinValue;
            DateTime toDate = DateTime.MinValue;
            bool hasFromDate = !string.IsNullOrWhiteSpace(txtFromDate.Text);
            bool hasToDate = !string.IsNullOrWhiteSpace(txtToDate.Text);

            if (hasFromDate && !DateTime.TryParseExact(txtFromDate.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fromDate))
            {
                ShowMessage("Enter a valid start date.");
                return null;
            }
            if (hasToDate && !DateTime.TryParseExact(txtToDate.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out toDate))
            {
                ShowMessage("Enter a valid end date.");
                return null;
            }
            if (hasFromDate && hasToDate && toDate.Date < fromDate.Date)
            {
                ShowMessage("The end date must be on or after the start date.");
                return null;
            }
            if (hasToDate && toDate.Date == DateTime.MaxValue.Date)
            {
                ShowMessage("Choose an end date before 31 December 9999.");
                return null;
            }

            const string sql =
                "SELECT s.SaleId, s.UserId, u.FullName AS CashierName, s.SaleDate, s.TotalAmount, " +
                "s.PaymentMethod, s.AmountPaid, s.ChangeDue " +
                "FROM dbo.Sales s LEFT JOIN dbo.Users u ON u.UserId = s.UserId " +
                "WHERE (@FromDate IS NULL OR s.SaleDate >= @FromDate) " +
                "AND (@ToDate IS NULL OR s.SaleDate < @ToDate) " +
                "AND (@PaymentMethod = '' OR s.PaymentMethod = @PaymentMethod) " +
                "AND (@IsPrivileged = 1 OR s.UserId = @UserId)";

            try
            {
                using (var connection = new SqlConnection(ConnectionString))
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = hasFromDate ? (object)fromDate.Date : DBNull.Value;
                    command.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = hasToDate ? (object)toDate.Date.AddDays(1) : DBNull.Value;
                    command.Parameters.Add("@PaymentMethod", SqlDbType.VarChar, 30).Value = ddlPaymentFilter.SelectedValue;
                    bool isPrivileged = SalesHelper.IsPrivileged(Session["Role"]);
                    command.Parameters.Add("@IsPrivileged", SqlDbType.Bit).Value = isPrivileged;
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = Auth.CurrentUserId.Value;

                    var table = new DataTable();
                    using (var adapter = new SqlDataAdapter(command)) adapter.Fill(table);
                    return table;
                }
            }
            catch (SqlException)
            {
                ShowMessage("Sales report could not be loaded. Please try again.");
                return null;
            }
        }

        private void LoadSales()
        {
            DataTable table = GetFilteredSales();
            if (table == null) return;

            DataView view = table.DefaultView;
            view.Sort = SortExpression + " " + SortDirection;
            gvSales.DataSource = view;
            gvSales.DataBind();
            lblMessage.Text = string.Empty;
        }

        protected void btnExportCsv_Click(object sender, EventArgs e)
        {
            DataTable table = GetFilteredSales();
            if (table == null) return;

            DataView view = table.DefaultView;
            view.Sort = SortExpression + " " + SortDirection;

            var csv = new StringBuilder();
            csv.AppendLine("Sale #,Cashier,Date,Total (KSh),Payment,Paid (KSh),Change (KSh)");
            foreach (DataRow row in view.ToTable().Rows)
            {
                csv.Append(CsvField(Convert.ToInt32(row["SaleId"]).ToString(CultureInfo.InvariantCulture), false)).Append(',');
                csv.Append(CsvField(Convert.ToString(row["CashierName"], CultureInfo.InvariantCulture), true)).Append(',');
                csv.Append(CsvField(Convert.ToDateTime(row["SaleDate"]).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), false)).Append(',');
                csv.Append(CsvField(Convert.ToDecimal(row["TotalAmount"]).ToString("0.00", CultureInfo.InvariantCulture), false)).Append(',');
                csv.Append(CsvField(Convert.ToString(row["PaymentMethod"], CultureInfo.InvariantCulture), true)).Append(',');
                csv.Append(CsvField(Convert.ToDecimal(row["AmountPaid"]).ToString("0.00", CultureInfo.InvariantCulture), false)).Append(',');
                csv.Append(CsvField(Convert.ToDecimal(row["ChangeDue"]).ToString("0.00", CultureInfo.InvariantCulture), false)).AppendLine();
            }

            Response.Clear();
            Response.ContentType = "text/csv";
            Response.ContentEncoding = Encoding.UTF8;
            Response.AddHeader("Content-Disposition", "attachment; filename=sales-report-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv");
            Response.BinaryWrite(Encoding.UTF8.GetPreamble());
            Response.Write(csv.ToString());
            Response.Flush();
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        private static string CsvField(string value, bool protectFormula)
        {
            value = value ?? string.Empty;
            if (protectFormula)
            {
                int firstCharacter = 0;
                while (firstCharacter < value.Length && char.IsWhiteSpace(value[firstCharacter])) firstCharacter++;
                if (firstCharacter < value.Length && "=+-@".IndexOf(value[firstCharacter]) >= 0)
                    value = "'" + value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        protected void btnApplyFilter_Click(object sender, EventArgs e)
        {
            gvSales.PageIndex = 0;
            LoadSales();
        }

        protected void btnClearFilter_Click(object sender, EventArgs e)
        {
            txtFromDate.Text = string.Empty;
            txtToDate.Text = string.Empty;
            ddlPaymentFilter.SelectedIndex = 0;
            gvSales.PageIndex = 0;
            LoadSales();
        }

        protected void gvSales_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvSales.PageIndex = e.NewPageIndex;
            LoadSales();
        }

        protected void gvSales_Sorting(object sender, GridViewSortEventArgs e)
        {
            string[] sortableColumns = { "SaleId", "CashierName", "SaleDate", "TotalAmount", "PaymentMethod", "AmountPaid", "ChangeDue" };
            if (Array.IndexOf(sortableColumns, e.SortExpression) < 0) return;

            SortDirection = SortExpression == e.SortExpression && SortDirection == "ASC" ? "DESC" : "ASC";
            SortExpression = e.SortExpression;
            gvSales.PageIndex = 0;
            LoadSales();
        }

        private void ShowMessage(string text)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(text);
        }
    }
}