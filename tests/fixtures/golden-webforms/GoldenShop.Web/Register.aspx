<%@ Page Title="New Customer Registration" Language="C#" AutoEventWireup="true" CodeBehind="Register.aspx.cs" Inherits="GoldenShop.Web.Pages.RegisterPage" MasterPageFile="~/Site.Master" %>
<asp:Content ID="RegContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Panel ID="RegPanel" runat="server">
        <asp:TextBox ID="RegEmail" runat="server" />
        <asp:TextBox ID="RegPassword" runat="server" TextMode="Password" />
        <asp:Button ID="CreateAccountButton" runat="server" Text="Create Account" OnClick="CreateAccount_Click" />
    </asp:Panel>
</asp:Content>
