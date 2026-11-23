<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="Header.ascx.cs" Inherits="GoldenShop.Web.Controls.Header" %>
<asp:Panel ID="HeaderPanel" runat="server" CssClass="site-header">
    <asp:Label ID="SiteTitle" runat="server" Text="<%$ AppSettings:EnvironmentName %>" />
    <asp:HyperLink ID="LogoLink" runat="server" NavigateUrl="~/Default.aspx" Text="GoldenShop" />
</asp:Panel>
