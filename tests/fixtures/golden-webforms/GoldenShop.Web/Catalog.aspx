<%@ Page Title="Product Catalog" Language="C#" AutoEventWireup="true" CodeBehind="Catalog.aspx.cs" Inherits="GoldenShop.Web.Pages.CatalogPage" MasterPageFile="~/Site.Master" %>
<asp:Content ID="CatalogContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Panel ID="CatalogFilterPanel" runat="server">
        <asp:DropDownList ID="CategoryDropdown" runat="server" AutoPostBack="true" OnSelectedIndexChanged="CategoryDropdown_SelectedIndexChanged" />
    </asp:Panel>
    <asp:GridView ID="ProductGrid" runat="server" AutoGenerateColumns="false" DataSourceID="ProductSqlSource" OnRowCommand="ProductGrid_RowCommand">
        <Columns>
            <asp:BoundField DataField="ProductId" HeaderText="ID" />
            <asp:BoundField DataField="Name" HeaderText="Product Name" />
            <asp:TemplateField HeaderText="Price">
                <ItemTemplate>
                    <asp:Label ID="PriceLabel" runat="server" Text='<%# Eval("Price", "{0:C}") %>' />
                </ItemTemplate>
            </asp:TemplateField>
            <asp:TemplateField HeaderText="Action">
                <ItemTemplate>
                    <asp:HyperLink ID="ViewDetailsLink" runat="server" NavigateUrl='<%# Eval("ProductId", "~/ProductDetails.aspx?id={0}") %>' Text="Details" />
                </ItemTemplate>
            </asp:TemplateField>
        </Columns>
    </asp:GridView>
    <asp:SqlDataSource ID="ProductSqlSource" runat="server" ConnectionString="<%$ ConnectionStrings:DefaultConnection %>" SelectCommand="SELECT ProductId, Name, Price FROM Products" />
</asp:Content>
