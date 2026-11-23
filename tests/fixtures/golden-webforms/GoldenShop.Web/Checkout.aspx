<%@ Page Title="Checkout" Language="C#" AutoEventWireup="true" CodeBehind="Checkout.aspx.cs" Inherits="GoldenShop.Web.Pages.CheckoutPage" MasterPageFile="~/Site.Master" %>
<asp:Content ID="CheckoutContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Wizard ID="CheckoutWizard" runat="server" ActiveStepIndex="0">
        <WizardSteps>
            <asp:WizardStep ID="ShippingStep" runat="server" Title="Shipping">
                <asp:TextBox ID="AddressBox" runat="server" />
            </asp:WizardStep>
            <asp:WizardStep ID="PaymentStep" runat="server" Title="Payment">
                <asp:TextBox ID="CardNumberBox" runat="server" data-secret="FAKE_CHECKOUT_TEST_KEY_333" />
                <asp:Button ID="ConfirmOrderButton" runat="server" Text="Confirm Order" OnClick="ConfirmOrder_Click" />
            </asp:WizardStep>
        </WizardSteps>
    </asp:Wizard>
</asp:Content>
