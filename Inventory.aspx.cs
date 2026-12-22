using System;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI.WebControls;
using POSInventorySystem.DataAccess;
using POSInventorySystem.Helpers;

namespace POSInventorySystem
{
    public partial class Inventory : System.Web.UI.Page
    {
        private string SortExpression
        {
            get { return ViewState["InventorySort"] as string ?? "ProductId"; }
            set { ViewState["InventorySort"] = value; }
        }

        private string SortDirection
        {
            get { return ViewState["InventoryDirection"] as string ?? "ASC"; }
            set { ViewState["InventoryDirection"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Auth.RequireLogin(this);
            if (!IsPostBack) BindInventory();
        }

        protected void gvInventory_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvInventory.PageIndex = e.NewPageIndex;
            BindInventory();
        }

        protected void gvInventory_Sorting(object sender, GridViewSortEventArgs e)
        {
            string[] sortable = { "ProductId", "Name", "UnitPrice", "QuantityInStock", "Status" };
            if (Array.IndexOf(sortable, e.SortExpression) < 0) return;

            SortDirection = SortExpression == e.SortExpression && SortDirection == "ASC" ? "DESC" : "ASC";
            SortExpression = e.SortExpression;
            gvInventory.PageIndex = 0;
            BindInventory();
        }

        protected void gvInventory_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            HyperLink adjust = (HyperLink)e.Row.FindControl("lnkAdjust");
            adjust.Visible = Auth.CanManageProducts;
        }

        // Load active stock records and apply the user's current grid sort order.
        private void BindInventory()
        {
            try
            {
                DataView inventory = InventoryRepository.GetInventory().DefaultView;
                inventory.Sort = SortExpression + " " + SortDirection;
                gvInventory.DataSource = inventory;
                gvInventory.DataBind();
            }
            catch (SqlException ex)
            {
                lblMessage.Text = HttpUtility.HtmlEncode("Could not load inventory: " + ex.Message);
                lblMessage.ForeColor = System.Drawing.Color.Red;
            }
        }
    }
}
