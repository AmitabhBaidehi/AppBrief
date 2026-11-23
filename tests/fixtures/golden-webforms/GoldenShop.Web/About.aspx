<%@ Page Title="About Us" Language="C#" AutoEventWireup="true" CodeBehind="About.aspx.cs" Inherits="GoldenShop.Web.Pages.AboutPage" MasterPageFile="~/Site.Master" %>
<asp:Content ID="AboutContent" ContentPlaceHolderID="MainContent" runat="server">
    <%-- Server side comment explaining mission statement --%>
    <!-- #include file="includes/copyright.inc" -->
    <asp:Panel ID="AboutPanel" runat="server">
        <h1 id="AboutHeader" runat="server">About GoldenShop</h1>
        <asp:Label ID="StoryLabel" runat="server" Text="Founded in 2026." />
        <asp:Image ID="OfficeImage" runat="server" ImageUrl="~/Images/office.png" AlternateText="Office" />
        <asp:HyperLink ID="TeamLink" runat="server" NavigateUrl="~/Contact.aspx#team" Text="Meet The Team" />
        <asp:Button ID="FeedbackButton" runat="server" Text="Send Feedback" OnClick="NonExistingMethod_Click" />
        <asp:HyperLink ID="BrokenLegacyLink" runat="server" NavigateUrl="~/NonExistingPage.aspx" Text="Old Portal" />
    </asp:Panel>
</asp:Content>
