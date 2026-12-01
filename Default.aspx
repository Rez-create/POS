<%@ Page Title="Home Page" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="POSInventorySystem._Default" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h2>Categories</h2>
    <asp:GridView ID="CategoriesGrid" runat="server"
        AutoGenerateColumns="true" />

    <h2>Products</h2>
    <asp:GridView ID="ProductsGrid" runat="server"
        AutoGenerateColumns="true" />

</asp:Content>
