<%@ Page Title="Contact Us" Language="C#" AutoEventWireup="true" CodeBehind="Contact.aspx.cs" Inherits="GoldenShop.Web.Pages.ContactPage" MasterPageFile="~/Site.Master" %>
<asp:Content ID="ContactContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Panel ID="ContactPanel" runat="server" DefaultButton="SubmitMessageButton">
        <asp:TextBox ID="NameBox" runat="server" CssClass="form-control" />
        <asp:RequiredFieldValidator ID="NameRequired" runat="server" ControlToValidate="NameBox" ErrorMessage="Name is required" />
        <asp:TextBox ID="EmailBox" runat="server" CssClass="form-control" />
        <asp:RegularExpressionValidator ID="EmailFormat" runat="server" ControlToValidate="EmailBox" ValidationExpression="\w+([-+.']\w+)*@\w+([-.]\w+)*\.\w+([-.]\w+)*" ErrorMessage="Invalid email" />
        <asp:DropDownList ID="DepartmentList" runat="server" AutoPostBack="true" OnSelectedIndexChanged="DepartmentList_SelectedIndexChanged">
            <asp:ListItem Text="Sales" Value="sales" />
            <asp:ListItem Text="Support" Value="support" />
            <asp:ListItem Text="Billing" Value="billing" />
        </asp:DropDownList>
        <asp:TextBox ID="MessageBox" runat="server" TextMode="MultiLine" Rows="5" />
        <asp:Button ID="SubmitMessageButton" runat="server" Text="Send Message" OnClick="SubmitMessage_Click" />
    </asp:Panel>
</asp:Content>
