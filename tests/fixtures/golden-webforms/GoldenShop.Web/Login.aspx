<%@ Page Title="Customer Login" Language="C#" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="GoldenShop.Web.Pages.LoginPage" MasterPageFile="~/Site.Master" %>
<asp:Content ID="LoginContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Panel ID="LoginPanel" runat="server">
        <asp:TextBox ID="UserNameBox" runat="server" />
        <asp:TextBox ID="PasswordBox" runat="server" TextMode="Password" />
        <asp:Button ID="DoLoginButton" runat="server" Text="Log In" OnClick="Login_Click" />
        <asp:HyperLink ID="RegisterLink" runat="server" NavigateUrl="~/Register.aspx" Text="Need an account? Register" />
    </asp:Panel>
</asp:Content>
