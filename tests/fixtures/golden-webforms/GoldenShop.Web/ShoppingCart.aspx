<%@ Page Title="Your Shopping Cart" Language="C#" AutoEventWireup="true" CodeBehind="ShoppingCart.aspx.cs" Inherits="GoldenShop.Web.Pages.ShoppingCartPage" MasterPageFile="~/Site.Master" %>
<asp:Content ID="CartContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Repeater ID="CartItemsRepeater" runat="server" OnItemDataBound="CartItemsRepeater_ItemDataBound">
        <ItemTemplate>
            <asp:Label ID="CartItemName" runat="server" Text='<%# DataBinder.Eval(Container.DataItem, "ProductName") %>' />
            <asp:Label ID="CartItemPrice" runat="server" Text='<%# Eval("SubTotal") %>' />
        </ItemTemplate>
    </asp:Repeater>
    <asp:Panel ID="CartActionPanel" runat="server">
        <asp:HyperLink ID="ContinueShoppingLink" runat="server" NavigateUrl="~/Catalog.aspx" Text="Continue Shopping" />
        <asp:Button ID="ProceedToCheckoutButton" runat="server" Text="Proceed to Checkout" OnClick="ProceedToCheckout_Click" />
    </asp:Panel>
</asp:Content>
