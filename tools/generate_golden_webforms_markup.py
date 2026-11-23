"""
Markup generator module for GoldenShop WebForms fixture.
Generates all 12 .aspx pages, 1 .master, 4 .ascx, 2 .ashx, 1 .asmx, Global.asax, Site.sitemap,
edge cases, and accurately records in-memory oracle model dictionaries for expected-facts.json.
Uses LineCountingWriter so line numbers are calculated exactly.
"""

import os

def generate_markup_files(target_dir, web_dir, LineCountingWriter):
    model_directives = []
    model_control_trees = []
    model_event_bindings = []
    model_data_bindings = []
    model_expression_builders = []
    model_navigation_links = []
    model_markup_files = []
    model_edge_cases = []

    def write_markup(rel_path, writer):
        full_path = os.path.join(target_dir, rel_path.replace("/", os.sep))
        os.makedirs(os.path.dirname(full_path), exist_ok=True)
        content = writer.get_content(crlf=False)
        with open(full_path, "wb") as f:
            f.write(content.encode("utf-8"))
        model_markup_files.append({
            "path": rel_path,
            "lines": len(writer.lines)
        })

    # ----------------------------------------------------
    # 1. Site.Master (with ContentPlaceHolders)
    # ----------------------------------------------------
    w = LineCountingWriter()
    l_dir = w.write_line('<%@ Master Language="C#" AutoEventWireup="true" CodeBehind="Site.Master.cs" Inherits="GoldenShop.Web.SiteMaster" %>')
    model_directives.append({
        "file": "GoldenShop.Web/Site.Master",
        "directive": "Master",
        "line": l_dir,
        "attributes": {
            "Language": "C#",
            "AutoEventWireup": "true",
            "CodeBehind": "Site.Master.cs",
            "Inherits": "GoldenShop.Web.SiteMaster"
        }
    })
    w.write_line('<!DOCTYPE html>')
    w.write_line('<html>')
    w.write_line('<head runat="server">')
    l_cph_head = w.write_line('    <asp:ContentPlaceHolder ID="HeadContent" runat="server" />')
    model_control_trees.append({
        "file": "GoldenShop.Web/Site.Master",
        "id": "HeadContent",
        "tag_prefix": "asp",
        "tag_name": "ContentPlaceHolder",
        "parent_id": None,
        "line": l_cph_head
    })
    w.write_line('</head>')
    w.write_line('<body>')
    l_form = w.write_line('    <form id="mainForm" runat="server">')
    model_control_trees.append({
        "file": "GoldenShop.Web/Site.Master",
        "id": "mainForm",
        "tag_prefix": "",
        "tag_name": "form",
        "parent_id": None,
        "line": l_form
    })
    l_cph_main = w.write_line('        <asp:ContentPlaceHolder ID="MainContent" runat="server" />')
    model_control_trees.append({
        "file": "GoldenShop.Web/Site.Master",
        "id": "MainContent",
        "tag_prefix": "asp",
        "tag_name": "ContentPlaceHolder",
        "parent_id": "mainForm",
        "line": l_cph_main
    })
    l_cph_foot = w.write_line('        <asp:ContentPlaceHolder ID="FooterContent" runat="server" />')
    model_control_trees.append({
        "file": "GoldenShop.Web/Site.Master",
        "id": "FooterContent",
        "tag_prefix": "asp",
        "tag_name": "ContentPlaceHolder",
        "parent_id": "mainForm",
        "line": l_cph_foot
    })
    w.write_line('    </form>')
    w.write_line('</body>')
    w.write_line('</html>')
    write_markup("GoldenShop.Web/Site.Master", w)

    # ----------------------------------------------------
    # 2. 4 ASCX User Controls
    # Header, Footer, Navigation, CartWidget
    # ----------------------------------------------------
    # Header.ascx
    w = LineCountingWriter()
    l_dir = w.write_line('<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="Header.ascx.cs" Inherits="GoldenShop.Web.Controls.Header" %>')
    model_directives.append({
        "file": "GoldenShop.Web/Header.ascx",
        "directive": "Control",
        "line": l_dir,
        "attributes": {
            "Language": "C#",
            "AutoEventWireup": "true",
            "CodeBehind": "Header.ascx.cs",
            "Inherits": "GoldenShop.Web.Controls.Header"
        }
    })
    l_pnl = w.write_line('<asp:Panel ID="HeaderPanel" runat="server" CssClass="site-header">')
    model_control_trees.append({"file": "GoldenShop.Web/Header.ascx", "id": "HeaderPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": None, "line": l_pnl})
    l_lbl = w.write_line('    <asp:Label ID="SiteTitle" runat="server" Text="<%$ AppSettings:EnvironmentName %>" />')
    model_control_trees.append({"file": "GoldenShop.Web/Header.ascx", "id": "SiteTitle", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "HeaderPanel", "line": l_lbl})
    model_expression_builders.append({
        "file": "GoldenShop.Web/Header.ascx",
        "builder": "AppSettings",
        "key": "EnvironmentName",
        "line": l_lbl
    })
    l_hl = w.write_line('    <asp:HyperLink ID="LogoLink" runat="server" NavigateUrl="~/Default.aspx" Text="GoldenShop" />')
    model_control_trees.append({"file": "GoldenShop.Web/Header.ascx", "id": "LogoLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "HeaderPanel", "line": l_hl})
    model_navigation_links.append({
        "file": "GoldenShop.Web/Header.ascx",
        "target": "~/Default.aspx",
        "kind": "HyperLink",
        "line": l_hl,
        "is_external": False,
        "is_broken": False
    })
    w.write_line('</asp:Panel>')
    write_markup("GoldenShop.Web/Header.ascx", w)

    # Footer.ascx
    w = LineCountingWriter()
    l_dir = w.write_line('<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="Footer.ascx.cs" Inherits="GoldenShop.Web.Controls.Footer" %>')
    model_directives.append({
        "file": "GoldenShop.Web/Footer.ascx",
        "directive": "Control",
        "line": l_dir,
        "attributes": {
            "Language": "C#",
            "AutoEventWireup": "true",
            "CodeBehind": "Footer.ascx.cs",
            "Inherits": "GoldenShop.Web.Controls.Footer"
        }
    })
    l_pnl = w.write_line('<asp:Panel ID="FooterPanel" runat="server" CssClass="site-footer">')
    model_control_trees.append({"file": "GoldenShop.Web/Footer.ascx", "id": "FooterPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": None, "line": l_pnl})
    l_lbl = w.write_line('    <asp:Label ID="CopyRightLabel" runat="server" Text="&copy; 2026 GoldenShop" />')
    model_control_trees.append({"file": "GoldenShop.Web/Footer.ascx", "id": "CopyRightLabel", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "FooterPanel", "line": l_lbl})
    l_lnk_ext = w.write_line('    <asp:HyperLink ID="ExternalPartnerLink" runat="server" NavigateUrl="https://example.com/partner" Text="Partner Portal" />')
    model_control_trees.append({"file": "GoldenShop.Web/Footer.ascx", "id": "ExternalPartnerLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "FooterPanel", "line": l_lnk_ext})
    model_navigation_links.append({
        "file": "GoldenShop.Web/Footer.ascx",
        "target": "https://example.com/partner",
        "kind": "HyperLink",
        "line": l_lnk_ext,
        "is_external": True,
        "is_broken": False
    })
    w.write_line('</asp:Panel>')
    write_markup("GoldenShop.Web/Footer.ascx", w)

    # Navigation.ascx
    w = LineCountingWriter()
    l_dir = w.write_line('<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="Navigation.ascx.cs" Inherits="GoldenShop.Web.Controls.Navigation" %>')
    model_directives.append({
        "file": "GoldenShop.Web/Navigation.ascx",
        "directive": "Control",
        "line": l_dir,
        "attributes": {
            "Language": "C#",
            "AutoEventWireup": "true",
            "CodeBehind": "Navigation.ascx.cs",
            "Inherits": "GoldenShop.Web.Controls.Navigation"
        }
    })
    l_pnl = w.write_line('<asp:Panel ID="NavPanel" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Navigation.ascx", "id": "NavPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": None, "line": l_pnl})
    l_l1 = w.write_line('    <asp:HyperLink ID="HomeLink" runat="server" NavigateUrl="~/Default.aspx" Text="Home" />')
    model_control_trees.append({"file": "GoldenShop.Web/Navigation.ascx", "id": "HomeLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "NavPanel", "line": l_l1})
    model_navigation_links.append({"file": "GoldenShop.Web/Navigation.ascx", "target": "~/Default.aspx", "kind": "HyperLink", "line": l_l1, "is_external": False, "is_broken": False})
    
    l_l2 = w.write_line('    <asp:HyperLink ID="CatalogLink" runat="server" NavigateUrl="~/Catalog.aspx" Text="Catalog" />')
    model_control_trees.append({"file": "GoldenShop.Web/Navigation.ascx", "id": "CatalogLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "NavPanel", "line": l_l2})
    model_navigation_links.append({"file": "GoldenShop.Web/Navigation.ascx", "target": "~/Catalog.aspx", "kind": "HyperLink", "line": l_l2, "is_external": False, "is_broken": False})

    l_l3 = w.write_line('    <asp:HyperLink ID="AboutLink" runat="server" NavigateUrl="~/About.aspx" Text="About" />')
    model_control_trees.append({"file": "GoldenShop.Web/Navigation.ascx", "id": "AboutLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "NavPanel", "line": l_l3})
    model_navigation_links.append({"file": "GoldenShop.Web/Navigation.ascx", "target": "~/About.aspx", "kind": "HyperLink", "line": l_l3, "is_external": False, "is_broken": False})

    w.write_line('</asp:Panel>')
    write_markup("GoldenShop.Web/Navigation.ascx", w)

    # CartWidget.ascx
    w = LineCountingWriter()
    l_dir = w.write_line('<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="CartWidget.ascx.cs" Inherits="GoldenShop.Web.Controls.CartWidget" %>')
    model_directives.append({
        "file": "GoldenShop.Web/CartWidget.ascx",
        "directive": "Control",
        "line": l_dir,
        "attributes": {
            "Language": "C#",
            "AutoEventWireup": "true",
            "CodeBehind": "CartWidget.ascx.cs",
            "Inherits": "GoldenShop.Web.Controls.CartWidget"
        }
    })
    l_pnl = w.write_line('<asp:Panel ID="CartPanel" runat="server" CssClass="cart-widget">')
    model_control_trees.append({"file": "GoldenShop.Web/CartWidget.ascx", "id": "CartPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": None, "line": l_pnl})
    l_lbl = w.write_line('    <asp:Label ID="CartCountLabel" runat="server" Text="0" />')
    model_control_trees.append({"file": "GoldenShop.Web/CartWidget.ascx", "id": "CartCountLabel", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "CartPanel", "line": l_lbl})
    l_hl = w.write_line('    <asp:HyperLink ID="CartLink" runat="server" NavigateUrl="~/ShoppingCart.aspx" Text="View Cart" />')
    model_control_trees.append({"file": "GoldenShop.Web/CartWidget.ascx", "id": "CartLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "CartPanel", "line": l_hl})
    model_navigation_links.append({"file": "GoldenShop.Web/CartWidget.ascx", "target": "~/ShoppingCart.aspx", "kind": "HyperLink", "line": l_hl, "is_external": False, "is_broken": False})
    w.write_line('</asp:Panel>')
    write_markup("GoldenShop.Web/CartWidget.ascx", w)

    # ----------------------------------------------------
    # 3. ASHX (2), ASMX (1), Global.asax
    # ----------------------------------------------------
    # ProductImage.ashx
    w = LineCountingWriter()
    l_dir = w.write_line('<%@ WebHandler Language="C#" Class="GoldenShop.Web.Handlers.ProductImageHandler" %>')
    model_directives.append({
        "file": "GoldenShop.Web/ProductImage.ashx",
        "directive": "WebHandler",
        "line": l_dir,
        "attributes": {
            "Language": "C#",
            "Class": "GoldenShop.Web.Handlers.ProductImageHandler"
        }
    })
    write_markup("GoldenShop.Web/ProductImage.ashx", w)

    # ReportExport.ashx
    w = LineCountingWriter()
    l_dir = w.write_line('<%@ WebHandler Language="C#" Class="GoldenShop.Web.Handlers.ReportExportHandler" %>')
    model_directives.append({
        "file": "GoldenShop.Web/ReportExport.ashx",
        "directive": "WebHandler",
        "line": l_dir,
        "attributes": {
            "Language": "C#",
            "Class": "GoldenShop.Web.Handlers.ReportExportHandler"
        }
    })
    write_markup("GoldenShop.Web/ReportExport.ashx", w)

    # StockService.asmx
    w = LineCountingWriter()
    l_dir = w.write_line('<%@ WebService Language="C#" Class="GoldenShop.Web.Services.StockWebService" %>')
    model_directives.append({
        "file": "GoldenShop.Web/StockService.asmx",
        "directive": "WebService",
        "line": l_dir,
        "attributes": {
            "Language": "C#",
            "Class": "GoldenShop.Web.Services.StockWebService"
        }
    })
    write_markup("GoldenShop.Web/StockService.asmx", w)

    # Global.asax
    w = LineCountingWriter()
    l_dir = w.write_line('<%@ Application Language="C#" Codebehind="Global.asax.cs" Inherits="GoldenShop.Web.Global" %>')
    model_directives.append({
        "file": "GoldenShop.Web/Global.asax",
        "directive": "Application",
        "line": l_dir,
        "attributes": {
            "Language": "C#",
            "Codebehind": "Global.asax.cs",
            "Inherits": "GoldenShop.Web.Global"
        }
    })
    write_markup("GoldenShop.Web/Global.asax", w)

    # ----------------------------------------------------
    # 4. Site.sitemap (Defensive XML)
    # ----------------------------------------------------
    sitemap_w = LineCountingWriter()
    sitemap_w.write_line('<?xml version="1.0" encoding="utf-8" ?>')
    sitemap_w.write_line('<siteMap xmlns="http://schemas.microsoft.com/AspNet/SiteMap-File-1.0">')
    l_sm_root = sitemap_w.write_line('  <siteMapNode url="~/Default.aspx" title="Home" description="Home Page">')
    model_navigation_links.append({"file": "GoldenShop.Web/Site.sitemap", "target": "~/Default.aspx", "kind": "SiteMapNode", "line": l_sm_root, "is_external": False, "is_broken": False})
    l_sm_cat = sitemap_w.write_line('    <siteMapNode url="~/Catalog.aspx" title="Catalog" description="Product Catalog" />')
    model_navigation_links.append({"file": "GoldenShop.Web/Site.sitemap", "target": "~/Catalog.aspx", "kind": "SiteMapNode", "line": l_sm_cat, "is_external": False, "is_broken": False})
    l_sm_about = sitemap_w.write_line('    <siteMapNode url="~/About.aspx" title="About" description="About Us" />')
    model_navigation_links.append({"file": "GoldenShop.Web/Site.sitemap", "target": "~/About.aspx", "kind": "SiteMapNode", "line": l_sm_about, "is_external": False, "is_broken": False})
    l_sm_contact = sitemap_w.write_line('    <siteMapNode url="~/Contact.aspx" title="Contact" description="Contact Information" />')
    model_navigation_links.append({"file": "GoldenShop.Web/Site.sitemap", "target": "~/Contact.aspx", "kind": "SiteMapNode", "line": l_sm_contact, "is_external": False, "is_broken": False})
    sitemap_w.write_line('  </siteMapNode>')
    sitemap_w.write_line('</siteMap>')
    full_sm_path = os.path.join(web_dir, "Site.sitemap")
    with open(full_sm_path, "wb") as f:
        f.write(sitemap_w.get_content(crlf=False).encode("utf-8"))

    # ----------------------------------------------------
    # 5. 12 ASPX Pages
    # 8-25 server controls per page with rich nested trees
    # Event handlers pointing to code-behind + 3 UNRESOLVED event handlers
    # Data binding: Eval, Bind, Container.DataItem, DataSourceID, AppSettings, ConnectionStrings, <%= %>, <% %>
    # Navigation links: NavigateUrl, <a href="~/...">, broken link, external link
    # Edge cases across pages: unclosed tag, comments only, include file, inline script, CDATA with <asp:, mixed-case, missing master
    # ----------------------------------------------------

    # Helper for adding a page directive
    def add_page_directive(w, file_name, title, master="~/Site.Master", inherits=None, codebehind=None, custom_attrs=None):
        page_name = os.path.splitext(os.path.basename(file_name))[0]
        inh = inherits or f"GoldenShop.Web.Pages.{page_name}Page"
        cb = codebehind or f"{page_name}.aspx.cs"
        attrs = {
            "Title": title,
            "Language": "C#",
            "AutoEventWireup": "true",
            "CodeBehind": cb,
            "Inherits": inh
        }
        if master:
            attrs["MasterPageFile"] = master
        if custom_attrs:
            attrs.update(custom_attrs)
        attr_str = " ".join([f'{k}="{v}"' for k, v in attrs.items()])
        line_num = w.write_line(f'<%@ Page {attr_str} %>')
        model_directives.append({
            "file": file_name,
            "directive": "Page",
            "line": line_num,
            "attributes": attrs
        })
        return line_num

    # 1. Default.aspx (Home page: User controls, HyperLinks, Panel, MultiView/View, <%= %>)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/Default.aspx", "Home")
    l_reg = w.write_line('<%@ Register TagPrefix="uc" TagName="Header" Src="~/Header.ascx" %>')
    model_directives.append({"file": "GoldenShop.Web/Default.aspx", "directive": "Register", "line": l_reg, "attributes": {"TagPrefix": "uc", "TagName": "Header", "Src": "~/Header.ascx"}})
    l_reg2 = w.write_line('<%@ Register TagPrefix="uc" TagName="Navigation" Src="~/Navigation.ascx" %>')
    model_directives.append({"file": "GoldenShop.Web/Default.aspx", "directive": "Register", "line": l_reg2, "attributes": {"TagPrefix": "uc", "TagName": "Navigation", "Src": "~/Navigation.ascx"}})
    l_reg3 = w.write_line('<%@ Register TagPrefix="uc" TagName="CartWidget" Src="~/CartWidget.ascx" %>')
    model_directives.append({"file": "GoldenShop.Web/Default.aspx", "directive": "Register", "line": l_reg3, "attributes": {"TagPrefix": "uc", "TagName": "CartWidget", "Src": "~/CartWidget.ascx"}})
    l_content = w.write_line('<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "ContentMain", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})

    l_uc1 = w.write_line('    <uc:Header ID="SiteHeader" runat="server" />')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "SiteHeader", "tag_prefix": "uc", "tag_name": "Header", "parent_id": "ContentMain", "line": l_uc1})
    l_uc2 = w.write_line('    <uc:Navigation ID="SiteNav" runat="server" />')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "SiteNav", "tag_prefix": "uc", "tag_name": "Navigation", "parent_id": "ContentMain", "line": l_uc2})
    l_uc3 = w.write_line('    <uc:CartWidget ID="TopCart" runat="server" />')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "TopCart", "tag_prefix": "uc", "tag_name": "CartWidget", "parent_id": "ContentMain", "line": l_uc3})

    l_pnl = w.write_line('    <asp:Panel ID="HeroBanner" runat="server" CssClass="hero-banner">')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "HeroBanner", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": "ContentMain", "line": l_pnl})
    l_lbl = w.write_line('        <asp:Label ID="WelcomeLabel" runat="server" Text="Welcome to GoldenShop" />')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "WelcomeLabel", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "HeroBanner", "line": l_lbl})
    l_btn = w.write_line('        <asp:LinkButton ID="ShopNowButton" runat="server" OnClick="ShopNow_Click" Text="Shop Now" />')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "ShopNowButton", "tag_prefix": "asp", "tag_name": "LinkButton", "parent_id": "HeroBanner", "line": l_btn})
    model_event_bindings.append({"file": "GoldenShop.Web/Default.aspx", "control_id": "ShopNowButton", "event": "OnClick", "handler": "ShopNow_Click", "line": l_btn, "is_unresolved": False})
    w.write_line('    </asp:Panel>')

    l_mv = w.write_line('    <asp:MultiView ID="PromoMultiView" runat="server" ActiveViewIndex="0">')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "PromoMultiView", "tag_prefix": "asp", "tag_name": "MultiView", "parent_id": "ContentMain", "line": l_mv})
    l_v1 = w.write_line('        <asp:View ID="SeasonView" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "SeasonView", "tag_prefix": "asp", "tag_name": "View", "parent_id": "PromoMultiView", "line": l_v1})
    l_hl_cat = w.write_line('            <asp:HyperLink ID="SeasonPromoLink" runat="server" NavigateUrl="~/Catalog.aspx?promo=summer" Text="Summer Collection" />')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "SeasonPromoLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "SeasonView", "line": l_hl_cat})
    model_navigation_links.append({"file": "GoldenShop.Web/Default.aspx", "target": "~/Catalog.aspx?promo=summer", "kind": "HyperLink", "line": l_hl_cat, "is_external": False, "is_broken": False})
    w.write_line('        </asp:View>')
    l_v2 = w.write_line('        <asp:View ID="ClearanceView" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "ClearanceView", "tag_prefix": "asp", "tag_name": "View", "parent_id": "PromoMultiView", "line": l_v2})
    l_lbl_cl = w.write_line('            <asp:Label ID="ClearanceLabel" runat="server" Text="Up to 50% Off" />')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "ClearanceLabel", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "ClearanceView", "line": l_lbl_cl})
    w.write_line('        </asp:View>')
    w.write_line('    </asp:MultiView>')

    l_div = w.write_line('    <div id="footerSection" runat="server" class="home-footer">')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": "footerSection", "tag_prefix": "", "tag_name": "div", "parent_id": "ContentMain", "line": l_div})
    l_a_reg = w.write_line('        <a href="~/Register.aspx" runat="server">Join VIP Club</a>')
    model_control_trees.append({"file": "GoldenShop.Web/Default.aspx", "id": None, "tag_prefix": "", "tag_name": "a", "parent_id": "footerSection", "line": l_a_reg})
    model_navigation_links.append({"file": "GoldenShop.Web/Default.aspx", "target": "~/Register.aspx", "kind": "HtmlAnchor", "line": l_a_reg, "is_external": False, "is_broken": False})
    w.write_line('    </div>')

    w.write_line('    <p>Server Time: <%= DateTime.UtcNow.ToString("yyyy-MM-dd") %></p>')
    model_data_bindings.append({"file": "GoldenShop.Web/Default.aspx", "expression": 'DateTime.UtcNow.ToString("yyyy-MM-dd")', "kind": "OutputBlock", "line": w.current_line() - 1})

    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/Default.aspx", w)

    # 2. About.aspx (Edge case: server comments, <!-- #include file="..." -->, plain HTML server elements)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/About.aspx", "About Us")
    l_content = w.write_line('<asp:Content ID="AboutContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/About.aspx", "id": "AboutContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})
    w.write_line('    <%-- Server side comment explaining mission statement --%>')
    model_edge_cases.append({"file": "GoldenShop.Web/About.aspx", "kind": "ServerComment", "line": w.current_line() - 1})
    w.write_line('    <!-- #include file="includes/copyright.inc" -->')
    model_edge_cases.append({"file": "GoldenShop.Web/About.aspx", "kind": "ServerInclude", "line": w.current_line() - 1})

    l_pnl = w.write_line('    <asp:Panel ID="AboutPanel" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/About.aspx", "id": "AboutPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": "AboutContent", "line": l_pnl})
    l_h1 = w.write_line('        <h1 id="AboutHeader" runat="server">About GoldenShop</h1>')
    model_control_trees.append({"file": "GoldenShop.Web/About.aspx", "id": "AboutHeader", "tag_prefix": "", "tag_name": "h1", "parent_id": "AboutPanel", "line": l_h1})
    l_lbl_body = w.write_line('        <asp:Label ID="StoryLabel" runat="server" Text="Founded in 2026." />')
    model_control_trees.append({"file": "GoldenShop.Web/About.aspx", "id": "StoryLabel", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "AboutPanel", "line": l_lbl_body})
    l_img = w.write_line('        <asp:Image ID="OfficeImage" runat="server" ImageUrl="~/Images/office.png" AlternateText="Office" />')
    model_control_trees.append({"file": "GoldenShop.Web/About.aspx", "id": "OfficeImage", "tag_prefix": "asp", "tag_name": "Image", "parent_id": "AboutPanel", "line": l_img})
    l_lnk_team = w.write_line('        <asp:HyperLink ID="TeamLink" runat="server" NavigateUrl="~/Contact.aspx#team" Text="Meet The Team" />')
    model_control_trees.append({"file": "GoldenShop.Web/About.aspx", "id": "TeamLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "AboutPanel", "line": l_lnk_team})
    model_navigation_links.append({"file": "GoldenShop.Web/About.aspx", "target": "~/Contact.aspx#team", "kind": "HyperLink", "line": l_lnk_team, "is_external": False, "is_broken": False})
    
    # UNRESOLVED EVENT HANDLER #1: points to non-existing method NonExistingMethod_Click
    l_btn_feedback = w.write_line('        <asp:Button ID="FeedbackButton" runat="server" Text="Send Feedback" OnClick="NonExistingMethod_Click" />')
    model_control_trees.append({"file": "GoldenShop.Web/About.aspx", "id": "FeedbackButton", "tag_prefix": "asp", "tag_name": "Button", "parent_id": "AboutPanel", "line": l_btn_feedback})
    model_event_bindings.append({"file": "GoldenShop.Web/About.aspx", "control_id": "FeedbackButton", "event": "OnClick", "handler": "NonExistingMethod_Click", "line": l_btn_feedback, "is_unresolved": True})

    # BROKEN NAVIGATION LINK: points to non-existing page NonExistingPage.aspx
    l_broken_lnk = w.write_line('        <asp:HyperLink ID="BrokenLegacyLink" runat="server" NavigateUrl="~/NonExistingPage.aspx" Text="Old Portal" />')
    model_control_trees.append({"file": "GoldenShop.Web/About.aspx", "id": "BrokenLegacyLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "AboutPanel", "line": l_broken_lnk})
    model_navigation_links.append({"file": "GoldenShop.Web/About.aspx", "target": "~/NonExistingPage.aspx", "kind": "HyperLink", "line": l_broken_lnk, "is_external": False, "is_broken": True})

    w.write_line('    </asp:Panel>')
    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/About.aspx", w)

    # 3. Contact.aspx (Form with Validators, DropDownList with ListItems)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/Contact.aspx", "Contact Us")
    l_content = w.write_line('<asp:Content ID="ContactContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Contact.aspx", "id": "ContactContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})
    l_pnl = w.write_line('    <asp:Panel ID="ContactPanel" runat="server" DefaultButton="SubmitMessageButton">')
    model_control_trees.append({"file": "GoldenShop.Web/Contact.aspx", "id": "ContactPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": "ContactContent", "line": l_pnl})
    
    l_tb_name = w.write_line('        <asp:TextBox ID="NameBox" runat="server" CssClass="form-control" />')
    model_control_trees.append({"file": "GoldenShop.Web/Contact.aspx", "id": "NameBox", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "ContactPanel", "line": l_tb_name})
    l_rfv_name = w.write_line('        <asp:RequiredFieldValidator ID="NameRequired" runat="server" ControlToValidate="NameBox" ErrorMessage="Name is required" />')
    model_control_trees.append({"file": "GoldenShop.Web/Contact.aspx", "id": "NameRequired", "tag_prefix": "asp", "tag_name": "RequiredFieldValidator", "parent_id": "ContactPanel", "line": l_rfv_name})

    l_tb_email = w.write_line('        <asp:TextBox ID="EmailBox" runat="server" CssClass="form-control" />')
    model_control_trees.append({"file": "GoldenShop.Web/Contact.aspx", "id": "EmailBox", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "ContactPanel", "line": l_tb_email})
    l_rev_email = w.write_line('        <asp:RegularExpressionValidator ID="EmailFormat" runat="server" ControlToValidate="EmailBox" ValidationExpression="\\w+([-+.\']\\w+)*@\\w+([-.]\\w+)*\\.\\w+([-.]\\w+)*" ErrorMessage="Invalid email" />')
    model_control_trees.append({"file": "GoldenShop.Web/Contact.aspx", "id": "EmailFormat", "tag_prefix": "asp", "tag_name": "RegularExpressionValidator", "parent_id": "ContactPanel", "line": l_rev_email})

    l_ddl = w.write_line('        <asp:DropDownList ID="DepartmentList" runat="server" AutoPostBack="true" OnSelectedIndexChanged="DepartmentList_SelectedIndexChanged">')
    model_control_trees.append({"file": "GoldenShop.Web/Contact.aspx", "id": "DepartmentList", "tag_prefix": "asp", "tag_name": "DropDownList", "parent_id": "ContactPanel", "line": l_ddl})
    model_event_bindings.append({"file": "GoldenShop.Web/Contact.aspx", "control_id": "DepartmentList", "event": "OnSelectedIndexChanged", "handler": "DepartmentList_SelectedIndexChanged", "line": l_ddl, "is_unresolved": False})
    w.write_line('            <asp:ListItem Text="Sales" Value="sales" />')
    w.write_line('            <asp:ListItem Text="Support" Value="support" />')
    w.write_line('            <asp:ListItem Text="Billing" Value="billing" />')
    w.write_line('        </asp:DropDownList>')

    l_tb_msg = w.write_line('        <asp:TextBox ID="MessageBox" runat="server" TextMode="MultiLine" Rows="5" />')
    model_control_trees.append({"file": "GoldenShop.Web/Contact.aspx", "id": "MessageBox", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "ContactPanel", "line": l_tb_msg})

    l_btn_sub = w.write_line('        <asp:Button ID="SubmitMessageButton" runat="server" Text="Send Message" OnClick="SubmitMessage_Click" />')
    model_control_trees.append({"file": "GoldenShop.Web/Contact.aspx", "id": "SubmitMessageButton", "tag_prefix": "asp", "tag_name": "Button", "parent_id": "ContactPanel", "line": l_btn_sub})
    model_event_bindings.append({"file": "GoldenShop.Web/Contact.aspx", "control_id": "SubmitMessageButton", "event": "OnClick", "handler": "SubmitMessage_Click", "line": l_btn_sub, "is_unresolved": False})

    w.write_line('    </asp:Panel>')
    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/Contact.aspx", w)

    # 4. Catalog.aspx (GridView, BoundField, TemplateField, ItemTemplate, Eval, DataSourceID)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/Catalog.aspx", "Product Catalog")
    l_content = w.write_line('<asp:Content ID="CatalogContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Catalog.aspx", "id": "CatalogContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})
    l_pnl = w.write_line('    <asp:Panel ID="CatalogFilterPanel" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Catalog.aspx", "id": "CatalogFilterPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": "CatalogContent", "line": l_pnl})
    l_cat_ddl = w.write_line('        <asp:DropDownList ID="CategoryDropdown" runat="server" AutoPostBack="true" OnSelectedIndexChanged="CategoryDropdown_SelectedIndexChanged" />')
    model_control_trees.append({"file": "GoldenShop.Web/Catalog.aspx", "id": "CategoryDropdown", "tag_prefix": "asp", "tag_name": "DropDownList", "parent_id": "CatalogFilterPanel", "line": l_cat_ddl})
    model_event_bindings.append({"file": "GoldenShop.Web/Catalog.aspx", "control_id": "CategoryDropdown", "event": "OnSelectedIndexChanged", "handler": "CategoryDropdown_SelectedIndexChanged", "line": l_cat_ddl, "is_unresolved": False})
    w.write_line('    </asp:Panel>')

    l_gv = w.write_line('    <asp:GridView ID="ProductGrid" runat="server" AutoGenerateColumns="false" DataSourceID="ProductSqlSource" OnRowCommand="ProductGrid_RowCommand">')
    model_control_trees.append({"file": "GoldenShop.Web/Catalog.aspx", "id": "ProductGrid", "tag_prefix": "asp", "tag_name": "GridView", "parent_id": "CatalogContent", "line": l_gv})
    model_event_bindings.append({"file": "GoldenShop.Web/Catalog.aspx", "control_id": "ProductGrid", "event": "OnRowCommand", "handler": "ProductGrid_RowCommand", "line": l_gv, "is_unresolved": False})
    w.write_line('        <Columns>')
    w.write_line('            <asp:BoundField DataField="ProductId" HeaderText="ID" />')
    w.write_line('            <asp:BoundField DataField="Name" HeaderText="Product Name" />')
    w.write_line('            <asp:TemplateField HeaderText="Price">')
    w.write_line('                <ItemTemplate>')
    l_eval_price = w.write_line('                    <asp:Label ID="PriceLabel" runat="server" Text=\'<%# Eval("Price", "{0:C}") %>\' />')
    model_control_trees.append({"file": "GoldenShop.Web/Catalog.aspx", "id": "PriceLabel", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "ProductGrid", "line": l_eval_price})
    model_data_bindings.append({"file": "GoldenShop.Web/Catalog.aspx", "expression": 'Eval("Price", "{0:C}")', "kind": "Eval", "property": "Price", "line": l_eval_price})
    w.write_line('                </ItemTemplate>')
    w.write_line('            </asp:TemplateField>')
    w.write_line('            <asp:TemplateField HeaderText="Action">')
    w.write_line('                <ItemTemplate>')
    l_btn_view = w.write_line('                    <asp:HyperLink ID="ViewDetailsLink" runat="server" NavigateUrl=\'<%# Eval("ProductId", "~/ProductDetails.aspx?id={0}") %>\' Text="Details" />')
    model_control_trees.append({"file": "GoldenShop.Web/Catalog.aspx", "id": "ViewDetailsLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "ProductGrid", "line": l_btn_view})
    model_data_bindings.append({"file": "GoldenShop.Web/Catalog.aspx", "expression": 'Eval("ProductId", "~/ProductDetails.aspx?id={0}")', "kind": "Eval", "property": "ProductId", "line": l_btn_view})
    model_navigation_links.append({"file": "GoldenShop.Web/Catalog.aspx", "target": "~/ProductDetails.aspx", "kind": "HyperLink", "line": l_btn_view, "is_external": False, "is_broken": False})
    w.write_line('                </ItemTemplate>')
    w.write_line('            </asp:TemplateField>')
    w.write_line('        </Columns>')
    w.write_line('    </asp:GridView>')

    l_sds = w.write_line('    <asp:SqlDataSource ID="ProductSqlSource" runat="server" ConnectionString="<%$ ConnectionStrings:DefaultConnection %>" SelectCommand="SELECT ProductId, Name, Price FROM Products" />')
    model_control_trees.append({"file": "GoldenShop.Web/Catalog.aspx", "id": "ProductSqlSource", "tag_prefix": "asp", "tag_name": "SqlDataSource", "parent_id": "CatalogContent", "line": l_sds})
    model_expression_builders.append({"file": "GoldenShop.Web/Catalog.aspx", "builder": "ConnectionStrings", "key": "DefaultConnection", "line": l_sds})

    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/Catalog.aspx", w)

    # 5. ProductDetails.aspx (FormView, Bind, Template, AddToCart LinkButton)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/ProductDetails.aspx", "Product Details")
    l_content = w.write_line('<asp:Content ID="ProductContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/ProductDetails.aspx", "id": "ProductContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})

    l_fv = w.write_line('    <asp:FormView ID="ProductFormView" runat="server" ItemType="GoldenShop.Core.Entities.Product">')
    model_control_trees.append({"file": "GoldenShop.Web/ProductDetails.aspx", "id": "ProductFormView", "tag_prefix": "asp", "tag_name": "FormView", "parent_id": "ProductContent", "line": l_fv})
    w.write_line('        <ItemTemplate>')
    l_prod_name = w.write_line('            <asp:Label ID="ProductNameLabel" runat="server" Text=\'<%#: Item.Name %>\' />')
    model_control_trees.append({"file": "GoldenShop.Web/ProductDetails.aspx", "id": "ProductNameLabel", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "ProductFormView", "line": l_prod_name})
    model_data_bindings.append({"file": "GoldenShop.Web/ProductDetails.aspx", "expression": 'Item.Name', "kind": "ItemExpression", "line": l_prod_name})

    l_prod_sku = w.write_line('            <asp:Label ID="ProductSkuLabel" runat="server" Text=\'<%# Bind("Sku") %>\' />')
    model_control_trees.append({"file": "GoldenShop.Web/ProductDetails.aspx", "id": "ProductSkuLabel", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "ProductFormView", "line": l_prod_sku})
    model_data_bindings.append({"file": "GoldenShop.Web/ProductDetails.aspx", "expression": 'Bind("Sku")', "kind": "Bind", "property": "Sku", "line": l_prod_sku})

    l_qty_box = w.write_line('            <asp:TextBox ID="QuantityBox" runat="server" Text="1" />')
    model_control_trees.append({"file": "GoldenShop.Web/ProductDetails.aspx", "id": "QuantityBox", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "ProductFormView", "line": l_qty_box})

    l_add_cart = w.write_line('            <asp:Button ID="AddToCartButton" runat="server" Text="Add to Cart" OnClick="AddToCart_Click" />')
    model_control_trees.append({"file": "GoldenShop.Web/ProductDetails.aspx", "id": "AddToCartButton", "tag_prefix": "asp", "tag_name": "Button", "parent_id": "ProductFormView", "line": l_add_cart})
    model_event_bindings.append({"file": "GoldenShop.Web/ProductDetails.aspx", "control_id": "AddToCartButton", "event": "OnClick", "handler": "AddToCart_Click", "line": l_add_cart, "is_unresolved": False})
    w.write_line('        </ItemTemplate>')
    w.write_line('    </asp:FormView>')
    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/ProductDetails.aspx", w)

    # 6. ShoppingCart.aspx (Repeater, ItemTemplate, Container.DataItem, Button, Navigation)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/ShoppingCart.aspx", "Your Shopping Cart")
    l_content = w.write_line('<asp:Content ID="CartContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "id": "CartContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})

    l_rep = w.write_line('    <asp:Repeater ID="CartItemsRepeater" runat="server" OnItemDataBound="CartItemsRepeater_ItemDataBound">')
    model_control_trees.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "id": "CartItemsRepeater", "tag_prefix": "asp", "tag_name": "Repeater", "parent_id": "CartContent", "line": l_rep})
    model_event_bindings.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "control_id": "CartItemsRepeater", "event": "OnItemDataBound", "handler": "CartItemsRepeater_ItemDataBound", "line": l_rep, "is_unresolved": False})
    w.write_line('        <ItemTemplate>')
    l_di_lbl = w.write_line('            <asp:Label ID="CartItemName" runat="server" Text=\'<%# DataBinder.Eval(Container.DataItem, "ProductName") %>\' />')
    model_control_trees.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "id": "CartItemName", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "CartItemsRepeater", "line": l_di_lbl})
    model_data_bindings.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "expression": 'DataBinder.Eval(Container.DataItem, "ProductName")', "kind": "ContainerDataItem", "property": "ProductName", "line": l_di_lbl})

    l_di_price = w.write_line('            <asp:Label ID="CartItemPrice" runat="server" Text=\'<%# Eval("SubTotal") %>\' />')
    model_control_trees.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "id": "CartItemPrice", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "CartItemsRepeater", "line": l_di_price})
    model_data_bindings.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "expression": 'Eval("SubTotal")', "kind": "Eval", "property": "SubTotal", "line": l_di_price})
    w.write_line('        </ItemTemplate>')
    w.write_line('    </asp:Repeater>')

    l_pnl_actions = w.write_line('    <asp:Panel ID="CartActionPanel" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "id": "CartActionPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": "CartContent", "line": l_pnl_actions})
    l_hl_cont = w.write_line('        <asp:HyperLink ID="ContinueShoppingLink" runat="server" NavigateUrl="~/Catalog.aspx" Text="Continue Shopping" />')
    model_control_trees.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "id": "ContinueShoppingLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "CartActionPanel", "line": l_hl_cont})
    model_navigation_links.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "target": "~/Catalog.aspx", "kind": "HyperLink", "line": l_hl_cont, "is_external": False, "is_broken": False})

    l_btn_checkout = w.write_line('        <asp:Button ID="ProceedToCheckoutButton" runat="server" Text="Proceed to Checkout" OnClick="ProceedToCheckout_Click" />')
    model_control_trees.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "id": "ProceedToCheckoutButton", "tag_prefix": "asp", "tag_name": "Button", "parent_id": "CartActionPanel", "line": l_btn_checkout})
    model_event_bindings.append({"file": "GoldenShop.Web/ShoppingCart.aspx", "control_id": "ProceedToCheckoutButton", "event": "OnClick", "handler": "ProceedToCheckout_Click", "line": l_btn_checkout, "is_unresolved": False})
    w.write_line('    </asp:Panel>')

    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/ShoppingCart.aspx", w)

    # 7. Checkout.aspx (Wizard, Steps, Input fields, Payment fields with planted secret in attribute)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/Checkout.aspx", "Checkout")
    l_content = w.write_line('<asp:Content ID="CheckoutContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Checkout.aspx", "id": "CheckoutContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})

    l_wiz = w.write_line('    <asp:Wizard ID="CheckoutWizard" runat="server" ActiveStepIndex="0">')
    model_control_trees.append({"file": "GoldenShop.Web/Checkout.aspx", "id": "CheckoutWizard", "tag_prefix": "asp", "tag_name": "Wizard", "parent_id": "CheckoutContent", "line": l_wiz})
    w.write_line('        <WizardSteps>')
    l_ws1 = w.write_line('            <asp:WizardStep ID="ShippingStep" runat="server" Title="Shipping">')
    model_control_trees.append({"file": "GoldenShop.Web/Checkout.aspx", "id": "ShippingStep", "tag_prefix": "asp", "tag_name": "WizardStep", "parent_id": "CheckoutWizard", "line": l_ws1})
    l_tb_addr = w.write_line('                <asp:TextBox ID="AddressBox" runat="server" />')
    model_control_trees.append({"file": "GoldenShop.Web/Checkout.aspx", "id": "AddressBox", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "ShippingStep", "line": l_tb_addr})
    w.write_line('            </asp:WizardStep>')
    l_ws2 = w.write_line('            <asp:WizardStep ID="PaymentStep" runat="server" Title="Payment">')
    model_control_trees.append({"file": "GoldenShop.Web/Checkout.aspx", "id": "PaymentStep", "tag_prefix": "asp", "tag_name": "WizardStep", "parent_id": "CheckoutWizard", "line": l_ws2})
    
    # Planted secret in attribute: secret value in test token attribute (AT-07)
    l_tb_card = w.write_line('                <asp:TextBox ID="CardNumberBox" runat="server" data-secret="FAKE_CHECKOUT_TEST_KEY_333" />')
    model_control_trees.append({"file": "GoldenShop.Web/Checkout.aspx", "id": "CardNumberBox", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "PaymentStep", "line": l_tb_card})
    
    l_btn_confirm = w.write_line('                <asp:Button ID="ConfirmOrderButton" runat="server" Text="Confirm Order" OnClick="ConfirmOrder_Click" />')
    model_control_trees.append({"file": "GoldenShop.Web/Checkout.aspx", "id": "ConfirmOrderButton", "tag_prefix": "asp", "tag_name": "Button", "parent_id": "PaymentStep", "line": l_btn_confirm})
    model_event_bindings.append({"file": "GoldenShop.Web/Checkout.aspx", "control_id": "ConfirmOrderButton", "event": "OnClick", "handler": "ConfirmOrder_Click", "line": l_btn_confirm, "is_unresolved": False})
    w.write_line('            </asp:WizardStep>')
    w.write_line('        </WizardSteps>')
    w.write_line('    </asp:Wizard>')

    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/Checkout.aspx", w)

    # 8. OrderHistory.aspx (GridView, Details, Code-Behind Response.Redirect)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/OrderHistory.aspx", "Order History")
    l_content = w.write_line('<asp:Content ID="OrderContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/OrderHistory.aspx", "id": "OrderContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})

    l_gv_orders = w.write_line('    <asp:GridView ID="OrdersGrid" runat="server" AutoGenerateColumns="false" OnRowCommand="OrdersGrid_RowCommand">')
    model_control_trees.append({"file": "GoldenShop.Web/OrderHistory.aspx", "id": "OrdersGrid", "tag_prefix": "asp", "tag_name": "GridView", "parent_id": "OrderContent", "line": l_gv_orders})
    model_event_bindings.append({"file": "GoldenShop.Web/OrderHistory.aspx", "control_id": "OrdersGrid", "event": "OnRowCommand", "handler": "OrdersGrid_RowCommand", "line": l_gv_orders, "is_unresolved": False})
    w.write_line('        <Columns>')
    w.write_line('            <asp:BoundField DataField="OrderId" HeaderText="Order #" />')
    w.write_line('            <asp:BoundField DataField="OrderDate" HeaderText="Date" />')
    w.write_line('            <asp:BoundField DataField="Status" HeaderText="Status" />')
    w.write_line('        </Columns>')
    w.write_line('    </asp:GridView>')

    # UNRESOLVED EVENT HANDLER #2: ReorderButton_Click does not exist in code-behind
    l_btn_reorder = w.write_line('    <asp:Button ID="ReorderButton" runat="server" Text="Reorder Selected" OnClick="MissingReorderMethod_Click" />')
    model_control_trees.append({"file": "GoldenShop.Web/OrderHistory.aspx", "id": "ReorderButton", "tag_prefix": "asp", "tag_name": "Button", "parent_id": "OrderContent", "line": l_btn_reorder})
    model_event_bindings.append({"file": "GoldenShop.Web/OrderHistory.aspx", "control_id": "ReorderButton", "event": "OnClick", "handler": "MissingReorderMethod_Click", "line": l_btn_reorder, "is_unresolved": True})

    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/OrderHistory.aspx", w)

    # 9. Login.aspx (Login form, Validators, HyperLink to Register)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/Login.aspx", "Customer Login")
    l_content = w.write_line('<asp:Content ID="LoginContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Login.aspx", "id": "LoginContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})

    l_pnl_login = w.write_line('    <asp:Panel ID="LoginPanel" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Login.aspx", "id": "LoginPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": "LoginContent", "line": l_pnl_login})
    l_user_box = w.write_line('        <asp:TextBox ID="UserNameBox" runat="server" />')
    model_control_trees.append({"file": "GoldenShop.Web/Login.aspx", "id": "UserNameBox", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "LoginPanel", "line": l_user_box})
    l_pwd_box = w.write_line('        <asp:TextBox ID="PasswordBox" runat="server" TextMode="Password" />')
    model_control_trees.append({"file": "GoldenShop.Web/Login.aspx", "id": "PasswordBox", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "LoginPanel", "line": l_pwd_box})

    l_login_btn = w.write_line('        <asp:Button ID="DoLoginButton" runat="server" Text="Log In" OnClick="Login_Click" />')
    model_control_trees.append({"file": "GoldenShop.Web/Login.aspx", "id": "DoLoginButton", "tag_prefix": "asp", "tag_name": "Button", "parent_id": "LoginPanel", "line": l_login_btn})
    model_event_bindings.append({"file": "GoldenShop.Web/Login.aspx", "control_id": "DoLoginButton", "event": "OnClick", "handler": "Login_Click", "line": l_login_btn, "is_unresolved": False})

    l_reg_link = w.write_line('        <asp:HyperLink ID="RegisterLink" runat="server" NavigateUrl="~/Register.aspx" Text="Need an account? Register" />')
    model_control_trees.append({"file": "GoldenShop.Web/Login.aspx", "id": "RegisterLink", "tag_prefix": "asp", "tag_name": "HyperLink", "parent_id": "LoginPanel", "line": l_reg_link})
    model_navigation_links.append({"file": "GoldenShop.Web/Login.aspx", "target": "~/Register.aspx", "kind": "HyperLink", "line": l_reg_link, "is_external": False, "is_broken": False})

    w.write_line('    </asp:Panel>')
    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/Login.aspx", w)

    # 10. Register.aspx (Registration form, Password confirmation validator)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/Register.aspx", "New Customer Registration")
    l_content = w.write_line('<asp:Content ID="RegContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Register.aspx", "id": "RegContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})

    l_pnl_reg = w.write_line('    <asp:Panel ID="RegPanel" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/Register.aspx", "id": "RegPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": "RegContent", "line": l_pnl_reg})
    l_email_in = w.write_line('        <asp:TextBox ID="RegEmail" runat="server" />')
    model_control_trees.append({"file": "GoldenShop.Web/Register.aspx", "id": "RegEmail", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "RegPanel", "line": l_email_in})
    l_pass_in = w.write_line('        <asp:TextBox ID="RegPassword" runat="server" TextMode="Password" />')
    model_control_trees.append({"file": "GoldenShop.Web/Register.aspx", "id": "RegPassword", "tag_prefix": "asp", "tag_name": "TextBox", "parent_id": "RegPanel", "line": l_pass_in})
    l_btn_save = w.write_line('        <asp:Button ID="CreateAccountButton" runat="server" Text="Create Account" OnClick="CreateAccount_Click" />')
    model_control_trees.append({"file": "GoldenShop.Web/Register.aspx", "id": "CreateAccountButton", "tag_prefix": "asp", "tag_name": "Button", "parent_id": "RegPanel", "line": l_btn_save})
    model_event_bindings.append({"file": "GoldenShop.Web/Register.aspx", "control_id": "CreateAccountButton", "event": "OnClick", "handler": "CreateAccount_Click", "line": l_btn_save, "is_unresolved": False})
    w.write_line('    </asp:Panel>')
    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/Register.aspx", w)

    # 11. UserProfile.aspx (Edge case: inline server script, CDATA with <asp: tag, mixed case)
    w = LineCountingWriter()
    add_page_directive(w, "GoldenShop.Web/UserProfile.aspx", "User Profile")
    w.write_line('<script runat="server">')
    w.write_line('    protected string GetBadge() { return "Gold Member"; }')
    w.write_line('</script>')
    model_edge_cases.append({"file": "GoldenShop.Web/UserProfile.aspx", "kind": "InlineServerScript", "line": 2})

    l_content = w.write_line('<asp:Content ID="ProfileContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/UserProfile.aspx", "id": "ProfileContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})
    l_pnl = w.write_line('    <asp:PANEL ID="UserProfilePanel" RUNAT="server">') # mixed case
    model_control_trees.append({"file": "GoldenShop.Web/UserProfile.aspx", "id": "UserProfilePanel", "tag_prefix": "asp", "tag_name": "PANEL", "parent_id": "ProfileContent", "line": l_pnl})
    
    l_lbl_badge = w.write_line('        <asp:Label ID="BadgeLabel" runat="server" Text="<%# GetBadge() %>" />')
    model_control_trees.append({"file": "GoldenShop.Web/UserProfile.aspx", "id": "BadgeLabel", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "UserProfilePanel", "line": l_lbl_badge})
    model_data_bindings.append({"file": "GoldenShop.Web/UserProfile.aspx", "expression": "GetBadge()", "kind": "MethodCall", "line": l_lbl_badge})

    # CDATA containing <asp: that is NOT a real control
    w.write_line('        <script type="text/javascript">')
    w.write_line('            // <![CDATA[')
    w.write_line('            var mockTag = "<asp:Literal ID=\'FakeCDataLiteral\' runat=\'server\' />";')
    w.write_line('            // ]]>')
    w.write_line('        </script>')
    model_edge_cases.append({"file": "GoldenShop.Web/UserProfile.aspx", "kind": "CDataWithAspTag", "line": w.current_line() - 2})

    w.write_line('    </asp:PANEL>')
    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/UserProfile.aspx", w)

    # 12. AdminDashboard.aspx (Edge cases: unclosed tag, missing master, UNRESOLVED EVENT HANDLER #3)
    w = LineCountingWriter()
    # Missing master page edge case: MasterPageFile points to ~/MissingMaster.Master
    add_page_directive(w, "GoldenShop.Web/AdminDashboard.aspx", "Admin Dashboard", master="~/MissingMaster.Master")
    model_edge_cases.append({"file": "GoldenShop.Web/AdminDashboard.aspx", "kind": "MissingMasterPage", "line": 1})

    l_content = w.write_line('<asp:Content ID="AdminContent" ContentPlaceHolderID="MainContent" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/AdminDashboard.aspx", "id": "AdminContent", "tag_prefix": "asp", "tag_name": "Content", "parent_id": None, "line": l_content})

    l_pnl = w.write_line('    <asp:Panel ID="DashboardPanel" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/AdminDashboard.aspx", "id": "DashboardPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": "AdminContent", "line": l_pnl})

    # UNRESOLVED EVENT HANDLER #3: NonExistingAdminSync_Click
    l_btn_sync = w.write_line('        <asp:Button ID="SyncCatalogButton" runat="server" Text="Sync Now" OnClick="NonExistingAdminSync_Click" />')
    model_control_trees.append({"file": "GoldenShop.Web/AdminDashboard.aspx", "id": "SyncCatalogButton", "tag_prefix": "asp", "tag_name": "Button", "parent_id": "DashboardPanel", "line": l_btn_sync})
    model_event_bindings.append({"file": "GoldenShop.Web/AdminDashboard.aspx", "control_id": "SyncCatalogButton", "event": "OnClick", "handler": "NonExistingAdminSync_Click", "line": l_btn_sync, "is_unresolved": True})

    # Unclosed tag edge case: <asp:Panel ID="UnclosedAuditPanel" runat="server"> without closing </asp:Panel>
    l_unclosed = w.write_line('        <asp:Panel ID="UnclosedAuditPanel" runat="server">')
    model_control_trees.append({"file": "GoldenShop.Web/AdminDashboard.aspx", "id": "UnclosedAuditPanel", "tag_prefix": "asp", "tag_name": "Panel", "parent_id": "DashboardPanel", "line": l_unclosed})
    model_edge_cases.append({"file": "GoldenShop.Web/AdminDashboard.aspx", "kind": "UnclosedTag", "control_id": "UnclosedAuditPanel", "line": l_unclosed})
    w.write_line('            <asp:Label ID="AuditStatus" runat="server" Text="Auditing..." />')
    model_control_trees.append({"file": "GoldenShop.Web/AdminDashboard.aspx", "id": "AuditStatus", "tag_prefix": "asp", "tag_name": "Label", "parent_id": "UnclosedAuditPanel", "line": w.current_line() - 1})

    w.write_line('    </asp:Panel>')
    w.write_line('</asp:Content>')
    write_markup("GoldenShop.Web/AdminDashboard.aspx", w)

    # Ordinal sort all lists for strict determinism
    model_directives.sort(key=lambda x: (x["file"], x["line"], x["directive"]))
    model_control_trees.sort(key=lambda x: (x["file"], x["line"], x["id"] or ""))
    model_event_bindings.sort(key=lambda x: (x["file"], x["line"], x["control_id"]))
    model_data_bindings.sort(key=lambda x: (x["file"], x["line"], x["expression"]))
    model_expression_builders.sort(key=lambda x: (x["file"], x["line"], x["builder"], x["key"]))
    model_navigation_links.sort(key=lambda x: (x["file"], x["line"], x["target"]))
    model_markup_files.sort(key=lambda x: x["path"])
    model_edge_cases.sort(key=lambda x: (x["file"], x["line"], x["kind"]))

    return {
        "markup_directives": model_directives,
        "markup_controls": model_control_trees,
        "markup_events": model_event_bindings,
        "markup_data_bindings": model_data_bindings,
        "markup_expression_builders": model_expression_builders,
        "markup_navigation_links": model_navigation_links,
        "markup_files": model_markup_files,
        "markup_edge_cases": model_edge_cases
    }
