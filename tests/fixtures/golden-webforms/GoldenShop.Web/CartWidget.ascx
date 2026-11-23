<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="CartWidget.ascx.cs" Inherits="GoldenShop.Web.Controls.CartWidget" %>
<asp:Panel ID="CartPanel" runat="server" CssClass="cart-widget">
    <asp:Label ID="CartCountLabel" runat="server" Text="0" />
    <asp:HyperLink ID="CartLink" runat="server" NavigateUrl="~/ShoppingCart.aspx" Text="View Cart" />
</asp:Panel>
