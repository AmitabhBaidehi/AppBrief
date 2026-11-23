<%@ Page Title="Home" Language="C#" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="GoldenShop.Web.Pages.DefaultPage" MasterPageFile="~/Site.Master" %>
<%@ Register TagPrefix="uc" TagName="Header" Src="~/Header.ascx" %>
<%@ Register TagPrefix="uc" TagName="Navigation" Src="~/Navigation.ascx" %>
<%@ Register TagPrefix="uc" TagName="CartWidget" Src="~/CartWidget.ascx" %>
<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">
    <uc:Header ID="SiteHeader" runat="server" />
    <uc:Navigation ID="SiteNav" runat="server" />
    <uc:CartWidget ID="TopCart" runat="server" />
    <asp:Panel ID="HeroBanner" runat="server" CssClass="hero-banner">
        <asp:Label ID="WelcomeLabel" runat="server" Text="Welcome to GoldenShop" />
        <asp:LinkButton ID="ShopNowButton" runat="server" OnClick="ShopNow_Click" Text="Shop Now" />
    </asp:Panel>
    <asp:MultiView ID="PromoMultiView" runat="server" ActiveViewIndex="0">
        <asp:View ID="SeasonView" runat="server">
            <asp:HyperLink ID="SeasonPromoLink" runat="server" NavigateUrl="~/Catalog.aspx?promo=summer" Text="Summer Collection" />
        </asp:View>
        <asp:View ID="ClearanceView" runat="server">
            <asp:Label ID="ClearanceLabel" runat="server" Text="Up to 50% Off" />
        </asp:View>
    </asp:MultiView>
    <div id="footerSection" runat="server" class="home-footer">
        <a href="~/Register.aspx" runat="server">Join VIP Club</a>
    </div>
    <p>Server Time: <%= DateTime.UtcNow.ToString("yyyy-MM-dd") %></p>
</asp:Content>
