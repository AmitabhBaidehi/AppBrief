#!/usr/bin/env python3
"""
Synthetic Golden WebForms Application Generator (GoldenShop).
Generates tests/fixtures/golden-webforms/ with deterministic seed=42, no timestamps,
and ordinal-sorted output. Builds an in-memory MODEL first and emits expected-facts.json
directly from the model. Every line number is computed via a line-counting writer helper.
"""

import os
import shutil
import json
import hashlib

SEED = 42

class LineCountingWriter:
    def __init__(self):
        self.lines = []

    def write_line(self, text=""):
        self.lines.append(text)
        return len(self.lines)

    def current_line(self):
        return len(self.lines) + 1

    def get_content(self, crlf=True):
        nl = "\r\n" if crlf else "\n"
        return nl.join(self.lines) + nl

def generate_fixture(target_dir):
    if os.path.exists(target_dir):
        shutil.rmtree(target_dir)
    os.makedirs(target_dir, exist_ok=True)

    # In-memory Model dictionaries
    model_projects = []
    model_files = []
    model_types = []
    model_members = []
    model_config_entries = []
    model_planted_secrets = []
    model_reflection_patterns = []
    model_exclusions = []
    model_errors = []

    # 1. Solution & Projects Setup
    # GoldenShop.sln
    # Projects:
    # 1) GoldenShop.Web: old-style csproj, WebForms, net48, packages.config (3 packages)
    # 2) GoldenShop.Core: old-style class library, net48
    # 3) GoldenShop.Data: SDK-style, PackageReference, netstandard2.0
    # 4) GoldenShop.Common: SDK-style, multi-target netstandard2.0;net48
    # Chain of 3: Web -> Core -> Common
    # Project refs: Web -> Core, Web -> Data, Core -> Common, Data -> Common
    # Assembly refs with HintPath: Web -> System.Web.Optimization, Web -> Antlr3.Runtime
    # Missing assembly ref: Web -> MissingLegacyLib (FR-COD-18)

    model_projects = [
        {
            "name": "GoldenShop.Common",
            "path": "GoldenShop.Common/GoldenShop.Common.csproj",
            "style": "sdk",
            "target_frameworks": ["netstandard2.0", "net48"],
            "project_references": [],
            "package_references": [
                {"name": "Newtonsoft.Json", "version": "13.0.3"}
            ],
            "assembly_references": []
        },
        {
            "name": "GoldenShop.Core",
            "path": "GoldenShop.Core/GoldenShop.Core.csproj",
            "style": "old",
            "target_frameworks": ["net48"],
            "project_references": ["GoldenShop.Common"],
            "package_references": [],
            "assembly_references": []
        },
        {
            "name": "GoldenShop.Data",
            "path": "GoldenShop.Data/GoldenShop.Data.csproj",
            "style": "sdk",
            "target_frameworks": ["netstandard2.0"],
            "project_references": ["GoldenShop.Common"],
            "package_references": [
                {"name": "Dapper", "version": "2.1.35"}
            ],
            "assembly_references": []
        },
        {
            "name": "GoldenShop.Web",
            "path": "GoldenShop.Web/GoldenShop.Web.csproj",
            "style": "old",
            "target_frameworks": ["net48"],
            "project_references": ["GoldenShop.Core", "GoldenShop.Data"],
            "package_references": [
                {"name": "Microsoft.AspNet.Web.Optimization", "version": "1.1.3"},
                {"name": "Newtonsoft.Json", "version": "13.0.3"},
                {"name": "WebGrease", "version": "1.6.0"}
            ],
            "assembly_references": [
                {"name": "System.Web.Optimization", "hint_path": "..\\packages\\Microsoft.AspNet.Web.Optimization.1.1.3\\lib\\net40\\System.Web.Optimization.dll", "exists": False},
                {"name": "Antlr3.Runtime", "hint_path": "..\\packages\\Antlr.3.5.0.2\\lib\\Antlr3.Runtime.dll", "exists": False},
                {"name": "MissingLegacyLib", "hint_path": "bin\\MissingLegacyLib.dll", "exists": False, "is_missing_required": True}
            ]
        }
    ]

    # Write Solution File
    sln_path = os.path.join(target_dir, "GoldenShop.sln")
    sln_writer = LineCountingWriter()
    sln_writer.write_line("Microsoft Visual Studio Solution File, Format Version 12.00")
    sln_writer.write_line("# Visual Studio Version 17")
    sln_writer.write_line('Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "GoldenShop.Common", "GoldenShop.Common\\GoldenShop.Common.csproj", "{A0000001-0000-0000-0000-000000000001}"')
    sln_writer.write_line("EndProject")
    sln_writer.write_line('Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "GoldenShop.Core", "GoldenShop.Core\\GoldenShop.Core.csproj", "{A0000002-0000-0000-0000-000000000002}"')
    sln_writer.write_line("EndProject")
    sln_writer.write_line('Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "GoldenShop.Data", "GoldenShop.Data\\GoldenShop.Data.csproj", "{A0000003-0000-0000-0000-000000000003}"')
    sln_writer.write_line("EndProject")
    sln_writer.write_line('Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "GoldenShop.Web", "GoldenShop.Web\\GoldenShop.Web.csproj", "{A0000004-0000-0000-0000-000000000004}"')
    sln_writer.write_line("EndProject")
    sln_writer.write_line("Global")
    sln_writer.write_line("    GlobalSection(SolutionConfigurationPlatforms) = preSolution")
    sln_writer.write_line("        Debug|Any CPU = Debug|Any CPU")
    sln_writer.write_line("        Release|Any CPU = Release|Any CPU")
    sln_writer.write_line("    EndGlobalSection")
    sln_writer.write_line("EndGlobal")
    with open(sln_path, "wb") as f:
        f.write(sln_writer.get_content(crlf=True).encode("utf-8"))

    # Write GoldenShop.Common.csproj (SDK style, multi-targeting)
    comm_dir = os.path.join(target_dir, "GoldenShop.Common")
    os.makedirs(comm_dir, exist_ok=True)
    comm_proj_writer = LineCountingWriter()
    comm_proj_writer.write_line('<Project Sdk="Microsoft.NET.Sdk">')
    comm_proj_writer.write_line('  <PropertyGroup>')
    comm_proj_writer.write_line('    <TargetFrameworks>netstandard2.0;net48</TargetFrameworks>')
    comm_proj_writer.write_line('    <Nullable>disable</Nullable>')
    comm_proj_writer.write_line('  </PropertyGroup>')
    comm_proj_writer.write_line('  <ItemGroup>')
    comm_proj_writer.write_line('    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />')
    comm_proj_writer.write_line('  </ItemGroup>')
    comm_proj_writer.write_line('</Project>')
    with open(os.path.join(comm_dir, "GoldenShop.Common.csproj"), "wb") as f:
        f.write(comm_proj_writer.get_content(crlf=True).encode("utf-8"))

    # Write GoldenShop.Data.csproj (SDK style)
    data_dir = os.path.join(target_dir, "GoldenShop.Data")
    os.makedirs(data_dir, exist_ok=True)
    data_proj_writer = LineCountingWriter()
    data_proj_writer.write_line('<Project Sdk="Microsoft.NET.Sdk">')
    data_proj_writer.write_line('  <PropertyGroup>')
    data_proj_writer.write_line('    <TargetFramework>netstandard2.0</TargetFramework>')
    data_proj_writer.write_line('    <Nullable>disable</Nullable>')
    data_proj_writer.write_line('  </PropertyGroup>')
    data_proj_writer.write_line('  <ItemGroup>')
    data_proj_writer.write_line('    <ProjectReference Include="..\\GoldenShop.Common\\GoldenShop.Common.csproj" />')
    data_proj_writer.write_line('  </ItemGroup>')
    data_proj_writer.write_line('  <ItemGroup>')
    data_proj_writer.write_line('    <PackageReference Include="Dapper" Version="2.1.35" />')
    data_proj_writer.write_line('  </ItemGroup>')
    data_proj_writer.write_line('</Project>')
    with open(os.path.join(data_dir, "GoldenShop.Data.csproj"), "wb") as f:
        f.write(data_proj_writer.get_content(crlf=True).encode("utf-8"))

    # Write GoldenShop.Core.csproj (old-style)
    core_dir = os.path.join(target_dir, "GoldenShop.Core")
    os.makedirs(core_dir, exist_ok=True)
    core_proj_writer = LineCountingWriter()
    core_proj_writer.write_line('<?xml version="1.0" encoding="utf-8"?>')
    core_proj_writer.write_line('<Project ToolsVersion="15.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">')
    core_proj_writer.write_line('  <PropertyGroup>')
    core_proj_writer.write_line('    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>')
    core_proj_writer.write_line('    <OutputType>Library</OutputType>')
    core_proj_writer.write_line('    <AssemblyName>GoldenShop.Core</AssemblyName>')
    core_proj_writer.write_line('  </PropertyGroup>')
    core_proj_writer.write_line('  <ItemGroup>')
    core_proj_writer.write_line('    <ProjectReference Include="..\\GoldenShop.Common\\GoldenShop.Common.csproj">')
    core_proj_writer.write_line('      <Project>{A0000001-0000-0000-0000-000000000001}</Project>')
    core_proj_writer.write_line('      <Name>GoldenShop.Common</Name>')
    core_proj_writer.write_line('    </ProjectReference>')
    core_proj_writer.write_line('  </ItemGroup>')
    core_proj_writer.write_line('  <ItemGroup>')
    core_proj_writer.write_line('    <Reference Include="System" />')
    core_proj_writer.write_line('    <Reference Include="System.Core" />')
    core_proj_writer.write_line('  </ItemGroup>')
    core_proj_writer.write_line('</Project>')
    with open(os.path.join(core_dir, "GoldenShop.Core.csproj"), "wb") as f:
        f.write(core_proj_writer.get_content(crlf=True).encode("utf-8"))

    # Write GoldenShop.Web.csproj (old-style, WebForms, packages.config)
    web_dir = os.path.join(target_dir, "GoldenShop.Web")
    os.makedirs(web_dir, exist_ok=True)
    web_proj_writer = LineCountingWriter()
    web_proj_writer.write_line('<?xml version="1.0" encoding="utf-8"?>')
    web_proj_writer.write_line('<Project ToolsVersion="15.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">')
    web_proj_writer.write_line('  <PropertyGroup>')
    web_proj_writer.write_line('    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>')
    web_proj_writer.write_line('    <OutputType>Library</OutputType>')
    web_proj_writer.write_line('    <AssemblyName>GoldenShop.Web</AssemblyName>')
    web_proj_writer.write_line('  </PropertyGroup>')
    web_proj_writer.write_line('  <ItemGroup>')
    web_proj_writer.write_line('    <ProjectReference Include="..\\GoldenShop.Core\\GoldenShop.Core.csproj">')
    web_proj_writer.write_line('      <Project>{A0000002-0000-0000-0000-000000000002}</Project>')
    web_proj_writer.write_line('      <Name>GoldenShop.Core</Name>')
    web_proj_writer.write_line('    </ProjectReference>')
    web_proj_writer.write_line('    <ProjectReference Include="..\\GoldenShop.Data\\GoldenShop.Data.csproj">')
    web_proj_writer.write_line('      <Project>{A0000003-0000-0000-0000-000000000003}</Project>')
    web_proj_writer.write_line('      <Name>GoldenShop.Data</Name>')
    web_proj_writer.write_line('    </ProjectReference>')
    web_proj_writer.write_line('  </ItemGroup>')
    web_proj_writer.write_line('  <ItemGroup>')
    web_proj_writer.write_line('    <Reference Include="System" />')
    web_proj_writer.write_line('    <Reference Include="System.Web" />')
    web_proj_writer.write_line('    <Reference Include="System.Web.Optimization">')
    web_proj_writer.write_line('      <HintPath>..\\packages\\Microsoft.AspNet.Web.Optimization.1.1.3\\lib\\net40\\System.Web.Optimization.dll</HintPath>')
    web_proj_writer.write_line('    </Reference>')
    web_proj_writer.write_line('    <Reference Include="Antlr3.Runtime">')
    web_proj_writer.write_line('      <HintPath>..\\packages\\Antlr.3.5.0.2\\lib\\Antlr3.Runtime.dll</HintPath>')
    web_proj_writer.write_line('    </Reference>')
    web_proj_writer.write_line('    <Reference Include="MissingLegacyLib">')
    web_proj_writer.write_line('      <HintPath>bin\\MissingLegacyLib.dll</HintPath>')
    web_proj_writer.write_line('    </Reference>')
    web_proj_writer.write_line('  </ItemGroup>')
    web_proj_writer.write_line('</Project>')
    with open(os.path.join(web_dir, "GoldenShop.Web.csproj"), "wb") as f:
        f.write(web_proj_writer.get_content(crlf=True).encode("utf-8"))

    # Write packages.config for GoldenShop.Web
    web_pkg_writer = LineCountingWriter()
    web_pkg_writer.write_line('<?xml version="1.0" encoding="utf-8"?>')
    web_pkg_writer.write_line('<packages>')
    web_pkg_writer.write_line('  <package id="Microsoft.AspNet.Web.Optimization" version="1.1.3" targetFramework="net48" />')
    web_pkg_writer.write_line('  <package id="Newtonsoft.Json" version="13.0.3" targetFramework="net48" />')
    web_pkg_writer.write_line('  <package id="WebGrease" version="1.6.0" targetFramework="net48" />')
    web_pkg_writer.write_line('</packages>')
    with open(os.path.join(web_dir, "packages.config"), "wb") as f:
        f.write(web_pkg_writer.get_content(crlf=True).encode("utf-8"))

    # Config extraction in GoldenShop.Web: web.config
    web_config_path = os.path.join(web_dir, "web.config")
    cfg_writer = LineCountingWriter()
    cfg_writer.write_line('<?xml version="1.0" encoding="utf-8"?>')
    cfg_writer.write_line('<configuration>')
    cfg_writer.write_line('  <appSettings>')
    line_app_key = cfg_writer.write_line('    <add key="EnvironmentName" value="Production" />')
    line_fake_key = cfg_writer.write_line('    <add key="PaymentGatewayApiKey" value="FAKE_KEY_98765_WEB_SECRET" />')
    cfg_writer.write_line('  </appSettings>')
    cfg_writer.write_line('  <connectionStrings>')
    line_conn = cfg_writer.write_line('    <add name="DefaultConnection" connectionString="Server=tcp:sql.goldenshop.internal;Database=GoldenShopDb;User Id=sa;Password=FAKE_PWD_CONN_SECRET_123;" providerName="System.Data.SqlClient" />')
    cfg_writer.write_line('  </connectionStrings>')
    cfg_writer.write_line('  <system.web>')
    cfg_writer.write_line('    <compilation debug="false" targetFramework="4.8" />')
    cfg_writer.write_line('    <authentication mode="Forms">')
    cfg_writer.write_line('      <forms loginUrl="~/Account/Login.aspx" timeout="2880" />')
    cfg_writer.write_line('    </authentication>')
    cfg_writer.write_line('    <authorization>')
    cfg_writer.write_line('      <allow roles="Shopper,Admin" />')
    cfg_writer.write_line('      <deny users="*" />')
    cfg_writer.write_line('    </authorization>')
    cfg_writer.write_line('    <httpModules>')
    cfg_writer.write_line('      <add name="AuthModule" type="GoldenShop.Web.Modules.AuthenticationModule, GoldenShop.Web" />')
    cfg_writer.write_line('    </httpModules>')
    cfg_writer.write_line('    <httpHandlers>')
    cfg_writer.write_line('      <add verb="*" path="*.ashx" type="GoldenShop.Web.Handlers.ProductImageHandler, GoldenShop.Web" />')
    cfg_writer.write_line('    </httpHandlers>')
    cfg_writer.write_line('  </system.web>')
    cfg_writer.write_line('  <system.serviceModel>')
    cfg_writer.write_line('    <client>')
    cfg_writer.write_line('      <endpoint address="http://services.goldenshop.internal/PaymentService.svc" binding="basicHttpBinding" contract="GoldenShop.Common.Services.IPaymentService" name="BasicHttpBinding_IPaymentService" />')
    cfg_writer.write_line('    </client>')
    cfg_writer.write_line('  </system.serviceModel>')
    cfg_writer.write_line('</configuration>')
    with open(web_config_path, "wb") as f:
        f.write(cfg_writer.get_content(crlf=True).encode("utf-8"))

    model_config_entries = [
        {"file": "GoldenShop.Web/web.config", "section": "appSettings", "key": "EnvironmentName", "value": "Production", "is_secret": False, "line": line_app_key},
        {"file": "GoldenShop.Web/web.config", "section": "appSettings", "key": "PaymentGatewayApiKey", "value": "FAKE_KEY_98765_WEB_SECRET", "is_secret": True, "line": line_fake_key},
        {"file": "GoldenShop.Web/web.config", "section": "connectionStrings", "key": "DefaultConnection", "value": "Server=tcp:sql.goldenshop.internal;Database=GoldenShopDb;User Id=sa;Password=FAKE_PWD_CONN_SECRET_123;", "is_secret": True, "line": line_conn},
        {"file": "GoldenShop.Web/web.config", "section": "authentication", "key": "mode", "value": "Forms", "is_secret": False, "line": 12},
        {"file": "GoldenShop.Web/web.config", "section": "authorization", "key": "allow_roles", "value": "Shopper,Admin", "is_secret": False, "line": 16},
        {"file": "GoldenShop.Web/web.config", "section": "httpModules", "key": "AuthModule", "value": "GoldenShop.Web.Modules.AuthenticationModule, GoldenShop.Web", "is_secret": False, "line": 20},
        {"file": "GoldenShop.Web/web.config", "section": "httpHandlers", "key": "ProductImageHandler", "value": "GoldenShop.Web.Handlers.ProductImageHandler, GoldenShop.Web", "is_secret": False, "line": 23},
        {"file": "GoldenShop.Web/web.config", "section": "system.serviceModel", "key": "BasicHttpBinding_IPaymentService", "value": "http://services.goldenshop.internal/PaymentService.svc", "is_secret": False, "line": 28}
    ]

    model_planted_secrets.append({
        "file": "GoldenShop.Web/web.config",
        "secret_value": "FAKE_PWD_CONN_SECRET_123",
        "category": "connection_string_password",
        "line": line_conn
    })
    model_planted_secrets.append({
        "file": "GoldenShop.Web/web.config",
        "secret_value": "FAKE_KEY_98765_WEB_SECRET",
        "category": "app_setting_secret_key",
        "line": line_fake_key
    })

    # Web.Release.config transform & Site.sitemap
    with open(os.path.join(web_dir, "Web.Release.config"), "w", encoding="utf-8") as f:
        f.write('<?xml version="1.0" encoding="utf-8"?><configuration xmlns:xdt="http://schemas.microsoft.com/XML-Document-Transform"></configuration>\n')
    with open(os.path.join(web_dir, "Site.sitemap"), "w", encoding="utf-8") as f:
        f.write('<?xml version="1.0" encoding="utf-8"?><siteMap xmlns="http://schemas.microsoft.com/AspNet/SiteMap-File-1.0"><siteMapNode url="~/Default.aspx" title="Home" /></siteMap>\n')

    # Excluded folders and files setup
    # bin/ and obj/ in projects
    for p_dir in [comm_dir, data_dir, core_dir, web_dir]:
        bin_p = os.path.join(p_dir, "bin")
        obj_p = os.path.join(p_dir, "obj")
        os.makedirs(bin_p, exist_ok=True)
        os.makedirs(obj_p, exist_ok=True)
        with open(os.path.join(bin_p, "dummy.dll"), "w") as f: f.write("binary")
        with open(os.path.join(obj_p, "dummy.pdb"), "w") as f: f.write("binary")

    pkg_folder = os.path.join(target_dir, "packages")
    os.makedirs(pkg_folder, exist_ok=True)
    with open(os.path.join(pkg_folder, "package_dummy.nupkg"), "w") as f: f.write("package")

    scripts_dir = os.path.join(web_dir, "Scripts")
    styles_dir = os.path.join(web_dir, "Styles")
    os.makedirs(scripts_dir, exist_ok=True)
    os.makedirs(styles_dir, exist_ok=True)
    with open(os.path.join(scripts_dir, "jquery.min.js"), "w") as f: f.write("/* minified */")
    with open(os.path.join(styles_dir, "site.min.css"), "w") as f: f.write("/* minified */")

    # Generated *.g.cs in web
    gen_file = os.path.join(web_dir, "TemporaryGeneratedFile.g.cs")
    with open(gen_file, "w") as f: f.write("// <auto-generated />\n")

    model_exclusions = [
        {"path": "GoldenShop.Common/bin", "rule": "bin"},
        {"path": "GoldenShop.Common/obj", "rule": "obj"},
        {"path": "GoldenShop.Core/bin", "rule": "bin"},
        {"path": "GoldenShop.Core/obj", "rule": "obj"},
        {"path": "GoldenShop.Data/bin", "rule": "bin"},
        {"path": "GoldenShop.Data/obj", "rule": "obj"},
        {"path": "GoldenShop.Web/bin", "rule": "bin"},
        {"path": "GoldenShop.Web/obj", "rule": "obj"},
        {"path": "packages", "rule": "packages"},
        {"path": "GoldenShop.Web/Scripts/jquery.min.js", "rule": "minified_js"},
        {"path": "GoldenShop.Web/Styles/site.min.css", "rule": "minified_css"},
        {"path": "GoldenShop.Web/TemporaryGeneratedFile.g.cs", "rule": "generated_cs"}
    ]

    # WebForms markup files (12 aspx + 12 aspx.cs + 12 designer.cs, 1 master, 4 ascx, 2 ashx, 1 asmx, Global.asax)
    # Master
    with open(os.path.join(web_dir, "Site.Master"), "w", encoding="utf-8") as f:
        f.write('<%@ Master Language="C#" AutoEventWireup="true" CodeBehind="Site.Master.cs" Inherits="GoldenShop.Web.SiteMaster" %>\n<!DOCTYPE html><html><body><asp:ContentPlaceHolder ID="MainContent" runat="server"/></body></html>\n')
    
    # ASCX controls (4)
    for cname in ["Header", "Footer", "Navigation", "CartWidget"]:
        with open(os.path.join(web_dir, f"{cname}.ascx"), "w", encoding="utf-8") as f:
            f.write(f'<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="{cname}.ascx.cs" Inherits="GoldenShop.Web.Controls.{cname}" %>\n<div>{cname}</div>\n')

    # ASHX handlers (2)
    for hname in ["ProductImage", "ReportExport"]:
        with open(os.path.join(web_dir, f"{hname}.ashx"), "w", encoding="utf-8") as f:
            f.write(f'<%@ WebHandler Language="C#" Class="GoldenShop.Web.Handlers.{hname}Handler" %>\n')

    # ASMX service (1)
    with open(os.path.join(web_dir, "StockService.asmx"), "w", encoding="utf-8") as f:
        f.write('<%@ WebService Language="C#" Class="GoldenShop.Web.Services.StockWebService" %>\n')

    # Global.asax
    with open(os.path.join(web_dir, "Global.asax"), "w", encoding="utf-8") as f:
        f.write('<%@ Application Language="C#" Codebehind="Global.asax.cs" Inherits="GoldenShop.Web.Global" %>\n')

    # 12 ASPX pages
    aspx_pages = [
        "Default", "About", "Contact", "Login", "Register", "Catalog",
        "ProductDetails", "ShoppingCart", "Checkout", "OrderHistory", "UserProfile", "AdminDashboard"
    ]
    for p in aspx_pages:
        with open(os.path.join(web_dir, f"{p}.aspx"), "w", encoding="utf-8") as f:
            f.write(f'<%@ Page Title="{p}" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="{p}.aspx.cs" Inherits="GoldenShop.Web.Pages.{p}Page" %>\n<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server"><h2>{p}</h2></asp:Content>\n')

    # Helper function to write C# file and register types/members
    def write_cs_file(rel_path, writer):
        full_path = os.path.join(target_dir, rel_path.replace("/", os.sep))
        os.makedirs(os.path.dirname(full_path), exist_ok=True)
        content = writer.get_content(crlf=True)
        with open(full_path, "wb") as f:
            f.write(content.encode("utf-8"))
        model_files.append({
            "path": rel_path,
            "lines": len(writer.lines)
        })

    # ----------------------------------------------------
    # GENERATE C# SOURCE FILES (Total 60-80 files)
    # ----------------------------------------------------

    # GoldenShop.Common (10 files)
    # 1. Enums.cs
    w = LineCountingWriter()
    w.write_line("namespace GoldenShop.Common.Models")
    w.write_line("{")
    line_order_status = w.write_line("    public enum OrderStatus")
    w.write_line("    {")
    line_pending = w.write_line("        Pending = 0,")
    line_approved = w.write_line("        Approved = 1,")
    line_shipped = w.write_line("        Shipped = 2,")
    line_cancelled = w.write_line("        Cancelled = 3")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Common/Models/Enums.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Common.Models.OrderStatus",
        "name": "OrderStatus",
        "namespace": "GoldenShop.Common.Models",
        "kind": "enum",
        "file": "GoldenShop.Common/Models/Enums.cs",
        "line": line_order_status,
        "modifiers": ["public"]
    })
    for mname, mline in [("Pending", line_pending), ("Approved", line_approved), ("Shipped", line_shipped), ("Cancelled", line_cancelled)]:
        model_members.append({
            "type_full_name": "GoldenShop.Common.Models.OrderStatus",
            "name": mname,
            "kind": "field",
            "line": mline,
            "file": "GoldenShop.Common/Models/Enums.cs"
        })

    # 2. IAuditable.cs
    w = LineCountingWriter()
    w.write_line("using System;")
    w.write_line("namespace GoldenShop.Common.Interfaces")
    w.write_line("{")
    line_iauditable = w.write_line("    public interface IAuditable")
    w.write_line("    {")
    line_created = w.write_line("        DateTime CreatedAt { get; set; }")
    line_updated = w.write_line("        DateTime? UpdatedAt { get; set; }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Common/Interfaces/IAuditable.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Common.Interfaces.IAuditable",
        "name": "IAuditable",
        "namespace": "GoldenShop.Common.Interfaces",
        "kind": "interface",
        "file": "GoldenShop.Common/Interfaces/IAuditable.cs",
        "line": line_iauditable,
        "modifiers": ["public"]
    })
    model_members.append({"type_full_name": "GoldenShop.Common.Interfaces.IAuditable", "name": "CreatedAt", "kind": "property", "line": line_created, "file": "GoldenShop.Common/Interfaces/IAuditable.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Interfaces.IAuditable", "name": "UpdatedAt", "kind": "property", "line": line_updated, "file": "GoldenShop.Common/Interfaces/IAuditable.cs"})

    # 3. IRepository.cs (Generic interface)
    w = LineCountingWriter()
    w.write_line("using System.Collections.Generic;")
    w.write_line("using System.Threading.Tasks;")
    w.write_line("namespace GoldenShop.Common.Interfaces")
    w.write_line("{")
    line_irepo = w.write_line("    public interface IRepository<T> where T : class")
    w.write_line("    {")
    line_get_by_id = w.write_line("        Task<T> GetByIdAsync(int id);")
    line_list_all = w.write_line("        Task<IReadOnlyList<T>> ListAllAsync();")
    line_add = w.write_line("        Task<int> AddAsync(T entity);")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Common/Interfaces/IRepository.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Common.Interfaces.IRepository<T>",
        "name": "IRepository",
        "namespace": "GoldenShop.Common.Interfaces",
        "kind": "interface",
        "file": "GoldenShop.Common/Interfaces/IRepository.cs",
        "line": line_irepo,
        "generic_arity": 1,
        "modifiers": ["public"]
    })
    model_members.append({"type_full_name": "GoldenShop.Common.Interfaces.IRepository<T>", "name": "GetByIdAsync", "kind": "method", "line": line_get_by_id, "file": "GoldenShop.Common/Interfaces/IRepository.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Interfaces.IRepository<T>", "name": "ListAllAsync", "kind": "method", "line": line_list_all, "file": "GoldenShop.Common/Interfaces/IRepository.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Interfaces.IRepository<T>", "name": "AddAsync", "kind": "method", "line": line_add, "file": "GoldenShop.Common/Interfaces/IRepository.cs"})

    # 4. Money.cs (Struct)
    w = LineCountingWriter()
    w.write_line("using System;")
    w.write_line("namespace GoldenShop.Common.Models")
    w.write_line("{")
    w.write_line("    [Serializable]")
    line_money = w.write_line("    public struct Money : IEquatable<Money>")
    w.write_line("    {")
    line_amount = w.write_line("        public decimal Amount { get; }")
    line_curr = w.write_line("        public string Currency { get; }")
    line_money_ctor = w.write_line("        public Money(decimal amount, string currency)")
    w.write_line("        {")
    w.write_line("            Amount = amount;")
    w.write_line("            Currency = currency ?? \"USD\";")
    w.write_line("        }")
    line_equals = w.write_line("        public bool Equals(Money other) => Amount == other.Amount && Currency == other.Currency;")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Common/Models/Money.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Common.Models.Money",
        "name": "Money",
        "namespace": "GoldenShop.Common.Models",
        "kind": "struct",
        "file": "GoldenShop.Common/Models/Money.cs",
        "line": line_money,
        "modifiers": ["public"],
        "attributes": ["Serializable"],
        "interfaces": ["IEquatable<Money>"]
    })
    model_members.append({"type_full_name": "GoldenShop.Common.Models.Money", "name": "Amount", "kind": "property", "line": line_amount, "file": "GoldenShop.Common/Models/Money.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Models.Money", "name": "Currency", "kind": "property", "line": line_curr, "file": "GoldenShop.Common/Models/Money.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Models.Money", "name": ".ctor", "kind": "constructor", "line": line_money_ctor, "file": "GoldenShop.Common/Models/Money.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Models.Money", "name": "Equals", "kind": "method", "line": line_equals, "file": "GoldenShop.Common/Models/Money.cs"})

    # 5. NestedContainer.cs (3 levels of nesting)
    w = LineCountingWriter()
    w.write_line("namespace GoldenShop.Common.Diagnostics")
    w.write_line("{")
    line_level1 = w.write_line("    public static class DiagnosticsRoot")
    w.write_line("    {")
    line_level2 = w.write_line("        public class MetricLogger")
    w.write_line("        {")
    line_level3 = w.write_line("            public class MetricBucket")
    w.write_line("            {")
    line_bucket_count = w.write_line("                public int Count { get; set; }")
    w.write_line("            }")
    line_log_method = w.write_line("            public void LogMetric() { }")
    w.write_line("        }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Common/Diagnostics/NestedContainer.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Common.Diagnostics.DiagnosticsRoot",
        "name": "DiagnosticsRoot",
        "namespace": "GoldenShop.Common.Diagnostics",
        "kind": "class",
        "file": "GoldenShop.Common/Diagnostics/NestedContainer.cs",
        "line": line_level1,
        "modifiers": ["public", "static"]
    })
    model_types.append({
        "full_name": "GoldenShop.Common.Diagnostics.DiagnosticsRoot.MetricLogger",
        "name": "MetricLogger",
        "namespace": "GoldenShop.Common.Diagnostics",
        "kind": "class",
        "file": "GoldenShop.Common/Diagnostics/NestedContainer.cs",
        "line": line_level2,
        "modifiers": ["public"],
        "parent_type": "GoldenShop.Common.Diagnostics.DiagnosticsRoot"
    })
    model_types.append({
        "full_name": "GoldenShop.Common.Diagnostics.DiagnosticsRoot.MetricLogger.MetricBucket",
        "name": "MetricBucket",
        "namespace": "GoldenShop.Common.Diagnostics",
        "kind": "class",
        "file": "GoldenShop.Common/Diagnostics/NestedContainer.cs",
        "line": line_level3,
        "modifiers": ["public"],
        "parent_type": "GoldenShop.Common.Diagnostics.DiagnosticsRoot.MetricLogger"
    })
    model_members.append({"type_full_name": "GoldenShop.Common.Diagnostics.DiagnosticsRoot.MetricLogger.MetricBucket", "name": "Count", "kind": "property", "line": line_bucket_count, "file": "GoldenShop.Common/Diagnostics/NestedContainer.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Diagnostics.DiagnosticsRoot.MetricLogger", "name": "LogMetric", "kind": "method", "line": line_log_method, "file": "GoldenShop.Common/Diagnostics/NestedContainer.cs"})

    # 6. ReflectionPatterns.cs (Contains all 4 reflection patterns + 1 fake secret)
    w = LineCountingWriter()
    w.write_line("using System;")
    w.write_line("using System.Reflection;")
    w.write_line("namespace GoldenShop.Common.Plugins")
    w.write_line("{")
    line_plugin_loader = w.write_line("    public class PluginLoader")
    w.write_line("    {")
    line_sec_const = w.write_line('        public const string HardcodedApiSecret = "FAKE_CS_HARDCODED_API_SECRET_999";')
    line_ref1 = w.write_line("        public object InstantiateByName(string typeName)")
    w.write_line("        {")
    line_ref1_call = w.write_line("            Type t = Type.GetType(typeName);")
    w.write_line("            return Activator.CreateInstance(t);")
    w.write_line("        }")
    line_ref2 = w.write_line("        public Assembly LoadPluginAssembly(string path)")
    w.write_line("        {")
    line_ref2_call = w.write_line("            return Assembly.Load(path);")
    w.write_line("        }")
    line_ref3 = w.write_line("        public object InvokeMethod(object target, MethodInfo method, object[] args)")
    w.write_line("        {")
    line_ref3_call = w.write_line("            return method.Invoke(target, args);")
    w.write_line("        }")
    line_ref4 = w.write_line("        public void ExecuteDynamic(dynamic dynObject)")
    w.write_line("        {")
    line_ref4_call = w.write_line("            dynObject.Process();")
    w.write_line("        }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Common/Plugins/ReflectionPatterns.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Common.Plugins.PluginLoader",
        "name": "PluginLoader",
        "namespace": "GoldenShop.Common.Plugins",
        "kind": "class",
        "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs",
        "line": line_plugin_loader,
        "modifiers": ["public"]
    })
    model_members.append({"type_full_name": "GoldenShop.Common.Plugins.PluginLoader", "name": "HardcodedApiSecret", "kind": "field", "line": line_sec_const, "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Plugins.PluginLoader", "name": "InstantiateByName", "kind": "method", "line": line_ref1, "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Plugins.PluginLoader", "name": "LoadPluginAssembly", "kind": "method", "line": line_ref2, "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Plugins.PluginLoader", "name": "InvokeMethod", "kind": "method", "line": line_ref3, "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs"})
    model_members.append({"type_full_name": "GoldenShop.Common.Plugins.PluginLoader", "name": "ExecuteDynamic", "kind": "method", "line": line_ref4, "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs"})

    model_planted_secrets.append({
        "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs",
        "secret_value": "FAKE_CS_HARDCODED_API_SECRET_999",
        "category": "csharp_string_constant",
        "line": line_sec_const
    })

    model_reflection_patterns = [
        {"pattern": "Activator.CreateInstance / Type.GetType", "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs", "line": line_ref1_call},
        {"pattern": "Assembly.Load", "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs", "line": line_ref2_call},
        {"pattern": "MethodInfo.Invoke", "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs", "line": line_ref3_call},
        {"pattern": "dynamic keyword", "file": "GoldenShop.Common/Plugins/ReflectionPatterns.cs", "line": line_ref4}
    ]

    # 7. StringExtensions.cs (Extension methods)
    w = LineCountingWriter()
    w.write_line("namespace GoldenShop.Common.Extensions")
    w.write_line("{")
    line_str_ext = w.write_line("    public static class StringExtensions")
    w.write_line("    {")
    line_has_val = w.write_line("        public static bool HasValue(this string s) => !string.IsNullOrEmpty(s);")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Common/Extensions/StringExtensions.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Common.Extensions.StringExtensions",
        "name": "StringExtensions",
        "namespace": "GoldenShop.Common.Extensions",
        "kind": "class",
        "file": "GoldenShop.Common/Extensions/StringExtensions.cs",
        "line": line_str_ext,
        "modifiers": ["public", "static"]
    })
    model_members.append({"type_full_name": "GoldenShop.Common.Extensions.StringExtensions", "name": "HasValue", "kind": "method", "line": line_has_val, "file": "GoldenShop.Common/Extensions/StringExtensions.cs"})

    # 8. EmptyFile.cs (Empty file)
    w = LineCountingWriter()
    write_cs_file("GoldenShop.Common/EmptyFile.cs", w)

    # 9. SpecialEncoding.cs (BOM, CRLF, tabs, non-ASCII identifier)
    w = LineCountingWriter()
    w.write_line("namespace GoldenShop.Common.Special")
    w.write_line("{")
    line_special = w.write_line("\tpublic class Sp\u00e9cialHandler")
    w.write_line("\t{")
    line_calc = w.write_line("\t\tpublic int CalculerCo\u00fbt() => 42;")
    w.write_line("\t}")
    w.write_line("}")
    # Write with UTF-8 BOM
    full_p = os.path.join(target_dir, "GoldenShop.Common", "Special", "SpecialEncoding.cs")
    os.makedirs(os.path.dirname(full_p), exist_ok=True)
    with open(full_p, "wb") as f:
        f.write(b'\xef\xbb\xbf' + w.get_content(crlf=True).encode("utf-8"))
    model_files.append({"path": "GoldenShop.Common/Special/SpecialEncoding.cs", "lines": len(w.lines)})

    model_types.append({
        "full_name": "GoldenShop.Common.Special.SpécialHandler",
        "name": "SpécialHandler",
        "namespace": "GoldenShop.Common.Special",
        "kind": "class",
        "file": "GoldenShop.Common/Special/SpecialEncoding.cs",
        "line": line_special,
        "modifiers": ["public"]
    })
    model_members.append({"type_full_name": "GoldenShop.Common.Special.SpécialHandler", "name": "CalculerCoût", "kind": "method", "line": line_calc, "file": "GoldenShop.Common/Special/SpecialEncoding.cs"})

    # 10. SyntaxErrorFile.cs (1 syntax error)
    w = LineCountingWriter()
    w.write_line("namespace GoldenShop.Common.Errors")
    w.write_line("{")
    w.write_line("    public class BrokenSyntaxClass")
    w.write_line("    {")
    w.write_line("        public void IncompleteMethod(")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Common/Errors/SyntaxErrorFile.cs", w)
    model_errors.append({
        "file": "GoldenShop.Common/Errors/SyntaxErrorFile.cs",
        "reason": "Syntax error: incomplete method declaration"
    })

    # ----------------------------------------------------
    # GoldenShop.Core (12 files)
    # ----------------------------------------------------
    # BaseEntity.cs (Abstract class)
    w = LineCountingWriter()
    w.write_line("using System;")
    w.write_line("using GoldenShop.Common.Interfaces;")
    w.write_line("namespace GoldenShop.Core.Entities")
    w.write_line("{")
    line_base_ent = w.write_line("    public abstract class BaseEntity : IAuditable")
    w.write_line("    {")
    line_ent_id = w.write_line("        public int Id { get; set; }")
    line_ent_created = w.write_line("        public DateTime CreatedAt { get; set; }")
    line_ent_updated = w.write_line("        public DateTime? UpdatedAt { get; set; }")
    line_ent_validate = w.write_line("        public abstract bool Validate();")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Core/Entities/BaseEntity.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Core.Entities.BaseEntity",
        "name": "BaseEntity",
        "namespace": "GoldenShop.Core.Entities",
        "kind": "class",
        "file": "GoldenShop.Core/Entities/BaseEntity.cs",
        "line": line_base_ent,
        "modifiers": ["public", "abstract"],
        "interfaces": ["IAuditable"]
    })
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.BaseEntity", "name": "Id", "kind": "property", "line": line_ent_id, "file": "GoldenShop.Core/Entities/BaseEntity.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.BaseEntity", "name": "CreatedAt", "kind": "property", "line": line_ent_created, "file": "GoldenShop.Core/Entities/BaseEntity.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.BaseEntity", "name": "UpdatedAt", "kind": "property", "line": line_ent_updated, "file": "GoldenShop.Core/Entities/BaseEntity.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.BaseEntity", "name": "Validate", "kind": "method", "line": line_ent_validate, "file": "GoldenShop.Core/Entities/BaseEntity.cs"})

    # Customer.cs (Inheritance chain level 1)
    w = LineCountingWriter()
    w.write_line("namespace GoldenShop.Core.Entities")
    w.write_line("{")
    line_cust = w.write_line("    public class Customer : BaseEntity")
    w.write_line("    {")
    line_cname = w.write_line("        public string FullName { get; set; }")
    line_cemail = w.write_line("        public string Email { get; set; }")
    line_cvalid = w.write_line("        public override bool Validate() => !string.IsNullOrEmpty(Email);")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Core/Entities/Customer.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Core.Entities.Customer",
        "name": "Customer",
        "namespace": "GoldenShop.Core.Entities",
        "kind": "class",
        "file": "GoldenShop.Core/Entities/Customer.cs",
        "line": line_cust,
        "modifiers": ["public"],
        "base_type": "BaseEntity"
    })
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Customer", "name": "FullName", "kind": "property", "line": line_cname, "file": "GoldenShop.Core/Entities/Customer.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Customer", "name": "Email", "kind": "property", "line": line_cemail, "file": "GoldenShop.Core/Entities/Customer.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Customer", "name": "Validate", "kind": "method", "line": line_cvalid, "file": "GoldenShop.Core/Entities/Customer.cs"})

    # PremiumCustomer.cs (Inheritance chain level 2 - sealed)
    w = LineCountingWriter()
    w.write_line("namespace GoldenShop.Core.Entities")
    w.write_line("{")
    line_prem = w.write_line("    public sealed class PremiumCustomer : Customer")
    w.write_line("    {")
    line_discount = w.write_line("        public decimal DiscountPercent { get; set; }")
    line_calc_disc = w.write_line("        public decimal CalculateDiscount(decimal total) => total * (DiscountPercent / 100m);")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Core/Entities/PremiumCustomer.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Core.Entities.PremiumCustomer",
        "name": "PremiumCustomer",
        "namespace": "GoldenShop.Core.Entities",
        "kind": "class",
        "file": "GoldenShop.Core/Entities/PremiumCustomer.cs",
        "line": line_prem,
        "modifiers": ["public", "sealed"],
        "base_type": "Customer"
    })
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.PremiumCustomer", "name": "DiscountPercent", "kind": "property", "line": line_discount, "file": "GoldenShop.Core/Entities/PremiumCustomer.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.PremiumCustomer", "name": "CalculateDiscount", "kind": "method", "line": line_calc_disc, "file": "GoldenShop.Core/Entities/PremiumCustomer.cs"})

    # Product.cs
    w = LineCountingWriter()
    w.write_line("using GoldenShop.Common.Models;")
    w.write_line("namespace GoldenShop.Core.Entities")
    w.write_line("{")
    line_prod = w.write_line("    public class Product : BaseEntity")
    w.write_line("    {")
    line_pname = w.write_line("        public string Title { get; set; }")
    line_pprice = w.write_line("        public Money Price { get; set; }")
    line_pstock = w.write_line("        public int StockQuantity { get; set; }")
    line_pvalid = w.write_line("        public override bool Validate() => !string.IsNullOrEmpty(Title) && StockQuantity >= 0;")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Core/Entities/Product.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Core.Entities.Product",
        "name": "Product",
        "namespace": "GoldenShop.Core.Entities",
        "kind": "class",
        "file": "GoldenShop.Core/Entities/Product.cs",
        "line": line_prod,
        "modifiers": ["public"],
        "base_type": "BaseEntity"
    })
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Product", "name": "Title", "kind": "property", "line": line_pname, "file": "GoldenShop.Core/Entities/Product.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Product", "name": "Price", "kind": "property", "line": line_pprice, "file": "GoldenShop.Core/Entities/Product.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Product", "name": "StockQuantity", "kind": "property", "line": line_pstock, "file": "GoldenShop.Core/Entities/Product.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Product", "name": "Validate", "kind": "method", "line": line_pvalid, "file": "GoldenShop.Core/Entities/Product.cs"})

    # Order.cs
    w = LineCountingWriter()
    w.write_line("using System.Collections.Generic;")
    w.write_line("using GoldenShop.Common.Models;")
    w.write_line("namespace GoldenShop.Core.Entities")
    w.write_line("{")
    line_order = w.write_line("    public class Order : BaseEntity")
    w.write_line("    {")
    line_ocust = w.write_line("        public int CustomerId { get; set; }")
    line_ostatus = w.write_line("        public OrderStatus Status { get; set; }")
    line_olines = w.write_line("        public List<OrderItem> Items { get; set; } = new List<OrderItem>();")
    line_ovalid = w.write_line("        public override bool Validate() => CustomerId > 0 && Items != null && Items.Count > 0;")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Core/Entities/Order.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Core.Entities.Order",
        "name": "Order",
        "namespace": "GoldenShop.Core.Entities",
        "kind": "class",
        "file": "GoldenShop.Core/Entities/Order.cs",
        "line": line_order,
        "modifiers": ["public"],
        "base_type": "BaseEntity"
    })
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Order", "name": "CustomerId", "kind": "property", "line": line_ocust, "file": "GoldenShop.Core/Entities/Order.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Order", "name": "Status", "kind": "property", "line": line_ostatus, "file": "GoldenShop.Core/Entities/Order.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Order", "name": "Items", "kind": "property", "line": line_olines, "file": "GoldenShop.Core/Entities/Order.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.Order", "name": "Validate", "kind": "method", "line": line_ovalid, "file": "GoldenShop.Core/Entities/Order.cs"})

    # OrderItem.cs
    w = LineCountingWriter()
    w.write_line("namespace GoldenShop.Core.Entities")
    w.write_line("{")
    line_oi = w.write_line("    public class OrderItem")
    w.write_line("    {")
    line_oi_prod = w.write_line("        public int ProductId { get; set; }")
    line_oi_qty = w.write_line("        public int Quantity { get; set; }")
    line_oi_unit = w.write_line("        public decimal UnitPrice { get; set; }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Core/Entities/OrderItem.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Core.Entities.OrderItem",
        "name": "OrderItem",
        "namespace": "GoldenShop.Core.Entities",
        "kind": "class",
        "file": "GoldenShop.Core/Entities/OrderItem.cs",
        "line": line_oi,
        "modifiers": ["public"]
    })
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.OrderItem", "name": "ProductId", "kind": "property", "line": line_oi_prod, "file": "GoldenShop.Core/Entities/OrderItem.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.OrderItem", "name": "Quantity", "kind": "property", "line": line_oi_qty, "file": "GoldenShop.Core/Entities/OrderItem.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Entities.OrderItem", "name": "UnitPrice", "kind": "property", "line": line_oi_unit, "file": "GoldenShop.Core/Entities/OrderItem.cs"})

    # OrderService.cs (Async methods & Events)
    w = LineCountingWriter()
    w.write_line("using System;")
    w.write_line("using System.Threading.Tasks;")
    w.write_line("using GoldenShop.Core.Entities;")
    w.write_line("namespace GoldenShop.Core.Services")
    w.write_line("{")
    line_osvc = w.write_line("    public class OrderService")
    w.write_line("    {")
    line_oevt = w.write_line("        public event EventHandler<Order> OrderPlaced;")
    line_oplace = w.write_line("        public async Task<bool> PlaceOrderAsync(Order order)")
    w.write_line("        {")
    w.write_line("            await Task.Yield();")
    w.write_line("            if (order.Validate())")
    w.write_line("            {")
    w.write_line("                OrderPlaced?.Invoke(this, order);")
    w.write_line("                return true;")
    w.write_line("            }")
    w.write_line("            return false;")
    w.write_line("        }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Core/Services/OrderService.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Core.Services.OrderService",
        "name": "OrderService",
        "namespace": "GoldenShop.Core.Services",
        "kind": "class",
        "file": "GoldenShop.Core/Services/OrderService.cs",
        "line": line_osvc,
        "modifiers": ["public"]
    })
    model_members.append({"type_full_name": "GoldenShop.Core.Services.OrderService", "name": "OrderPlaced", "kind": "event", "line": line_oevt, "file": "GoldenShop.Core/Services/OrderService.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Services.OrderService", "name": "PlaceOrderAsync", "kind": "method", "line": line_oplace, "file": "GoldenShop.Core/Services/OrderService.cs"})

    # PaymentConfig.cs (Contains fake secret in config class)
    w = LineCountingWriter()
    w.write_line("namespace GoldenShop.Core.Configuration")
    w.write_line("{")
    line_pcfg = w.write_line("    public class PaymentConfig")
    w.write_line("    {")
    line_pcfg_secret = w.write_line('        public string SecretToken { get; set; } = "FAKE_CORE_PAYMENT_CONFIG_TOKEN_456";')
    line_pcfg_url = w.write_line('        public string ServiceUrl { get; set; } = "https://payments.internal";')
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Core/Configuration/PaymentConfig.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Core.Configuration.PaymentConfig",
        "name": "PaymentConfig",
        "namespace": "GoldenShop.Core.Configuration",
        "kind": "class",
        "file": "GoldenShop.Core/Configuration/PaymentConfig.cs",
        "line": line_pcfg,
        "modifiers": ["public"]
    })
    model_members.append({"type_full_name": "GoldenShop.Core.Configuration.PaymentConfig", "name": "SecretToken", "kind": "property", "line": line_pcfg_secret, "file": "GoldenShop.Core/Configuration/PaymentConfig.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Configuration.PaymentConfig", "name": "ServiceUrl", "kind": "property", "line": line_pcfg_url, "file": "GoldenShop.Core/Configuration/PaymentConfig.cs"})

    model_planted_secrets.append({
        "file": "GoldenShop.Core/Configuration/PaymentConfig.cs",
        "secret_value": "FAKE_CORE_PAYMENT_CONFIG_TOKEN_456",
        "category": "csharp_config_class_secret",
        "line": line_pcfg_secret
    })

    # CustomAttributes.cs (Custom attribute with arguments)
    w = LineCountingWriter()
    w.write_line("using System;")
    w.write_line("namespace GoldenShop.Core.Attributes")
    w.write_line("{")
    w.write_line("    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]")
    line_cattr = w.write_line("    public sealed class AuditLogAttribute : Attribute")
    w.write_line("    {")
    line_cat_action = w.write_line("        public string ActionName { get; }")
    line_cat_lvl = w.write_line("        public int SeverityLevel { get; }")
    line_cat_ctor = w.write_line("        public AuditLogAttribute(string actionName, int severityLevel = 1)")
    w.write_line("        {")
    w.write_line("            ActionName = actionName;")
    w.write_line("            SeverityLevel = severityLevel;")
    w.write_line("        }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Core/Attributes/CustomAttributes.cs", w)

    model_types.append({
        "full_name": "GoldenShop.Core.Attributes.AuditLogAttribute",
        "name": "AuditLogAttribute",
        "namespace": "GoldenShop.Core.Attributes",
        "kind": "class",
        "file": "GoldenShop.Core/Attributes/CustomAttributes.cs",
        "line": line_cattr,
        "modifiers": ["public", "sealed"],
        "base_type": "Attribute"
    })
    model_members.append({"type_full_name": "GoldenShop.Core.Attributes.AuditLogAttribute", "name": "ActionName", "kind": "property", "line": line_cat_action, "file": "GoldenShop.Core/Attributes/CustomAttributes.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Attributes.AuditLogAttribute", "name": "SeverityLevel", "kind": "property", "line": line_cat_lvl, "file": "GoldenShop.Core/Attributes/CustomAttributes.cs"})
    model_members.append({"type_full_name": "GoldenShop.Core.Attributes.AuditLogAttribute", "name": ".ctor", "kind": "constructor", "line": line_cat_ctor, "file": "GoldenShop.Core/Attributes/CustomAttributes.cs"})

    # 3 more Core files: InventoryPolicy.cs, CustomerValidationPolicy.cs, PricingRule.cs
    for name in ["InventoryPolicy", "CustomerValidationPolicy", "PricingRule"]:
        w = LineCountingWriter()
        w.write_line("namespace GoldenShop.Core.Policies")
        w.write_line("{")
        t_line = w.write_line(f"    public class {name}")
        w.write_line("    {")
        m_line = w.write_line(f"        public bool Evaluate() => true;")
        w.write_line("    }")
        w.write_line("}")
        write_cs_file(f"GoldenShop.Core/Policies/{name}.cs", w)
        model_types.append({
            "full_name": f"GoldenShop.Core.Policies.{name}",
            "name": name,
            "namespace": "GoldenShop.Core.Policies",
            "kind": "class",
            "file": f"GoldenShop.Core/Policies/{name}.cs",
            "line": t_line,
            "modifiers": ["public"]
        })
        model_members.append({"type_full_name": f"GoldenShop.Core.Policies.{name}", "name": "Evaluate", "kind": "method", "line": m_line, "file": f"GoldenShop.Core/Policies/{name}.cs"})

    # ----------------------------------------------------
    # GoldenShop.Data (10 files)
    # ----------------------------------------------------
    # DapperContext.cs
    w = LineCountingWriter()
    w.write_line("using System.Data;")
    w.write_line("namespace GoldenShop.Data")
    w.write_line("{")
    line_dctx = w.write_line("    public class DapperContext")
    w.write_line("    {")
    line_dconn = w.write_line("        public string ConnectionString { get; set; }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Data/DapperContext.cs", w)
    model_types.append({"full_name": "GoldenShop.Data.DapperContext", "name": "DapperContext", "namespace": "GoldenShop.Data", "kind": "class", "file": "GoldenShop.Data/DapperContext.cs", "line": line_dctx, "modifiers": ["public"]})
    model_members.append({"type_full_name": "GoldenShop.Data.DapperContext", "name": "ConnectionString", "kind": "property", "line": line_dconn, "file": "GoldenShop.Data/DapperContext.cs"})

    # Repositories (CustomerRepository, ProductRepository, OrderRepository, CategoryRepository, UserRepository)
    for rname in ["CustomerRepository", "ProductRepository", "OrderRepository", "CategoryRepository", "UserRepository"]:
        w = LineCountingWriter()
        w.write_line("using System.Collections.Generic;")
        w.write_line("using System.Threading.Tasks;")
        w.write_line("namespace GoldenShop.Data.Repositories")
        w.write_line("{")
        t_line = w.write_line(f"    public class {rname}")
        w.write_line("    {")
        m1_line = w.write_line("        public async Task<int> CountAsync() { await Task.Yield(); return 1; }")
        w.write_line("    }")
        w.write_line("}")
        write_cs_file(f"GoldenShop.Data/Repositories/{rname}.cs", w)
        model_types.append({"full_name": f"GoldenShop.Data.Repositories.{rname}", "name": rname, "namespace": "GoldenShop.Data.Repositories", "kind": "class", "file": f"GoldenShop.Data/Repositories/{rname}.cs", "line": t_line, "modifiers": ["public"]})
        model_members.append({"type_full_name": f"GoldenShop.Data.Repositories.{rname}", "name": "CountAsync", "kind": "method", "line": m1_line, "file": f"GoldenShop.Data/Repositories/{rname}.cs"})

    # 4 Data Mappings: CustomerMap, ProductMap, OrderMap, CategoryMap
    for mname in ["CustomerMap", "ProductMap", "OrderMap", "CategoryMap"]:
        w = LineCountingWriter()
        w.write_line("namespace GoldenShop.Data.Mappings")
        w.write_line("{")
        t_line = w.write_line(f"    public class {mname}")
        w.write_line("    {")
        m_line = w.write_line("        public void Configure() { }")
        w.write_line("    }")
        w.write_line("}")
        write_cs_file(f"GoldenShop.Data/Mappings/{mname}.cs", w)
        model_types.append({"full_name": f"GoldenShop.Data.Mappings.{mname}", "name": mname, "namespace": "GoldenShop.Data.Mappings", "kind": "class", "file": f"GoldenShop.Data/Mappings/{mname}.cs", "line": t_line, "modifiers": ["public"]})
        model_members.append({"type_full_name": f"GoldenShop.Data.Mappings.{mname}", "name": "Configure", "kind": "method", "line": m_line, "file": f"GoldenShop.Data/Mappings/{mname}.cs"})

    # ----------------------------------------------------
    # GoldenShop.Web (38 files)
    # ----------------------------------------------------
    # SiteMaster.Master.cs & SiteMaster.Master.designer.cs (Partial class across 2 files)
    w = LineCountingWriter()
    w.write_line("using System;")
    w.write_line("using System.Web.UI;")
    w.write_line("namespace GoldenShop.Web")
    w.write_line("{")
    line_sm_part1 = w.write_line("    public partial class SiteMaster : MasterPage")
    w.write_line("    {")
    line_sm_load = w.write_line("        protected void Page_Load(object sender, EventArgs e) { }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Web/Site.Master.cs", w)

    w_des = LineCountingWriter()
    w_des.write_line("namespace GoldenShop.Web")
    w_des.write_line("{")
    line_sm_part2 = w_des.write_line("    public partial class SiteMaster")
    w_des.write_line("    {")
    line_sm_field = w_des.write_line("        protected global::System.Web.UI.WebControls.ContentPlaceHolder MainContent;")
    w_des.write_line("    }")
    w_des.write_line("}")
    write_cs_file("GoldenShop.Web/Site.Master.designer.cs", w_des)

    model_types.append({
        "full_name": "GoldenShop.Web.SiteMaster",
        "name": "SiteMaster",
        "namespace": "GoldenShop.Web",
        "kind": "class",
        "is_partial": True,
        "locations": [
            {"file": "GoldenShop.Web/Site.Master.cs", "line": line_sm_part1},
            {"file": "GoldenShop.Web/Site.Master.designer.cs", "line": line_sm_part2}
        ],
        "modifiers": ["public", "partial"],
        "base_type": "MasterPage"
    })
    model_members.append({"type_full_name": "GoldenShop.Web.SiteMaster", "name": "Page_Load", "kind": "method", "line": line_sm_load, "file": "GoldenShop.Web/Site.Master.cs"})
    model_members.append({"type_full_name": "GoldenShop.Web.SiteMaster", "name": "MainContent", "kind": "field", "line": line_sm_field, "file": "GoldenShop.Web/Site.Master.designer.cs"})

    # Global.asax.cs
    w = LineCountingWriter()
    w.write_line("using System;")
    w.write_line("using System.Web;")
    w.write_line("namespace GoldenShop.Web")
    w.write_line("{")
    line_global = w.write_line("    public class Global : HttpApplication")
    w.write_line("    {")
    line_g_start = w.write_line("        void Application_Start(object sender, EventArgs e) { }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Web/Global.asax.cs", w)
    model_types.append({"full_name": "GoldenShop.Web.Global", "name": "Global", "namespace": "GoldenShop.Web", "kind": "class", "file": "GoldenShop.Web/Global.asax.cs", "line": line_global, "modifiers": ["public"], "base_type": "HttpApplication"})
    model_members.append({"type_full_name": "GoldenShop.Web.Global", "name": "Application_Start", "kind": "method", "line": line_g_start, "file": "GoldenShop.Web/Global.asax.cs"})

    # 12 ASPX code-behind and designer files
    # Contains 2 more planted secrets in OrderHistory and AdminDashboard
    for p in aspx_pages:
        # Codebehind
        w = LineCountingWriter()
        w.write_line("using System;")
        w.write_line("using System.Web.UI;")
        w.write_line("namespace GoldenShop.Web.Pages")
        w.write_line("{")
        line_p_cb = w.write_line(f"    public partial class {p}Page : Page")
        w.write_line("    {")
        if p == "OrderHistory":
            line_sec5 = w.write_line('        private const string OrderHistoryApiToken = "FAKE_ORDER_HISTORY_SECRET_KEY_777";')
            model_planted_secrets.append({
                "file": f"GoldenShop.Web/{p}.aspx.cs",
                "secret_value": "FAKE_ORDER_HISTORY_SECRET_KEY_777",
                "category": "csharp_string_constant",
                "line": line_sec5
            })
            model_members.append({"type_full_name": f"GoldenShop.Web.Pages.{p}Page", "name": "OrderHistoryApiToken", "kind": "field", "line": line_sec5, "file": f"GoldenShop.Web/{p}.aspx.cs"})
        elif p == "AdminDashboard":
            line_sec6 = w.write_line('        protected string AdminMasterKey = "FAKE_ADMIN_DASHBOARD_MASTER_KEY_888";')
            model_planted_secrets.append({
                "file": f"GoldenShop.Web/{p}.aspx.cs",
                "secret_value": "FAKE_ADMIN_DASHBOARD_MASTER_KEY_888",
                "category": "csharp_string_constant",
                "line": line_sec6
            })
            model_members.append({"type_full_name": f"GoldenShop.Web.Pages.{p}Page", "name": "AdminMasterKey", "kind": "field", "line": line_sec6, "file": f"GoldenShop.Web/{p}.aspx.cs"})

        line_p_load = w.write_line("        protected void Page_Load(object sender, EventArgs e) { }")
        w.write_line("    }")
        w.write_line("}")
        write_cs_file(f"GoldenShop.Web/{p}.aspx.cs", w)

        # Designer
        w_des = LineCountingWriter()
        w_des.write_line("namespace GoldenShop.Web.Pages")
        w_des.write_line("{")
        line_p_des = w_des.write_line(f"    public partial class {p}Page")
        w_des.write_line("    {")
        line_p_lbl = w_des.write_line("        protected global::System.Web.UI.WebControls.Label TitleLabel;")
        w_des.write_line("    }")
        w_des.write_line("}")
        write_cs_file(f"GoldenShop.Web/{p}.aspx.designer.cs", w_des)

        model_types.append({
            "full_name": f"GoldenShop.Web.Pages.{p}Page",
            "name": f"{p}Page",
            "namespace": "GoldenShop.Web.Pages",
            "kind": "class",
            "is_partial": True,
            "locations": [
                {"file": f"GoldenShop.Web/{p}.aspx.cs", "line": line_p_cb},
                {"file": f"GoldenShop.Web/{p}.aspx.designer.cs", "line": line_p_des}
            ],
            "modifiers": ["public", "partial"],
            "base_type": "Page"
        })
        model_members.append({"type_full_name": f"GoldenShop.Web.Pages.{p}Page", "name": "Page_Load", "kind": "method", "line": line_p_load, "file": f"GoldenShop.Web/{p}.aspx.cs"})
        model_members.append({"type_full_name": f"GoldenShop.Web.Pages.{p}Page", "name": "TitleLabel", "kind": "field", "line": line_p_lbl, "file": f"GoldenShop.Web/{p}.aspx.designer.cs"})

    # 4 ASCX controls code-behind
    for cname in ["Header", "Footer", "Navigation", "CartWidget"]:
        w = LineCountingWriter()
        w.write_line("using System;")
        w.write_line("using System.Web.UI;")
        w.write_line("namespace GoldenShop.Web.Controls")
        w.write_line("{")
        t_line = w.write_line(f"    public partial class {cname} : UserControl")
        w.write_line("    {")
        m_line = w.write_line("        protected void Page_Load(object sender, EventArgs e) { }")
        w.write_line("    }")
        w.write_line("}")
        write_cs_file(f"GoldenShop.Web/{cname}.ascx.cs", w)
        model_types.append({"full_name": f"GoldenShop.Web.Controls.{cname}", "name": cname, "namespace": "GoldenShop.Web.Controls", "kind": "class", "file": f"GoldenShop.Web/{cname}.ascx.cs", "line": t_line, "modifiers": ["public", "partial"], "base_type": "UserControl"})
        model_members.append({"type_full_name": f"GoldenShop.Web.Controls.{cname}", "name": "Page_Load", "kind": "method", "line": m_line, "file": f"GoldenShop.Web/{cname}.ascx.cs"})

    # 2 ASHX code-behind (in Handlers)
    for hname in ["ProductImage", "ReportExport"]:
        w = LineCountingWriter()
        w.write_line("using System.Web;")
        w.write_line("namespace GoldenShop.Web.Handlers")
        w.write_line("{")
        t_line = w.write_line(f"    public class {hname}Handler : IHttpHandler")
        w.write_line("    {")
        m1_line = w.write_line("        public void ProcessRequest(HttpContext context) { }")
        m2_line = w.write_line("        public bool IsReusable => false;")
        w.write_line("    }")
        w.write_line("}")
        write_cs_file(f"GoldenShop.Web/Handlers/{hname}Handler.cs", w)
        model_types.append({"full_name": f"GoldenShop.Web.Handlers.{hname}Handler", "name": f"{hname}Handler", "namespace": "GoldenShop.Web.Handlers", "kind": "class", "file": f"GoldenShop.Web/Handlers/{hname}Handler.cs", "line": t_line, "modifiers": ["public"], "interfaces": ["IHttpHandler"]})
        model_members.append({"type_full_name": f"GoldenShop.Web.Handlers.{hname}Handler", "name": "ProcessRequest", "kind": "method", "line": m1_line, "file": f"GoldenShop.Web/Handlers/{hname}Handler.cs"})
        model_members.append({"type_full_name": f"GoldenShop.Web.Handlers.{hname}Handler", "name": "IsReusable", "kind": "property", "line": m2_line, "file": f"GoldenShop.Web/Handlers/{hname}Handler.cs"})

    # 1 ASMX code-behind (StockWebService.cs)
    w = LineCountingWriter()
    w.write_line("using System.Web.Services;")
    w.write_line("namespace GoldenShop.Web.Services")
    w.write_line("{")
    w.write_line("    [WebService(Namespace = \"http://tempuri.org/\")]")
    t_line = w.write_line("    public class StockWebService : WebService")
    w.write_line("    {")
    w.write_line("        [WebMethod]")
    m_line = w.write_line("        public int GetStock(int productId) => 100;")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Web/Services/StockWebService.cs", w)
    model_types.append({"full_name": "GoldenShop.Web.Services.StockWebService", "name": "StockWebService", "namespace": "GoldenShop.Web.Services", "kind": "class", "file": "GoldenShop.Web/Services/StockWebService.cs", "line": t_line, "modifiers": ["public"], "base_type": "WebService"})
    model_members.append({"type_full_name": "GoldenShop.Web.Services.StockWebService", "name": "GetStock", "kind": "method", "line": m_line, "file": "GoldenShop.Web/Services/StockWebService.cs"})

    # 1 Module: AuthenticationModule.cs
    w = LineCountingWriter()
    w.write_line("using System.Web;")
    w.write_line("namespace GoldenShop.Web.Modules")
    w.write_line("{")
    t_line = w.write_line("    public class AuthenticationModule : IHttpModule")
    w.write_line("    {")
    m1_line = w.write_line("        public void Init(HttpApplication context) { }")
    m2_line = w.write_line("        public void Dispose() { }")
    w.write_line("    }")
    w.write_line("}")
    write_cs_file("GoldenShop.Web/Modules/AuthenticationModule.cs", w)
    model_types.append({"full_name": "GoldenShop.Web.Modules.AuthenticationModule", "name": "AuthenticationModule", "namespace": "GoldenShop.Web.Modules", "kind": "class", "file": "GoldenShop.Web/Modules/AuthenticationModule.cs", "line": t_line, "modifiers": ["public"], "interfaces": ["IHttpModule"]})
    model_members.append({"type_full_name": "GoldenShop.Web.Modules.AuthenticationModule", "name": "Init", "kind": "method", "line": m1_line, "file": "GoldenShop.Web/Modules/AuthenticationModule.cs"})
    model_members.append({"type_full_name": "GoldenShop.Web.Modules.AuthenticationModule", "name": "Dispose", "kind": "method", "line": m2_line, "file": "GoldenShop.Web/Modules/AuthenticationModule.cs"})

    # Sort all model lists ordinally for 100% determinism
    model_projects.sort(key=lambda x: x["name"])
    model_files.sort(key=lambda x: x["path"])
    model_types.sort(key=lambda x: x["full_name"])
    model_members.sort(key=lambda x: (x["type_full_name"], x["name"], x["file"], x["line"]))
    model_config_entries.sort(key=lambda x: (x["file"], x["section"], x["key"]))
    model_planted_secrets.sort(key=lambda x: (x["file"], x["secret_value"]))
    model_reflection_patterns.sort(key=lambda x: (x["file"], x["line"]))
    model_exclusions.sort(key=lambda x: x["path"])
    model_errors.sort(key=lambda x: x["file"])

    expected_facts = {
        "projects": model_projects,
        "files": model_files,
        "types": model_types,
        "members": model_members,
        "config_entries": model_config_entries,
        "planted_secrets": model_planted_secrets,
        "reflection_patterns": model_reflection_patterns,
        "exclusions": model_exclusions,
        "syntax_errors": model_errors
    }

    # Write expected-facts.json
    facts_path = os.path.join(target_dir, "expected-facts.json")
    with open(facts_path, "w", encoding="utf-8") as f:
        json.dump(expected_facts, f, indent=2, sort_keys=True)

    # Write planted-secrets.json
    secrets_path = os.path.join(target_dir, "planted-secrets.json")
    with open(secrets_path, "w", encoding="utf-8") as f:
        json.dump(model_planted_secrets, f, indent=2, sort_keys=True)

    print(f"Generated GoldenShop fixture at {target_dir}")
    print(f"  Projects: {len(model_projects)}")
    print(f"  C# Files: {len(model_files)}")
    print(f"  Types: {len(model_types)}")
    print(f"  Members: {len(model_members)}")
    print(f"  Config Entries: {len(model_config_entries)}")
    print(f"  Planted Secrets: {len(model_planted_secrets)}")
    print(f"  Reflection Patterns: {len(model_reflection_patterns)}")

if __name__ == "__main__":
    import sys
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join("tests", "fixtures", "golden-webforms")
    generate_fixture(out_dir)
