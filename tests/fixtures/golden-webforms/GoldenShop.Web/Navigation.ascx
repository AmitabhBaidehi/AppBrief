<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="Navigation.ascx.cs" Inherits="GoldenShop.Web.Controls.Navigation" %>
<asp:Panel ID="NavPanel" runat="server">
    <asp:HyperLink ID="HomeLink" runat="server" NavigateUrl="~/Default.aspx" Text="Home" />
    <asp:HyperLink ID="CatalogLink" runat="server" NavigateUrl="~/Catalog.aspx" Text="Catalog" />
    <asp:HyperLink ID="AboutLink" runat="server" NavigateUrl="~/About.aspx" Text="About" />
</asp:Panel>
