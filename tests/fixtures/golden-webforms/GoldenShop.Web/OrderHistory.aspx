<%@ Page Title="Order History" Language="C#" AutoEventWireup="true" CodeBehind="OrderHistory.aspx.cs" Inherits="GoldenShop.Web.Pages.OrderHistoryPage" MasterPageFile="~/Site.Master" %>
<asp:Content ID="OrderContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:GridView ID="OrdersGrid" runat="server" AutoGenerateColumns="false" OnRowCommand="OrdersGrid_RowCommand">
        <Columns>
            <asp:BoundField DataField="OrderId" HeaderText="Order #" />
            <asp:BoundField DataField="OrderDate" HeaderText="Date" />
            <asp:BoundField DataField="Status" HeaderText="Status" />
        </Columns>
    </asp:GridView>
    <asp:Button ID="ReorderButton" runat="server" Text="Reorder Selected" OnClick="MissingReorderMethod_Click" />
</asp:Content>
