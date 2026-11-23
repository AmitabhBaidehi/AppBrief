<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="Footer.ascx.cs" Inherits="GoldenShop.Web.Controls.Footer" %>
<asp:Panel ID="FooterPanel" runat="server" CssClass="site-footer">
    <asp:Label ID="CopyRightLabel" runat="server" Text="&copy; 2026 GoldenShop" />
    <asp:HyperLink ID="ExternalPartnerLink" runat="server" NavigateUrl="https://example.com/partner" Text="Partner Portal" />
</asp:Panel>
