using System;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI.WebControls;
using POSInventorySystem.DataAccess;
using POSInventorySystem.Helpers;

namespace POSInventorySystem
{
    public partial class Products : System.Web.UI.Page
    {
        private string SortExpr
        {
            get { return ViewState["SortExpr"] as string ?? "ProductId"; }
            set { ViewState["SortExpr"] = value; }
        }

        private string SortDir
        {
            get { return ViewState["SortDir"] as string ?? "ASC"; }
            set { ViewState["SortDir"] = value; }
        }

        // Your markup has no OnClick/OnSorting attributes, so the events are connected here.
        // (Don't also add them in the markup, or they will run twice.)
        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            btnSearch.Click += btnSearch_Click;
            btnClear.Click += btnClear_Click;
            gvProducts.PageIndexChanging += gvProducts_PageIndexChanging;
            gvProducts.Sorting += gvProducts_Sorting;
            gvProducts.RowDataBound += gvProducts_RowDataBound;
            gvProducts.RowCommand += gvProducts_RowCommand;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Auth.RequireLogin(this);

            lnkNew.NavigateUrl = "~/ProductCreate.aspx";
            lnkNew.Visible = Auth.CanManageProducts;

            if (!IsPostBack)
            {
                LoadCategories();
                BindGrid();
            }
        }

        private void LoadCategories()
        {
            try
            {
                ddlCategory.DataSource = ProductRepository.GetActiveCategories();
                ddlCategory.DataTextField = "Name";
                ddlCategory.DataValueField = "CategoryId";
                ddlCategory.DataBind();
            }
            catch (SqlException ex)
            {
                ShowMessage("Could not load categories: " + ex.Message, false);
            }
        }

        private void BindGrid()
        {
            // "All Categories" has value 0 in your markup.
            int? categoryId = null;
            int cid;
            if (int.TryParse(ddlCategory.SelectedValue, out cid) && cid > 0) categoryId = cid;

            try
            {
                DataTable dt = ProductRepository.Search(txtSearch.Text, categoryId, chkInactive.Checked);
                DataView view = dt.DefaultView;
                view.Sort = SortExpr + " " + SortDir;
                gvProducts.DataSource = view;
                gvProducts.DataBind();
            }
            catch (SqlException ex)
            {
                ShowMessage("Could not load products: " + ex.Message, false);
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            gvProducts.PageIndex = 0;
            BindGrid();
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";
            ddlCategory.SelectedIndex = 0;
            chkInactive.Checked = false;
            gvProducts.PageIndex = 0;
            BindGrid();
        }

        protected void gvProducts_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvProducts.PageIndex = e.NewPageIndex;
            BindGrid();
        }

        protected void gvProducts_Sorting(object sender, GridViewSortEventArgs e)
        {
            if (SortExpr == e.SortExpression)
            {
                SortDir = SortDir == "ASC" ? "DESC" : "ASC";
            }
            else
            {
                SortExpr = e.SortExpression;
                SortDir = "ASC";
            }
            gvProducts.PageIndex = 0;
            BindGrid();
        }

        protected void gvProducts_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            DataRowView row = (DataRowView)e.Row.DataItem;
            string status = Convert.ToString(row["StockStatus"]);
            bool isActive = Convert.ToBoolean(row["IsActive"]);

            // Low / Out badges from your template
            e.Row.FindControl("lblLow").Visible = status == "Low";
            e.Row.FindControl("lblOut").Visible = status == "Out";

            if (!isActive) e.Row.CssClass = "row-inactive";
            else if (status == "Out") e.Row.CssClass = "row-out";
            else if (status == "Low") e.Row.CssClass = "row-low";

            // Inactive products get "Activate" instead of "Deactivate"
            LinkButton btn = (LinkButton)e.Row.FindControl("btnDeactivate");
            if (!isActive)
            {
                btn.Text = "| Activate";
                btn.CommandName = "Activate";
                btn.OnClientClick = "return confirm('Activate this product?');";
            }

            // Only Admin/Manager can edit or (de)activate
            bool canManage = Auth.CanManageProducts;
            e.Row.FindControl("lnkEdit").Visible = canManage;
            btn.Visible = canManage;
        }

        protected void gvProducts_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Deactivate" && e.CommandName != "Activate") return;

            if (!Auth.CanManageProducts)
            {
                ShowMessage("You do not have permission to change products.", false);
                return;
            }

            int productId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out productId)) return;

            try
            {
                DataRow product = ProductRepository.GetById(productId);
                if (product == null)
                {
                    ShowMessage("Product not found.", false);
                }
                else
                {
                    bool makeActive = e.CommandName == "Activate";
                    ProductRepository.SetActive(productId, makeActive);
                    ShowMessage("'" + product["Name"] + "' was " + (makeActive ? "activated." : "deactivated."), true);
                }
            }
            catch (SqlException ex)
            {
                ShowMessage("Could not update the product: " + ex.Message, false);
            }

            BindGrid();
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(text);
            lblMessage.ForeColor = success ? System.Drawing.Color.Green : System.Drawing.Color.Red;
        }
    }
}
