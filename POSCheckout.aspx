<%@ Page Title="" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="POSCheckout.aspx.cs" Inherits="POSInventorySystem.POSCheckout" %>
<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <h2>POS Checkout</h2>

    <asp:Label ID="lblMessage" runat="server" ForeColor="Red" Font-Bold="True"></asp:Label>

    <h3>1. Find products</h3>
    <p>
        <asp:TextBox ID="txtSearch" runat="server" Width="260px"></asp:TextBox>
        <asp:Button ID="btnSearch" runat="server" Text="Search" OnClick="btnSearch_Click" />
        (name or SKU)
    </p>
    <asp:GridView ID="gvProducts" runat="server" AutoGenerateColumns="False" DataKeyNames="ProductId"
        OnRowCommand="gvProducts_RowCommand" CellPadding="6" BackColor="White"
        EmptyDataText="No products found.">
        <HeaderStyle BackColor="#1F2937" ForeColor="White" />
        <Columns>
            <asp:BoundField DataField="ProductId" HeaderText="ID" />
            <asp:BoundField DataField="SKU" HeaderText="SKU" />
            <asp:BoundField DataField="Name" HeaderText="Name" />
            <asp:BoundField DataField="UnitPrice" HeaderText="Price" DataFormatString="{0:N2}" HtmlEncode="False" />
            <asp:BoundField DataField="QuantityInStock" HeaderText="In stock" />
            <asp:ButtonField ButtonType="Button" CommandName="AddToCart" Text="Add" />
        </Columns>
    </asp:GridView>

    <h3>2. Cart</h3>
    <asp:GridView ID="gvCart" runat="server" AutoGenerateColumns="False" DataKeyNames="ProductId"
        OnRowCommand="gvCart_RowCommand" CellPadding="6" BackColor="White"
        EmptyDataText="The cart is empty.">
        <HeaderStyle BackColor="#1F2937" ForeColor="White" />
        <Columns>
            <asp:BoundField DataField="ProductId" HeaderText="ID" />
            <asp:BoundField DataField="Name" HeaderText="Name" />
            <asp:BoundField DataField="UnitPrice" HeaderText="Price" DataFormatString="{0:N2}" HtmlEncode="False" />
            <asp:BoundField DataField="Quantity" HeaderText="Qty" />
            <asp:BoundField DataField="Subtotal" HeaderText="Subtotal" DataFormatString="{0:N2}" HtmlEncode="False" />
            <asp:ButtonField ButtonType="Button" CommandName="Inc" Text="+" />
            <asp:ButtonField ButtonType="Button" CommandName="Dec" Text="-" />
            <asp:ButtonField ButtonType="Button" CommandName="Remove" Text="Remove" />
        </Columns>
    </asp:GridView>
    <p>
        <asp:Button ID="btnClear" runat="server" Text="Clear cart" OnClick="btnClear_Click" />
    </p>

    <h3>3. Payment</h3>
    <table cellpadding="4">
        <tr>
            <td>Subtotal</td>
            <td><asp:Label ID="lblSubtotal" runat="server" Text="0.00"></asp:Label></td>
        </tr>
        <tr>
            <td>Discount</td>
            <td><asp:TextBox ID="txtDiscount" runat="server" Text="0" Width="100px" TextMode="Number" min="0" step="0.01" AutoPostBack="True" OnTextChanged="txtDiscount_TextChanged"></asp:TextBox></td>
        </tr>
        <tr>
            <td>Tax (16%)</td>
            <td><asp:Label ID="lblTax" runat="server" Text="0.00"></asp:Label></td>
        </tr>
        <tr>
            <td><b>Total</b></td>
            <td><asp:Label ID="lblTotal" runat="server" Text="0.00" Font-Bold="True"></asp:Label></td>
        </tr>
        <tr>
            <td>Payment method</td>
            <td>
                <asp:DropDownList ID="ddlPayment" runat="server">
                    <asp:ListItem>Cash</asp:ListItem>
                    <asp:ListItem>M-Pesa</asp:ListItem>
                    <asp:ListItem>Card</asp:ListItem>
                </asp:DropDownList>
            </td>
        </tr>
        <tr>
            <td>Amount paid</td>
            <td><asp:TextBox ID="txtAmountPaid" runat="server" Width="100px" TextMode="Number" min="0" step="0.01" AutoPostBack="True" OnTextChanged="txtAmountPaid_TextChanged"></asp:TextBox></td>
        </tr>
        <tr>
            <td>Change</td>
            <td><asp:Label ID="lblChange" runat="server" Text="0.00"></asp:Label></td>
        </tr>
    </table>
    <p>
        <asp:Button ID="btnComplete" runat="server" Text="Complete Sale" UseSubmitBehavior="False"
            OnClientClick="this.disabled = true; this.value = 'Processing...';" OnClick="btnComplete_Click" />
    </p>
</asp:Content>
