<%@ Page Title="User Profile" Language="C#" AutoEventWireup="true" CodeBehind="UserProfile.aspx.cs" Inherits="GoldenShop.Web.Pages.UserProfilePage" MasterPageFile="~/Site.Master" %>
<script runat="server">
    protected string GetBadge() { return "Gold Member"; }
</script>
<asp:Content ID="ProfileContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:PANEL ID="UserProfilePanel" RUNAT="server">
        <asp:Label ID="BadgeLabel" runat="server" Text="<%# GetBadge() %>" />
        <script type="text/javascript">
            // <![CDATA[
            var mockTag = "<asp:Literal ID='FakeCDataLiteral' runat='server' />";
            // ]]>
        </script>
    </asp:PANEL>
</asp:Content>
