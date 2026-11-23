<%@ Page Title="Product Details" Language="C#" AutoEventWireup="true" CodeBehind="ProductDetails.aspx.cs" Inherits="GoldenShop.Web.Pages.ProductDetailsPage" MasterPageFile="~/Site.Master" %>
<asp:Content ID="ProductContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:FormView ID="ProductFormView" runat="server" ItemType="GoldenShop.Core.Entities.Product">
        <ItemTemplate>
            <asp:Label ID="ProductNameLabel" runat="server" Text='<%#: Item.Name %>' />
            <asp:Label ID="ProductSkuLabel" runat="server" Text='<%# Bind("Sku") %>' />
            <asp:TextBox ID="QuantityBox" runat="server" Text="1" />
            <asp:Button ID="AddToCartButton" runat="server" Text="Add to Cart" OnClick="AddToCart_Click" />
        </ItemTemplate>
    </asp:FormView>
</asp:Content>
