<%@ Page Title="Admin Dashboard" Language="C#" AutoEventWireup="true" CodeBehind="AdminDashboard.aspx.cs" Inherits="GoldenShop.Web.Pages.AdminDashboardPage" MasterPageFile="~/MissingMaster.Master" %>
<asp:Content ID="AdminContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Panel ID="DashboardPanel" runat="server">
        <asp:Button ID="SyncCatalogButton" runat="server" Text="Sync Now" OnClick="NonExistingAdminSync_Click" />
        <asp:Panel ID="UnclosedAuditPanel" runat="server">
            <asp:Label ID="AuditStatus" runat="server" Text="Auditing..." />
    </asp:Panel>
</asp:Content>
