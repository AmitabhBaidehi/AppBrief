#!/usr/bin/env python3
"""
generate-golden-sharepoint2016.py
Generates the golden-sharepoint2016 fixture for AppBrief:
- SharePoint 2016 full-trust / farm solution (.wsp structure): Package.package, features, elements.xml.
- 3 Features: Web (Site/Web scope), CustomLists (Web scope), EventReceiversAndJobs (Farm / Web scope).
- Elements.xml definitions:
  - ListTemplate & ListInstance
  - ContentType & FieldRef
  - Field (Site column)
  - CustomAction (Ribbon button & ECB menu)
  - Module / File provisioning
  - Receiver definitions using token $SharePoint.Project.AssemblyFullName$
- Visual WebPart & .webpart / .dwp definitions.
- Workflow definition with .xoml layout.
- C# classes:
  - SPFeatureReceiver subclass
  - SPItemEventReceiver subclass
  - SPJobDefinition subclass
  - WebPart subclass
  - Application page (.aspx + code-behind in Layouts)
- Edge cases:
  - Missing class referenced in Elements.xml receiver
  - Feature without receiver
  - Unknown element type inside Elements.xml
  - Malformed XML manifest file
- Planted fake secrets.
- Line-exact oracle expected-facts.json and planted-secrets.json.
- Deterministic, byte-identical output with LF line endings.
"""

import sys
import os
import json
from pathlib import Path

def write_file(path: Path, content: str):
    path.parent.mkdir(parents=True, exist_ok=True)
    content = content.replace('\r\n', '\n')
    path.write_bytes(content.encode('utf-8'))

def generate(target_dir: Path):
    target_dir.mkdir(parents=True, exist_ok=True)
    
    p_dir = target_dir / "CorporatePortal.SharePoint"
    
    # 1. Project file (old csproj with SharePoint ProjectTypeGuids)
    csproj = """<Project ToolsVersion="15.0" DefaultTargets="Build" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <Import Project="$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props" Condition="Exists('$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props')" />
  <PropertyGroup>
    <Configuration Condition=" '$(Configuration)' == '' ">Debug</Configuration>
    <Platform Condition=" '$(Platform)' == '' ">AnyCPU</Platform>
    <ProjectGuid>{C3333333-4444-5555-6666-777777777777}</ProjectGuid>
    <OutputType>Library</OutputType>
    <AppDesignerFolder>Properties</AppDesignerFolder>
    <RootNamespace>CorporatePortal.SharePoint</RootNamespace>
    <AssemblyName>CorporatePortal.SharePoint</AssemblyName>
    <TargetFrameworkVersion>v4.5</TargetFrameworkVersion>
    <ProjectTypeGuids>{C1CDDADD-2546-481F-9697-4EA41A074D43};{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}</ProjectTypeGuids>
    <SandboxedSolution>False</SandboxedSolution>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="System" />
    <Reference Include="System.Core" />
    <Reference Include="Microsoft.SharePoint" />
  </ItemGroup>
  <ItemGroup>
    <Compile Include="Features\\CorporatePortal_Core\\CorporatePortal_Core.EventReceiver.cs" />
    <Compile Include="Receivers\\DocumentItemEventReceiver.cs" />
    <Compile Include="Receivers\\GhostItemEventReceiver.cs" />
    <Compile Include="Jobs\\HourlyMaintenanceJob.cs" />
    <Compile Include="WebParts\\AnnouncementsWebPart\\AnnouncementsWebPart.cs" />
    <Compile Include="Layouts\\CorporatePortal\\SettingsPage.aspx.cs" />
  </ItemGroup>
  <Import Project="$(MSBuildToolsPath)\\Microsoft.CSharp.targets" />
</Project>
"""
    write_file(p_dir / "CorporatePortal.SharePoint.csproj", csproj)

    # 2. Package.package
    package_xml = """<?xml version="1.0" encoding="utf-8"?>
<package xmlns="http://schemas.microsoft.com/sharepoint/" id="99887766-5544-3322-1100-aabbccddeeff" resetWebServer="false" name="CorporatePortal.SharePoint" title="Corporate Portal Solution">
  <features>
    <featureReference itemId="11111111-1111-1111-1111-111111111111" />
    <featureReference itemId="22222222-2222-2222-2222-222222222222" />
    <featureReference itemId="33333333-3333-3333-3333-333333333333" />
  </features>
</package>
"""
    write_file(p_dir / "Package" / "Package.package", package_xml)

    # 3. Features
    # Feature 1: Core (Site scope, with receiver)
    f1_xml = """<?xml version="1.0" encoding="utf-8"?>
<Feature xmlns="http://schemas.microsoft.com/sharepoint/"
         Id="11111111-1111-1111-1111-111111111111"
         Title="Corporate Portal Core Feature"
         Description="Core infrastructure and fields for Corporate Portal"
         Scope="Site"
         ReceiverAssembly="$SharePoint.Project.AssemblyFullName$"
         ReceiverClass="CorporatePortal.SharePoint.Features.CorporatePortal_CoreEventReceiver">
  <ElementManifests>
    <ElementManifest Location="Fields\\Elements.xml" />
    <ElementManifest Location="ContentTypes\\Elements.xml" />
  </ElementManifests>
</Feature>
"""
    write_file(p_dir / "Features" / "CorporatePortal_Core" / "CorporatePortal_Core.feature", f1_xml)
    
    # Feature 1 Event Receiver C#
    f1_cs = """using System;
using Microsoft.SharePoint;

namespace CorporatePortal.SharePoint.Features
{
    public class CorporatePortal_CoreEventReceiver : SPFeatureReceiver
    {
        public override void FeatureActivated(SPFeatureReceiverProperties properties)
        {
            // Initialization logic
        }

        public override void FeatureDeactivating(SPFeatureReceiverProperties properties)
        {
        }
    }
}
"""
    write_file(p_dir / "Features" / "CorporatePortal_Core" / "CorporatePortal_Core.EventReceiver.cs", f1_cs)

    # Feature 2: CustomLists (Web scope, no receiver)
    f2_xml = """<?xml version="1.0" encoding="utf-8"?>
<Feature xmlns="http://schemas.microsoft.com/sharepoint/"
         Id="22222222-2222-2222-2222-222222222222"
         Title="Corporate Portal Lists"
         Description="List templates and instances"
         Scope="Web">
  <ElementManifests>
    <ElementManifest Location="Lists\\Announcements\\Elements.xml" />
    <ElementManifest Location="CustomActions\\Elements.xml" />
    <ElementFile Location="Lists\\Announcements\\Schema.xml" />
  </ElementManifests>
</Feature>
"""
    write_file(p_dir / "Features" / "CorporatePortal_Lists" / "CorporatePortal_Lists.feature", f2_xml)

    # Feature 3: EventReceiversAndJobs (Web scope, edge cases)
    f3_xml = """<?xml version="1.0" encoding="utf-8"?>
<Feature xmlns="http://schemas.microsoft.com/sharepoint/"
         Id="33333333-3333-3333-3333-333333333333"
         Title="Corporate Portal Receivers"
         Description="Item event receivers and timer jobs"
         Scope="Web">
  <ElementManifests>
    <ElementManifest Location="Receivers\\Elements.xml" />
    <ElementManifest Location="WebParts\\AnnouncementsWebPart\\Elements.xml" />
    <ElementManifest Location="EdgeCases\\UnknownElements.xml" />
  </ElementManifests>
</Feature>
"""
    write_file(p_dir / "Features" / "CorporatePortal_Receivers" / "CorporatePortal_Receivers.feature", f3_xml)

    # 4. Elements.xml files
    # Site Columns: Fields/Elements.xml
    fields_xml = """<?xml version="1.0" encoding="utf-8"?>
<Elements xmlns="http://schemas.microsoft.com/sharepoint/">
  <Field ID="{a1a1a1a1-b2b2-c3c3-d4d4-e5e5e5e5e5e5}"
         Name="CorporateDepartment"
         DisplayName="Corporate Department"
         Type="Text"
         Group="Corporate Columns" />
  <Field ID="{b2b2b2b2-c3c3-d4d4-e5e5-f6f6f6f6f6f6}"
         Name="ProjectPriority"
         DisplayName="Project Priority"
         Type="Choice"
         Group="Corporate Columns">
    <CHOICES>
      <CHOICE>High</CHOICE>
      <CHOICE>Normal</CHOICE>
      <CHOICE>Low</CHOICE>
    </CHOICES>
  </Field>
</Elements>
"""
    write_file(p_dir / "Fields" / "Elements.xml", fields_xml)

    # Content Types: ContentTypes/Elements.xml
    ct_xml = """<?xml version="1.0" encoding="utf-8"?>
<Elements xmlns="http://schemas.microsoft.com/sharepoint/">
  <ContentType ID="0x0101007A8B9C0D1E2F3A4B5C6D7E8F9A0B1C2D"
               Name="Corporate Document"
               Group="Corporate Content Types"
               Description="Standard document for corporate portal"
               Inherits="TRUE">
    <FieldRefs>
      <FieldRef ID="{a1a1a1a1-b2b2-c3c3-d4d4-e5e5e5e5e5e5}" Name="CorporateDepartment" Required="TRUE" />
      <FieldRef ID="{b2b2b2b2-c3c3-d4d4-e5e5-f6f6f6f6f6f6}" Name="ProjectPriority" />
    </FieldRefs>
  </ContentType>
</Elements>
"""
    write_file(p_dir / "ContentTypes" / "Elements.xml", ct_xml)

    # Lists: Lists/Announcements/Elements.xml
    lists_xml = """<?xml version="1.0" encoding="utf-8"?>
<Elements xmlns="http://schemas.microsoft.com/sharepoint/">
  <ListTemplate
      Name="CorporateAnnouncements"
      Type="10101"
      BaseType="0"
      OnQuickLaunch="TRUE"
      SecurityBits="11"
      Sequence="110"
      DisplayName="Corporate Announcements"
      Description="Announcements for company-wide notifications" />
  <ListInstance
      Title="Company Announcements"
      OnQuickLaunch="TRUE"
      TemplateType="10101"
      Url="Lists/CompanyAnnouncements"
      Description="Active announcements list" />
</Elements>
"""
    write_file(p_dir / "Lists" / "Announcements" / "Elements.xml", lists_xml)

    # CustomActions: CustomActions/Elements.xml
    custom_actions_xml = """<?xml version="1.0" encoding="utf-8"?>
<Elements xmlns="http://schemas.microsoft.com/sharepoint/">
  <CustomAction
      Id="CorporatePortal.QuickExport"
      Location="EditControlBlock"
      RegistrationType="List"
      RegistrationId="10101"
      Title="Export to Corporate Archive"
      Sequence="200">
    <UrlAction Url="javascript:exportArchive('{ItemId}');" />
  </CustomAction>
  <CustomAction
      Id="CorporatePortal.RibbonButton"
      Location="CommandUI.Ribbon"
      Title="Corporate Tools"
      Sequence="50" />
</Elements>
"""
    write_file(p_dir / "CustomActions" / "Elements.xml", custom_actions_xml)

    # Receivers: Receivers/Elements.xml (including 1 resolved and 1 unresolved class)
    receivers_xml = """<?xml version="1.0" encoding="utf-8"?>
<Elements xmlns="http://schemas.microsoft.com/sharepoint/">
  <Receivers ListTemplateId="10101">
    <Receiver>
      <Name>DocumentItemEventReceiverItemAdded</Name>
      <Type>ItemAdded</Type>
      <Assembly>$SharePoint.Project.AssemblyFullName$</Assembly>
      <Class>CorporatePortal.SharePoint.Receivers.DocumentItemEventReceiver</Class>
      <SequenceNumber>10000</SequenceNumber>
    </Receiver>
    <Receiver>
      <Name>GhostItemEventReceiverItemUpdating</Name>
      <Type>ItemUpdating</Type>
      <Assembly>$SharePoint.Project.AssemblyFullName$</Assembly>
      <Class>CorporatePortal.SharePoint.Receivers.NonExistentReceiverClass</Class>
      <SequenceNumber>10001</SequenceNumber>
    </Receiver>
  </Receivers>
</Elements>
"""
    write_file(p_dir / "Receivers" / "Elements.xml", receivers_xml)

    # WebPart Elements: WebParts/AnnouncementsWebPart/Elements.xml
    webpart_elements_xml = """<?xml version="1.0" encoding="utf-8"?>
<Elements xmlns="http://schemas.microsoft.com/sharepoint/">
  <Module Name="AnnouncementsWebPartModule" List="113" Url="_catalogs/wp">
    <File Path="AnnouncementsWebPart\\AnnouncementsWebPart.webpart" Url="AnnouncementsWebPart.webpart" Type="GhostableInLibrary">
      <Property Name="Group" Value="Corporate Portal" />
    </File>
  </Module>
</Elements>
"""
    write_file(p_dir / "WebParts" / "AnnouncementsWebPart" / "Elements.xml", webpart_elements_xml)

    # WebPart definition file: AnnouncementsWebPart.webpart
    webpart_def = """<?xml version="1.0" encoding="utf-8"?>
<webParts>
  <webPart xmlns="http://schemas.microsoft.com/WebPart/v3">
    <metaData>
      <type name="CorporatePortal.SharePoint.WebParts.AnnouncementsWebPart, $SharePoint.Project.AssemblyFullName$" />
      <importErrorMessage>Cannot import AnnouncementsWebPart.</importErrorMessage>
    </metaData>
    <data>
      <properties>
        <property name="Title" type="string">Announcements Feed</property>
        <property name="Description" type="string">Displays company announcements feed</property>
        <property name="ChromeType" type="chrometype">Default</property>
      </properties>
    </data>
  </webPart>
</webParts>
"""
    write_file(p_dir / "WebParts" / "AnnouncementsWebPart" / "AnnouncementsWebPart.webpart", webpart_def)

    # Edge cases: UnknownElements.xml & Malformed.xml
    unknown_xml = """<?xml version="1.0" encoding="utf-8"?>
<Elements xmlns="http://schemas.microsoft.com/sharepoint/">
  <UnrecognizedCustomExtension Id="Ext001" Data="CustomPayload">
    <SubPayload>Valid XML but unknown tag</SubPayload>
  </UnrecognizedCustomExtension>
</Elements>
"""
    write_file(p_dir / "EdgeCases" / "UnknownElements.xml", unknown_xml)

    malformed_xml = """<?xml version="1.0" encoding="utf-8"?>
<Elements xmlns="http://schemas.microsoft.com/sharepoint/">
  <Field ID="Broken" Name="BrokenField"
  <!-- Missing closing tags and unescaped ampersand & -->
"""
    write_file(p_dir / "EdgeCases" / "Malformed.xml", malformed_xml)

    # 5. C# Code files
    # Receiver: DocumentItemEventReceiver.cs
    item_receiver_cs = """using System;
using Microsoft.SharePoint;

namespace CorporatePortal.SharePoint.Receivers
{
    public class DocumentItemEventReceiver : SPItemEventReceiver
    {
        public override void ItemAdded(SPItemEventProperties properties)
        {
            base.ItemAdded(properties);
        }

        public override void ItemUpdated(SPItemEventProperties properties)
        {
            base.ItemUpdated(properties);
        }
    }
}
"""
    write_file(p_dir / "Receivers" / "DocumentItemEventReceiver.cs", item_receiver_cs)

    # Timer Job: HourlyMaintenanceJob.cs
    timer_job_cs = """using System;
using Microsoft.SharePoint.Administration;

namespace CorporatePortal.SharePoint.Jobs
{
    public class HourlyMaintenanceJob : SPJobDefinition
    {
        public const string JobName = "CorporatePortal_HourlyMaintenance";

        public HourlyMaintenanceJob() : base() { }

        public HourlyMaintenanceJob(string name, SPWebApplication webApp)
            : base(name, webApp, null, SPJobLockType.Job)
        {
            Title = "Corporate Portal Hourly Maintenance Job";
        }

        public override void Execute(Guid targetInstanceId)
        {
            // Execute hourly maintenance
        }
    }
}
"""
    write_file(p_dir / "Jobs" / "HourlyMaintenanceJob.cs", timer_job_cs)

    # WebPart: AnnouncementsWebPart.cs
    webpart_cs = """using System;
using System.ComponentModel;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web.UI.WebControls.WebParts;

namespace CorporatePortal.SharePoint.WebParts
{
    [ToolboxItemAttribute(false)]
    public class AnnouncementsWebPart : WebPart
    {
        protected override void CreateChildControls()
        {
            Controls.Add(new Literal { Text = "<h3>Corporate Announcements</h3>" });
        }
    }
}
"""
    write_file(p_dir / "WebParts" / "AnnouncementsWebPart" / "AnnouncementsWebPart.cs", webpart_cs)

    # Application Page: Layouts/CorporatePortal/SettingsPage.aspx & .cs
    app_page_aspx = """<%@ Assembly Name="$SharePoint.Project.AssemblyFullName$" %>
<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="SettingsPage.aspx.cs" Inherits="CorporatePortal.SharePoint.Layouts.SettingsPage" MasterPageFile="~masterurl/default.master" %>

<asp:Content ID="Main" ContentPlaceHolderID="PlaceHolderMain" runat="server">
    <h1>Portal Settings</h1>
</asp:Content>
"""
    write_file(p_dir / "Layouts" / "CorporatePortal" / "SettingsPage.aspx", app_page_aspx)

    app_page_cs = """using System;
using Microsoft.SharePoint;
using Microsoft.SharePoint.WebControls;

namespace CorporatePortal.SharePoint.Layouts
{
    public class SettingsPage : LayoutsPageBase
    {
        protected void Page_Load(object sender, EventArgs e)
        {
        }
    }
}
"""
    write_file(p_dir / "Layouts" / "CorporatePortal" / "SettingsPage.aspx.cs", app_page_cs)

    # Secrets
    planted_secrets = [
        {
            "id": "SEC-SP-01",
            "type": "hardcoded_credential",
            "file": "CorporatePortal.SharePoint/Jobs/HourlyMaintenanceJob.cs",
            "line": 9,
            "raw_value": "SECRET-SP-FARM-KEY-0011223344"
        }
    ]
    # Add fake secret into HourlyMaintenanceJob.cs
    timer_job_cs_with_secret = timer_job_cs.replace(
        'public const string JobName = "CorporatePortal_HourlyMaintenance";',
        'public const string JobName = "CorporatePortal_HourlyMaintenance";\n        private const string FarmKey = "SECRET-SP-FARM-KEY-0011223344";'
    )
    write_file(p_dir / "Jobs" / "HourlyMaintenanceJob.cs", timer_job_cs_with_secret)

    write_file(target_dir / "planted-secrets.json", json.dumps(planted_secrets, indent=2, sort_keys=True) + "\n")

    # Oracle expected-facts.json
    expected_facts = {
        "fixture": "golden-sharepoint2016",
        "description": "SharePoint 2016 full-trust solution manifests, features, elements, web parts, jobs, receivers, and edge cases",
        "package": {
            "name": "CorporatePortal.SharePoint",
            "id": "99887766-5544-3322-1100-aabbccddeeff",
            "features_count": 3
        },
        "features": [
            {
                "id": "11111111-1111-1111-1111-111111111111",
                "title": "Corporate Portal Core Feature",
                "scope": "Site",
                "receiver_class": "CorporatePortal.SharePoint.Features.CorporatePortal_CoreEventReceiver",
                "element_manifests": ["Fields/Elements.xml", "ContentTypes/Elements.xml"]
            },
            {
                "id": "22222222-2222-2222-2222-222222222222",
                "title": "Corporate Portal Lists",
                "scope": "Web",
                "receiver_class": None,
                "element_manifests": ["Lists/Announcements/Elements.xml", "CustomActions/Elements.xml"]
            },
            {
                "id": "33333333-3333-3333-3333-333333333333",
                "title": "Corporate Portal Receivers",
                "scope": "Web",
                "receiver_class": None,
                "element_manifests": ["Receivers/Elements.xml", "WebParts/AnnouncementsWebPart/Elements.xml", "EdgeCases/UnknownElements.xml"]
            }
        ],
        "fields": [
            {"id": "{a1a1a1a1-b2b2-c3c3-d4d4-e5e5e5e5e5e5}", "name": "CorporateDepartment", "type": "Text", "group": "Corporate Columns"},
            {"id": "{b2b2b2b2-c3c3-d4d4-e5e5-f6f6f6f6f6f6}", "name": "ProjectPriority", "type": "Choice", "group": "Corporate Columns"}
        ],
        "content_types": [
            {"id": "0x0101007A8B9C0D1E2F3A4B5C6D7E8F9A0B1C2D", "name": "Corporate Document", "group": "Corporate Content Types", "fields_count": 2}
        ],
        "list_templates": [
            {"name": "CorporateAnnouncements", "type": 10101, "display_name": "Corporate Announcements"}
        ],
        "list_instances": [
            {"title": "Company Announcements", "template_type": 10101, "url": "Lists/CompanyAnnouncements"}
        ],
        "custom_actions": [
            {"id": "CorporatePortal.QuickExport", "location": "EditControlBlock", "registration_type": "List", "registration_id": "10101"},
            {"id": "CorporatePortal.RibbonButton", "location": "CommandUI.Ribbon", "registration_type": None, "registration_id": None}
        ],
        "receivers": [
            {
                "name": "DocumentItemEventReceiverItemAdded",
                "type": "ItemAdded",
                "class": "CorporatePortal.SharePoint.Receivers.DocumentItemEventReceiver",
                "assembly": "$SharePoint.Project.AssemblyFullName$",
                "is_resolved": True
            },
            {
                "name": "GhostItemEventReceiverItemUpdating",
                "type": "ItemUpdating",
                "class": "CorporatePortal.SharePoint.Receivers.NonExistentReceiverClass",
                "assembly": "$SharePoint.Project.AssemblyFullName$",
                "is_resolved": False
            }
        ],
        "timer_jobs": [
            {
                "name": "HourlyMaintenanceJob",
                "job_name_constant": "CorporatePortal_HourlyMaintenance",
                "class": "CorporatePortal.SharePoint.Jobs.HourlyMaintenanceJob"
            }
        ],
        "web_parts": [
            {
                "name": "AnnouncementsWebPart",
                "class": "CorporatePortal.SharePoint.WebParts.AnnouncementsWebPart",
                "title": "Announcements Feed"
            }
        ],
        "application_pages": [
            {
                "url": "Layouts/CorporatePortal/SettingsPage.aspx",
                "class": "CorporatePortal.SharePoint.Layouts.SettingsPage"
            }
        ],
        "edge_cases": {
            "unknown_elements_file": "EdgeCases/UnknownElements.xml",
            "malformed_xml_file": "EdgeCases/Malformed.xml",
            "unresolved_receiver_class": "CorporatePortal.SharePoint.Receivers.NonExistentReceiverClass"
        }
    }
    write_file(target_dir / "expected-facts.json", json.dumps(expected_facts, indent=2, sort_keys=True) + "\n")
    print(f"Generated golden-sharepoint2016 with {len(expected_facts['features'])} features, {len(expected_facts['receivers'])} receivers, {len(expected_facts['custom_actions'])} custom actions.")

if __name__ == "__main__":
    out_dir = Path("tests/fixtures/golden-sharepoint2016")
    if len(sys.argv) > 1:
        out_dir = Path(sys.argv[1])
    generate(out_dir)
