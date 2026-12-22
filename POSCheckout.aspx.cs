using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace POSInventorySystem
{
    public partial class POSCheckout : System.Web.UI.Page
    {
        string cs = ConfigurationManager.ConnectionStrings["POSInventory"].ConnectionString;
        const decimal TaxRate = 0.16m;   // 16%

        // The cart lives in Session across postbacks; Subtotal is a calculated DataTable column.
        DataTable Cart
        {
            get
            {
                if (Session["Cart"] == null)
                {
                    DataTable dt = new DataTable();
                    dt.Columns.Add("ProductId", typeof(int));
                    dt.Columns.Add("Name", typeof(string));
                    dt.Columns.Add("UnitPrice", typeof(decimal));
                    dt.Columns.Add("Quantity", typeof(int));
                    dt.Columns.Add("Subtotal", typeof(decimal), "UnitPrice * Quantity");
                    Session["Cart"] = dt;
                }
                return (DataTable)Session["Cart"];
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            

            if (Session["UserId"] == null) { Response.Redirect("~/Login.aspx"); return; }
            if (!IsPostBack)
            {
                LoadProducts("");
                BindCart();
            }
        }

        void ShowError(string msg)
        {
            lblMessage.ForeColor = System.Drawing.Color.Red;
            lblMessage.Text = HttpUtility.HtmlEncode(msg);
        }

        // product search
        void LoadProducts(string term)
        {
            using (SqlConnection con = new SqlConnection(cs))
            {
                SqlDataAdapter da = new SqlDataAdapter(
                    "select ProductId, SKU, Name, UnitPrice, QuantityInStock from Products " +
                    "where IsActive = 1 and QuantityInStock > 0 and (Name like @t or SKU like @t) order by ProductId", con);
                da.SelectCommand.Parameters.AddWithValue("@t", "%" + term + "%");
                DataTable dt = new DataTable();
                da.Fill(dt);
                gvProducts.DataSource = dt;
                gvProducts.DataBind();
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            LoadProducts(txtSearch.Text.Trim());
        }

        //  add to cart
        protected void gvProducts_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "AddToCart") { return; }
            int row = Convert.ToInt32(e.CommandArgument);
            int id = Convert.ToInt32(gvProducts.DataKeys[row].Value);

            DataRow[] existing = Cart.Select("ProductId = " + id);
            int inCart = existing.Length > 0 ? Convert.ToInt32(existing[0]["Quantity"]) : 0;

            using (SqlConnection con = new SqlConnection(cs))
            {
                SqlCommand cmd = new SqlCommand(
                    "select Name, UnitPrice, QuantityInStock from Products where ProductId = @id and IsActive = 1", con);
                cmd.Parameters.AddWithValue("@id", id);
                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();
                if (!dr.Read()) { ShowError("Product not found."); return; }

                int stock = Convert.ToInt32(dr["QuantityInStock"]);
                if (inCart + 1 > stock) { ShowError("Not enough stock for " + dr["Name"] + "."); return; }

                if (existing.Length > 0) { existing[0]["Quantity"] = inCart + 1; }
                else { Cart.Rows.Add(id, dr["Name"].ToString(), Convert.ToDecimal(dr["UnitPrice"]), 1); }
            }
            lblMessage.Text = "";
            BindCart();
        }

        //  cart: + / - / remove / clear
        bool HasStock(int productId, int wanted)
        {
            using (SqlConnection con = new SqlConnection(cs))
            {
                SqlCommand cmd = new SqlCommand("select QuantityInStock from Products where ProductId = @id", con);
                cmd.Parameters.AddWithValue("@id", productId);
                con.Open();
                object o = cmd.ExecuteScalar();
                return o != null && Convert.ToInt32(o) >= wanted;
            }
        }

        protected void gvCart_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int row = Convert.ToInt32(e.CommandArgument);
            int id = Convert.ToInt32(gvCart.DataKeys[row].Value);
            DataRow[] matchingRows = Cart.Select("ProductId = " + id);
            if (matchingRows.Length == 0) return;

            DataRow r = matchingRows[0];
            int qty = Convert.ToInt32(r["Quantity"]);

            if (e.CommandName == "Remove")
            {
                r.Delete();
                Cart.AcceptChanges();
            }
            else if (e.CommandName == "Dec")
            {
                if (qty - 1 <= 0) { r.Delete(); Cart.AcceptChanges(); }
                else { r["Quantity"] = qty - 1; }
            }
            else if (e.CommandName == "Inc")
            {
                if (!HasStock(id, qty + 1)) { ShowError("Not enough stock."); return; }
                r["Quantity"] = qty + 1;
            }
            BindCart();
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            Session["Cart"] = null;
            BindCart();
        }

        // Parse currency using the current culture so invalid input is not silently treated as zero.
        bool TryParseMoney(string value, out decimal amount)
        {
            return decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out amount);
        }

        decimal CartSubtotal()
        {
            object o = Cart.Compute("Sum(Subtotal)", "");
            return o == DBNull.Value ? 0m : Convert.ToDecimal(o);
        }

        void BindCart()
        {
            DataView cartView = Cart.DefaultView;
            cartView.Sort = "ProductId ASC";
            gvCart.DataSource = cartView;
            gvCart.DataBind();

            // Discount is capped at the subtotal; tax is charged on the remainder and rounded to cents.
            decimal sub = CartSubtotal();
            decimal discount = 0m;
            decimal paid = 0m;
            bool discountValid = string.IsNullOrWhiteSpace(txtDiscount.Text) || TryParseMoney(txtDiscount.Text.Trim(), out discount);
            bool paidValid = string.IsNullOrWhiteSpace(txtAmountPaid.Text) || TryParseMoney(txtAmountPaid.Text.Trim(), out paid);

            if (!discountValid || discount < 0) discount = 0m;
            if (!paidValid || paid < 0) paid = 0m;
            decimal appliedDiscount = Math.Min(discount, sub);
            decimal tax = Math.Round((sub - appliedDiscount) * TaxRate, 2);
            decimal total = sub - appliedDiscount + tax;

            lblSubtotal.Text = sub.ToString("N2");
            lblTax.Text = tax.ToString("N2");
            lblTotal.Text = total.ToString("N2");
            lblChange.Text = paid >= total ? (paid - total).ToString("N2") : "0.00";

            if (!discountValid || discount < 0)
                ShowError("Enter a valid discount amount of zero or more.");
            else if (discount > sub)
                ShowError("Discount cannot exceed the cart subtotal.");
            else if (!paidValid || paid < 0)
                ShowError("Enter a valid amount paid of zero or more.");
            else
                lblMessage.Text = string.Empty;
        }

        protected void txtDiscount_TextChanged(object sender, EventArgs e) { BindCart(); }
        protected void txtAmountPaid_TextChanged(object sender, EventArgs e) { BindCart(); }

        //  complete the sale (one database transaction) 
        
        // Support both identity-backed keys and older schemas that require the application to assign keys.
        bool IsIdentity(SqlConnection con, SqlTransaction tx, string table, string column)
        {
            SqlCommand c = new SqlCommand("select COLUMNPROPERTY(OBJECT_ID(@t), @c, 'IsIdentity')", con, tx);
            c.Parameters.AddWithValue("@t", table);
            c.Parameters.AddWithValue("@c", column);
            return Convert.ToInt32(c.ExecuteScalar()) == 1;
        }

        int NextId(SqlConnection con, SqlTransaction tx, string table, string column)
        {
            SqlCommand c = new SqlCommand(
                "select ISNULL(MAX(" + column + "), 0) + 1 from " + table + " with (UPDLOCK, HOLDLOCK)", con, tx);
            return Convert.ToInt32(c.ExecuteScalar());
        }

        protected void btnComplete_Click(object sender, EventArgs e)
        {
            if (Cart.Rows.Count == 0) { ShowError("The cart is empty."); return; }

            // Recompute totals on the server immediately before persisting the sale.
            decimal sub = CartSubtotal();
            decimal discount = 0m;
            if ((!string.IsNullOrWhiteSpace(txtDiscount.Text) && !TryParseMoney(txtDiscount.Text.Trim(), out discount)) || discount < 0)
            {
                ShowError("Enter a valid discount amount of zero or more.");
                return;
            }
            if (discount > sub)
            {
                ShowError("Discount cannot exceed the cart subtotal.");
                return;
            }

            decimal tax = Math.Round((sub - discount) * TaxRate, 2);
            decimal total = sub - discount + tax;
            decimal paid;
            if (string.IsNullOrWhiteSpace(txtAmountPaid.Text) || !TryParseMoney(txtAmountPaid.Text.Trim(), out paid) || paid < 0)
            {
                ShowError("Enter a valid amount paid of zero or more.");
                return;
            }
            if (paid < total) { ShowError("Amount paid is less than the total."); return; }
            if (ddlPayment.SelectedValue != "Cash" && ddlPayment.SelectedValue != "M-Pesa" && ddlPayment.SelectedValue != "Card")
            {
                ShowError("Select a valid payment method.");
                return;
            }
            decimal change = paid - total;
            int userId = Convert.ToInt32(Session["UserId"]);
            int saleId = 0;

            using (SqlConnection con = new SqlConnection(cs))
            {
                con.Open();
                SqlTransaction tx = con.BeginTransaction();
                try
                {
                    // 1. the sale
                    SqlCommand sale;
                    if (IsIdentity(con, tx, "Sales", "SaleId"))
                    {
                        sale = new SqlCommand(
                            "insert into Sales (UserId, SaleDate, TotalAmount, PaymentMethod, AmountPaid, ChangeDue) " +
                            "values (@u, GETDATE(), @t, @m, @p, @c); select SCOPE_IDENTITY();", con, tx);
                    }
                    else
                    {
                        saleId = NextId(con, tx, "Sales", "SaleId");
                        sale = new SqlCommand(
                            "insert into Sales (SaleId, UserId, SaleDate, TotalAmount, PaymentMethod, AmountPaid, ChangeDue) " +
                            "values (@sid, @u, GETDATE(), @t, @m, @p, @c); select @sid;", con, tx);
                        sale.Parameters.AddWithValue("@sid", saleId);
                    }
                    sale.Parameters.AddWithValue("@u", userId);
                    sale.Parameters.AddWithValue("@t", total);
                    sale.Parameters.AddWithValue("@m", ddlPayment.SelectedValue);
                    sale.Parameters.AddWithValue("@p", paid);
                    sale.Parameters.AddWithValue("@c", change);
                    saleId = Convert.ToInt32(sale.ExecuteScalar());

                    // 2. the items
                    bool itemIdentity = IsIdentity(con, tx, "SaleItems", "SaleItemId");
                    int nextItemId = itemIdentity ? 0 : NextId(con, tx, "SaleItems", "SaleItemId");

                    foreach (DataRow r in Cart.Rows)
                    {
                        int id = Convert.ToInt32(r["ProductId"]);
                        int qty = Convert.ToInt32(r["Quantity"]);
                        decimal price = Convert.ToDecimal(r["UnitPrice"]);

                        // reduce stock only if there is enough (no negative stock)
                        SqlCommand stock = new SqlCommand(
                            "update Products set QuantityInStock = QuantityInStock - @q, UpdatedAt = GETDATE() " +
                            "where ProductId = @id and QuantityInStock >= @q", con, tx);
                        stock.Parameters.AddWithValue("@q", qty);
                        stock.Parameters.AddWithValue("@id", id);
                        if (stock.ExecuteNonQuery() == 0)
                        {
                            // A concurrent checkout may have consumed the stock; discard the sale header and all prior lines too.
                            tx.Rollback();
                            ShowError("Out of stock: " + r["Name"] + ". Nothing was saved.");
                            return;
                        }

                        SqlCommand item = new SqlCommand(
                            "insert into SaleItems (" + (itemIdentity ? "" : "SaleItemId, ") + "SaleId, ProductId, Quantity, UnitPrice, Total) " +
                            "values (" + (itemIdentity ? "" : "@iid, ") + "@s, @id, @q, @up, @tot)", con, tx);
                        if (!itemIdentity) { item.Parameters.AddWithValue("@iid", nextItemId++); }
                        item.Parameters.AddWithValue("@s", saleId);
                        item.Parameters.AddWithValue("@id", id);
                        item.Parameters.AddWithValue("@q", qty);
                        item.Parameters.AddWithValue("@up", price);
                        item.Parameters.AddWithValue("@tot", price * qty);
                        item.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
                catch (SqlException)
                {
                    tx.Rollback();
                    ShowError("Sale could not be completed. Nothing was saved. Please try again.");
                    return;
                }
            }

            Session["Cart"] = null;
            Response.Redirect("~/Receipt.aspx?SaleId=" + saleId);
        }
    }
}