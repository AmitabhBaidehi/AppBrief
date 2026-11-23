#!/usr/bin/env python3
"""
generate-golden-services.py
Generates the golden-services fixture for AppBrief:
- ASMX web services: [WebService], [WebMethod] with complex input/output types, code-behind + .asmx markup.
- WCF services: [ServiceContract], [OperationContract], IsOneWay, FaultContract, [DataContract]/[DataMember], .svc markup.
- System.serviceModel configuration in web.config / app.config: endpoints, bindings, behaviors, and 1 unresolved contract reference.
- Web API 2 controllers: ApiController base, [RoutePrefix], [Route], [HttpGet]/[HttpPost], HttpResponseMessage / IHttpActionResult.
- Planted fake secrets in config.
- Line-exact oracle expected-facts.json and planted-secrets.json.
- Deterministic, byte-identical output with LF line endings.
"""

import sys
import os
import json
import hashlib
from pathlib import Path

def write_file(path: Path, content: str):
    path.parent.mkdir(parents=True, exist_ok=True)
    content = content.replace('\r\n', '\n')
    path.write_bytes(content.encode('utf-8'))

def count_lines(text: str) -> int:
    return len(text.replace('\r\n', '\n').split('\n'))

def generate(target_dir: Path):
    target_dir.mkdir(parents=True, exist_ok=True)
    
    # Track facts
    contracts = []
    operations = []
    endpoints = []
    data_contracts = []
    web_api_controllers = []
    web_api_actions = []
    unresolved_endpoints = []
    
    # 1. Project: LegacyServices.Soap (WCF + ASMX, net48 old csproj)
    p1_dir = target_dir / "LegacyServices.Soap"
    p1_csproj = """<Project ToolsVersion="15.0" DefaultTargets="Build" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <Import Project="$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props" Condition="Exists('$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props')" />
  <PropertyGroup>
    <Configuration Condition=" '$(Configuration)' == '' ">Debug</Configuration>
    <Platform Condition=" '$(Platform)' == '' ">AnyCPU</Platform>
    <ProjectGuid>{A1111111-2222-3333-4444-555555555555}</ProjectGuid>
    <OutputType>Library</OutputType>
    <AppDesignerFolder>Properties</AppDesignerFolder>
    <RootNamespace>LegacyServices.Soap</RootNamespace>
    <AssemblyName>LegacyServices.Soap</AssemblyName>
    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>
    <FileAlignment>512</FileAlignment>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="System" />
    <Reference Include="System.Core" />
    <Reference Include="System.Runtime.Serialization" />
    <Reference Include="System.ServiceModel" />
    <Reference Include="System.ServiceModel.Web" />
    <Reference Include="System.Web" />
    <Reference Include="System.Web.Services" />
  </ItemGroup>
  <ItemGroup>
    <Compile Include="CalculatorService.asmx.cs">
      <DependentUpon>CalculatorService.asmx</DependentUpon>
    </Compile>
    <Compile Include="Contracts\\ICustomerService.cs" />
    <Compile Include="Contracts\\IOrderProcessingService.cs" />
    <Compile Include="Contracts\\IInventoryService.cs" />
    <Compile Include="CustomerService.svc.cs">
      <DependentUpon>CustomerService.svc</DependentUpon>
    </Compile>
    <Compile Include="OrderProcessingService.svc.cs">
      <DependentUpon>OrderProcessingService.svc</DependentUpon>
    </Compile>
    <Compile Include="InventoryService.svc.cs">
      <DependentUpon>InventoryService.svc</DependentUpon>
    </Compile>
  </ItemGroup>
  <ItemGroup>
    <Content Include="CalculatorService.asmx" />
    <Content Include="CustomerService.svc" />
    <Content Include="OrderProcessingService.svc" />
    <Content Include="InventoryService.svc" />
    <Content Include="Web.config" />
  </ItemGroup>
  <Import Project="$(MSBuildToolsPath)\\Microsoft.CSharp.targets" />
</Project>
"""
    write_file(p1_dir / "LegacyServices.Soap.csproj", p1_csproj)
    
    # ASMX: CalculatorService.asmx
    calc_asmx = '<%@ WebService Language="C#" CodeBehind="CalculatorService.asmx.cs" Class="LegacyServices.Soap.CalculatorService" %>\n'
    write_file(p1_dir / "CalculatorService.asmx", calc_asmx)
    
    # ASMX CodeBehind: CalculatorService.asmx.cs
    calc_cs = """using System;
using System.Web.Services;

namespace LegacyServices.Soap
{
    [WebService(Namespace = "http://tempuri.org/services/calculator")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    public class CalculatorService : WebService
    {
        [WebMethod(Description = "Performs addition")]
        public int Add(int a, int b)
        {
            return a + b;
        }

        [WebMethod(Description = "Performs subtraction")]
        public int Subtract(int a, int b)
        {
            return a - b;
        }

        [WebMethod(Description = "Computes complex calculation request")]
        public CalculationResult ComputeComplex(CalculationRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return new CalculationResult { Value = request.OperandA * request.OperandB, Status = "Success" };
        }

        [WebMethod]
        public void ResetState()
        {
        }

        [WebMethod(MessageName = "AddWithPrecision")]
        public double Add(double a, double b)
        {
            return a + b;
        }

        [WebMethod]
        public CalculationHistory GetHistory(int limit)
        {
            return new CalculationHistory { Count = limit };
        }
    }

    public class CalculationRequest
    {
        public double OperandA { get; set; }
        public double OperandB { get; set; }
        public string Operation { get; set; }
    }

    public class CalculationResult
    {
        public double Value { get; set; }
        public string Status { get; set; }
    }

    public class CalculationHistory
    {
        public int Count { get; set; }
    }
}
"""
    write_file(p1_dir / "CalculatorService.asmx.cs", calc_cs)
    contracts.append({
        "contract_type": "ASMX",
        "name": "CalculatorService",
        "namespace": "LegacyServices.Soap",
        "target_namespace": "http://tempuri.org/services/calculator",
        "relative_path": "LegacyServices.Soap/CalculatorService.asmx.cs",
        "line": 8
    })
    operations.extend([
        {"service": "CalculatorService", "name": "Add", "line": 11, "message_name": "Add", "is_one_way": False},
        {"service": "CalculatorService", "name": "Subtract", "line": 17, "message_name": "Subtract", "is_one_way": False},
        {"service": "CalculatorService", "name": "ComputeComplex", "line": 23, "message_name": "ComputeComplex", "is_one_way": False},
        {"service": "CalculatorService", "name": "ResetState", "line": 30, "message_name": "ResetState", "is_one_way": False},
        {"service": "CalculatorService", "name": "Add", "line": 35, "message_name": "AddWithPrecision", "is_one_way": False},
        {"service": "CalculatorService", "name": "GetHistory", "line": 41, "message_name": "GetHistory", "is_one_way": False}
    ])
    
    # WCF Contract 1: ICustomerService.cs
    cust_contract_cs = """using System;
using System.Runtime.Serialization;
using System.ServiceModel;

namespace LegacyServices.Soap.Contracts
{
    [ServiceContract(Namespace = "http://tempuri.org/services/customer", Name = "ICustomerService")]
    public interface ICustomerService
    {
        [OperationContract]
        [FaultContract(typeof(ServiceFaultDetail))]
        CustomerDto GetCustomer(int id);

        [OperationContract]
        void SaveCustomer(CustomerDto customer);

        [OperationContract(IsOneWay = true)]
        void NotifyCustomerUpdated(int id);
    }

    [DataContract(Namespace = "http://tempuri.org/services/customer/models")]
    public class CustomerDto
    {
        [DataMember]
        public int Id { get; set; }

        [DataMember(IsRequired = true)]
        public string Name { get; set; }

        [DataMember]
        public string Email { get; set; }
    }

    [DataContract]
    public class ServiceFaultDetail
    {
        [DataMember]
        public string ErrorCode { get; set; }

        [DataMember]
        public string Message { get; set; }
    }
}
"""
    write_file(p1_dir / "Contracts" / "ICustomerService.cs", cust_contract_cs)
    contracts.append({
        "contract_type": "WCF_ServiceContract",
        "name": "ICustomerService",
        "namespace": "LegacyServices.Soap.Contracts",
        "target_namespace": "http://tempuri.org/services/customer",
        "relative_path": "LegacyServices.Soap/Contracts/ICustomerService.cs",
        "line": 8
    })
    operations.extend([
        {"service": "ICustomerService", "name": "GetCustomer", "line": 12, "is_one_way": False, "fault_contract": "ServiceFaultDetail"},
        {"service": "ICustomerService", "name": "SaveCustomer", "line": 15, "is_one_way": False, "fault_contract": None},
        {"service": "ICustomerService", "name": "NotifyCustomerUpdated", "line": 18, "is_one_way": True, "fault_contract": None}
    ])
    data_contracts.extend([
        {"name": "CustomerDto", "namespace": "http://tempuri.org/services/customer/models", "relative_path": "LegacyServices.Soap/Contracts/ICustomerService.cs", "line": 22},
        {"name": "ServiceFaultDetail", "namespace": "", "relative_path": "LegacyServices.Soap/Contracts/ICustomerService.cs", "line": 36}
    ])
    
    # WCF Contract 2: IOrderProcessingService.cs
    order_contract_cs = """using System;
using System.Runtime.Serialization;
using System.ServiceModel;

namespace LegacyServices.Soap.Contracts
{
    [ServiceContract(Namespace = "http://tempuri.org/services/orders")]
    public interface IOrderProcessingService
    {
        [OperationContract]
        OrderResult SubmitOrder(OrderSubmission submission);

        [OperationContract]
        OrderStatus CheckStatus(string orderNumber);

        [OperationContract(IsOneWay = true)]
        void CancelOrder(string orderNumber);
    }

    [DataContract]
    public class OrderSubmission
    {
        [DataMember]
        public string OrderNumber { get; set; }
        [DataMember]
        public decimal TotalAmount { get; set; }
    }

    [DataContract]
    public class OrderResult
    {
        [DataMember]
        public bool Success { get; set; }
        [DataMember]
        public string ConfirmationId { get; set; }
    }

    public enum OrderStatus
    {
        Pending,
        Processing,
        Shipped,
        Cancelled
    }
}
"""
    write_file(p1_dir / "Contracts" / "IOrderProcessingService.cs", order_contract_cs)
    contracts.append({
        "contract_type": "WCF_ServiceContract",
        "name": "IOrderProcessingService",
        "namespace": "LegacyServices.Soap.Contracts",
        "target_namespace": "http://tempuri.org/services/orders",
        "relative_path": "LegacyServices.Soap/Contracts/IOrderProcessingService.cs",
        "line": 8
    })
    operations.extend([
        {"service": "IOrderProcessingService", "name": "SubmitOrder", "line": 11, "is_one_way": False, "fault_contract": None},
        {"service": "IOrderProcessingService", "name": "CheckStatus", "line": 14, "is_one_way": False, "fault_contract": None},
        {"service": "IOrderProcessingService", "name": "CancelOrder", "line": 17, "is_one_way": True, "fault_contract": None}
    ])
    data_contracts.extend([
        {"name": "OrderSubmission", "namespace": "", "relative_path": "LegacyServices.Soap/Contracts/IOrderProcessingService.cs", "line": 21},
        {"name": "OrderResult", "namespace": "", "relative_path": "LegacyServices.Soap/Contracts/IOrderProcessingService.cs", "line": 30}
    ])

    # WCF Contract 3: IInventoryService.cs
    inv_contract_cs = """using System;
using System.ServiceModel;

namespace LegacyServices.Soap.Contracts
{
    [ServiceContract]
    public interface IInventoryService
    {
        [OperationContract]
        int CheckStock(string sku);

        [OperationContract]
        void ReserveStock(string sku, int count);
    }
}
"""
    write_file(p1_dir / "Contracts" / "IInventoryService.cs", inv_contract_cs)
    contracts.append({
        "contract_type": "WCF_ServiceContract",
        "name": "IInventoryService",
        "namespace": "LegacyServices.Soap.Contracts",
        "target_namespace": "",
        "relative_path": "LegacyServices.Soap/Contracts/IInventoryService.cs",
        "line": 7
    })
    operations.extend([
        {"service": "IInventoryService", "name": "CheckStock", "line": 10, "is_one_way": False, "fault_contract": None},
        {"service": "IInventoryService", "name": "ReserveStock", "line": 13, "is_one_way": False, "fault_contract": None}
    ])

    # WCF SVC implementations
    cust_svc = '<%@ ServiceHost Language="C#" Debug="true" Service="LegacyServices.Soap.CustomerService" CodeBehind="CustomerService.svc.cs" %>\n'
    write_file(p1_dir / "CustomerService.svc", cust_svc)
    cust_svc_cs = """using System;
using LegacyServices.Soap.Contracts;

namespace LegacyServices.Soap
{
    public class CustomerService : ICustomerService
    {
        public CustomerDto GetCustomer(int id) => new CustomerDto { Id = id, Name = "Acme Corp" };
        public void SaveCustomer(CustomerDto customer) { }
        public void NotifyCustomerUpdated(int id) { }
    }
}
"""
    write_file(p1_dir / "CustomerService.svc.cs", cust_svc_cs)

    order_svc = '<%@ ServiceHost Language="C#" Debug="true" Service="LegacyServices.Soap.OrderProcessingService" CodeBehind="OrderProcessingService.svc.cs" %>\n'
    write_file(p1_dir / "OrderProcessingService.svc", order_svc)
    order_svc_cs = """using System;
using LegacyServices.Soap.Contracts;

namespace LegacyServices.Soap
{
    public class OrderProcessingService : IOrderProcessingService
    {
        public OrderResult SubmitOrder(OrderSubmission submission) => new OrderResult { Success = true, ConfirmationId = "CONF-101" };
        public OrderStatus CheckStatus(string orderNumber) => OrderStatus.Processing;
        public void CancelOrder(string orderNumber) { }
    }
}
"""
    write_file(p1_dir / "OrderProcessingService.svc.cs", order_svc_cs)

    inv_svc = '<%@ ServiceHost Language="C#" Debug="true" Service="LegacyServices.Soap.InventoryService" CodeBehind="InventoryService.svc.cs" %>\n'
    write_file(p1_dir / "InventoryService.svc", inv_svc)
    inv_svc_cs = """using System;
using LegacyServices.Soap.Contracts;

namespace LegacyServices.Soap
{
    public class InventoryService : IInventoryService
    {
        public int CheckStock(string sku) => 42;
        public void ReserveStock(string sku, int count) { }
    }
}
"""
    write_file(p1_dir / "InventoryService.svc.cs", inv_svc_cs)

    # Web.config with system.serviceModel and 1 unresolved contract
    web_config = """<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <appSettings>
    <add key="ServiceApiKey" value="SEC-SOAP-998877665544332211" />
  </appSettings>
  <system.serviceModel>
    <services>
      <service name="LegacyServices.Soap.CustomerService" behaviorConfiguration="ServiceBehavior">
        <endpoint address="" binding="basicHttpBinding" contract="LegacyServices.Soap.Contracts.ICustomerService" />
        <endpoint address="mex" binding="mexHttpBinding" contract="IMetadataExchange" />
      </service>
      <service name="LegacyServices.Soap.OrderProcessingService">
        <endpoint address="" binding="wsHttpBinding" contract="LegacyServices.Soap.Contracts.IOrderProcessingService" />
      </service>
      <service name="LegacyServices.Soap.InventoryService">
        <endpoint address="" binding="netTcpBinding" contract="LegacyServices.Soap.Contracts.IInventoryService" />
      </service>
      <service name="LegacyServices.Soap.GhostService">
        <endpoint address="" binding="basicHttpBinding" contract="LegacyServices.Soap.Contracts.IMissingRemoteContract" />
      </service>
    </services>
    <behaviors>
      <serviceBehaviors>
        <behavior name="ServiceBehavior">
          <serviceMetadata httpGetEnabled="true" />
          <serviceDebug includeExceptionDetailInFaults="true" />
        </behavior>
      </serviceBehaviors>
    </behaviors>
  </system.serviceModel>
</configuration>
"""
    write_file(p1_dir / "Web.config", web_config)
    endpoints.extend([
        {"service": "LegacyServices.Soap.CustomerService", "binding": "basicHttpBinding", "contract": "LegacyServices.Soap.Contracts.ICustomerService", "address": "", "line": 9},
        {"service": "LegacyServices.Soap.CustomerService", "binding": "mexHttpBinding", "contract": "IMetadataExchange", "address": "mex", "line": 10},
        {"service": "LegacyServices.Soap.OrderProcessingService", "binding": "wsHttpBinding", "contract": "LegacyServices.Soap.Contracts.IOrderProcessingService", "address": "", "line": 13},
        {"service": "LegacyServices.Soap.InventoryService", "binding": "netTcpBinding", "contract": "LegacyServices.Soap.Contracts.IInventoryService", "address": "", "line": 16},
        {"service": "LegacyServices.Soap.GhostService", "binding": "basicHttpBinding", "contract": "LegacyServices.Soap.Contracts.IMissingRemoteContract", "address": "", "line": 19}
    ])
    unresolved_endpoints.append({
        "service": "LegacyServices.Soap.GhostService",
        "contract": "LegacyServices.Soap.Contracts.IMissingRemoteContract",
        "reason": "Contract interface not found in solution source"
    })

    # 2. Project: ModernServices.WebApi (Web API 2, net48 old csproj)
    p2_dir = target_dir / "ModernServices.WebApi"
    p2_csproj = """<Project ToolsVersion="15.0" DefaultTargets="Build" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <Import Project="$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props" Condition="Exists('$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props')" />
  <PropertyGroup>
    <Configuration Condition=" '$(Configuration)' == '' ">Debug</Configuration>
    <Platform Condition=" '$(Platform)' == '' ">AnyCPU</Platform>
    <ProjectGuid>{B2222222-3333-4444-5555-666666666666}</ProjectGuid>
    <OutputType>Library</OutputType>
    <AppDesignerFolder>Properties</AppDesignerFolder>
    <RootNamespace>ModernServices.WebApi</RootNamespace>
    <AssemblyName>ModernServices.WebApi</AssemblyName>
    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>
    <FileAlignment>512</FileAlignment>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="System" />
    <Reference Include="System.Core" />
    <Reference Include="System.Net.Http" />
    <Reference Include="System.Web.Http" />
    <Reference Include="System.Web.Http.WebHost" />
  </ItemGroup>
  <ItemGroup>
    <Compile Include="App_Start\\WebApiConfig.cs" />
    <Compile Include="Controllers\\ProductsApiController.cs" />
    <Compile Include="Controllers\\InvoicesApiController.cs" />
    <Compile Include="Controllers\\ReportsApiController.cs" />
  </ItemGroup>
  <Import Project="$(MSBuildToolsPath)\\Microsoft.CSharp.targets" />
</Project>
"""
    write_file(p2_dir / "ModernServices.WebApi.csproj", p2_csproj)

    webapi_config_cs = """using System.Web.Http;

namespace ModernServices.WebApi
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            config.MapHttpAttributeRoutes();

            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );
        }
    }
}
"""
    write_file(p2_dir / "App_Start" / "WebApiConfig.cs", webapi_config_cs)

    # Controller 1: ProductsApiController
    products_cs = """using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Web.Http;

namespace ModernServices.WebApi.Controllers
{
    [RoutePrefix("api/v1/products")]
    public class ProductsApiController : ApiController
    {
        [HttpGet]
        [Route("")]
        public IEnumerable<string> GetAll()
        {
            return new[] { "Widget", "Gadget" };
        }

        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            if (id <= 0) return BadRequest();
            return Ok(new { Id = id, Name = "Widget" });
        }

        [HttpPost]
        [Route("")]
        public HttpResponseMessage Create([FromBody] string name)
        {
            return Request.CreateResponse(HttpStatusCode.Created, name);
        }

        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            return StatusCode(HttpStatusCode.NoContent);
        }
    }
}
"""
    write_file(p2_dir / "Controllers" / "ProductsApiController.cs", products_cs)
    web_api_controllers.append({
        "name": "ProductsApiController",
        "route_prefix": "api/v1/products",
        "relative_path": "ModernServices.WebApi/Controllers/ProductsApiController.cs",
        "line": 9
    })
    web_api_actions.extend([
        {"controller": "ProductsApiController", "name": "GetAll", "verb": "GET", "route": "api/v1/products", "line": 13},
        {"controller": "ProductsApiController", "name": "GetById", "verb": "GET", "route": "api/v1/products/{id:int}", "line": 20},
        {"controller": "ProductsApiController", "name": "Create", "verb": "POST", "route": "api/v1/products", "line": 28},
        {"controller": "ProductsApiController", "name": "Delete", "verb": "DELETE", "route": "api/v1/products/{id:int}", "line": 35}
    ])

    # Controller 2: InvoicesApiController
    invoices_cs = """using System.Web.Http;

namespace ModernServices.WebApi.Controllers
{
    [RoutePrefix("api/invoices")]
    public class InvoicesApiController : ApiController
    {
        [HttpGet]
        [Route("pending")]
        public IHttpActionResult GetPending()
        {
            return Ok();
        }

        [HttpPost]
        [Route("{id}/pay")]
        public IHttpActionResult Pay(int id)
        {
            return Ok();
        }
    }
}
"""
    write_file(p2_dir / "Controllers" / "InvoicesApiController.cs", invoices_cs)
    web_api_controllers.append({
        "name": "InvoicesApiController",
        "route_prefix": "api/invoices",
        "relative_path": "ModernServices.WebApi/Controllers/InvoicesApiController.cs",
        "line": 7
    })
    web_api_actions.extend([
        {"controller": "InvoicesApiController", "name": "GetPending", "verb": "GET", "route": "api/invoices/pending", "line": 11},
        {"controller": "InvoicesApiController", "name": "Pay", "verb": "POST", "route": "api/invoices/{id}/pay", "line": 18}
    ])

    # Controller 3: ReportsApiController (conventional route fallback)
    reports_cs = """using System.Web.Http;

namespace ModernServices.WebApi.Controllers
{
    public class ReportsApiController : ApiController
    {
        public IHttpActionResult Get()
        {
            return Ok();
        }

        public IHttpActionResult Post([FromBody] string title)
        {
            return Ok();
        }
    }
}
"""
    write_file(p2_dir / "Controllers" / "ReportsApiController.cs", reports_cs)
    web_api_controllers.append({
        "name": "ReportsApiController",
        "route_prefix": None,
        "relative_path": "ModernServices.WebApi/Controllers/ReportsApiController.cs",
        "line": 5
    })
    web_api_actions.extend([
        {"controller": "ReportsApiController", "name": "Get", "verb": "GET", "route": "api/reports", "line": 7},
        {"controller": "ReportsApiController", "name": "Post", "verb": "POST", "route": "api/reports", "line": 12}
    ])

    # Solution file
    sln_content = """Microsoft Visual Studio Solution File, Format Version 12.00
# Visual Studio Version 17
VisualStudioVersion = 17.0.31903.59
MinimumVisualStudioVersion = 10.0.40219.1
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "LegacyServices.Soap", "LegacyServices.Soap\\LegacyServices.Soap.csproj", "{A1111111-2222-3333-4444-555555555555}"
EndProject
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "ModernServices.WebApi", "ModernServices.WebApi\\ModernServices.WebApi.csproj", "{B2222222-3333-4444-5555-666666666666}"
EndProject
Global
\tGlobalSection(SolutionConfigurationPlatforms) = preSolution
\t\tDebug|Any CPU = Debug|Any CPU
\t\tRelease|Any CPU = Release|Any CPU
\tEndGlobalSection
\tGlobalSection(ProjectConfigurationPlatforms) = postSolution
\t\t{A1111111-2222-3333-4444-555555555555}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
\t\t{A1111111-2222-3333-4444-555555555555}.Debug|Any CPU.Build.0 = Debug|Any CPU
\t\t{B2222222-3333-4444-5555-666666666666}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
\t\t{B2222222-3333-4444-5555-666666666666}.Debug|Any CPU.Build.0 = Debug|Any CPU
\tEndGlobalSection
EndGlobal
"""
    write_file(target_dir / "golden-services.sln", sln_content)

    # Secrets
    planted_secrets = [
        {
            "id": "SEC-01",
            "type": "api_key",
            "file": "LegacyServices.Soap/Web.config",
            "line": 4,
            "raw_value": "SEC-SOAP-998877665544332211"
        }
    ]
    write_file(target_dir / "planted-secrets.json", json.dumps(planted_secrets, indent=2, sort_keys=True) + "\n")

    # Oracle expected-facts.json
    expected_facts = {
        "fixture": "golden-services",
        "description": "ASMX web methods, WCF contracts and endpoints, Web API 2 controllers, planted secrets",
        "service_contracts": sorted(contracts, key=lambda x: (x["contract_type"], x["name"])),
        "operations": sorted(operations, key=lambda x: (x["service"], x["name"], x.get("line", 0))),
        "data_contracts": sorted(data_contracts, key=lambda x: x["name"]),
        "config_endpoints": sorted(endpoints, key=lambda x: (x["service"], x["contract"], x["binding"])),
        "unresolved_endpoints": sorted(unresolved_endpoints, key=lambda x: (x["service"], x["contract"])),
        "web_api_controllers": sorted(web_api_controllers, key=lambda x: x["name"]),
        "web_api_actions": sorted(web_api_actions, key=lambda x: (x["controller"], x["name"], x["route"]))
    }
    write_file(target_dir / "expected-facts.json", json.dumps(expected_facts, indent=2, sort_keys=True) + "\n")
    print(f"Generated golden-services with {len(contracts)} contracts, {len(operations)} operations, {len(endpoints)} endpoints, {len(web_api_controllers)} Web API controllers.")

if __name__ == "__main__":
    out_dir = Path("tests/fixtures/golden-services")
    if len(sys.argv) > 1:
        out_dir = Path(sys.argv[1])
    generate(out_dir)
