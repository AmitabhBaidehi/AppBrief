<?xml version="1.0" encoding="utf-8"?>
<Feature xmlns="http://schemas.microsoft.com/sharepoint/"
         Id="11111111-1111-1111-1111-111111111111"
         Title="Corporate Portal Core Feature"
         Description="Core infrastructure and fields for Corporate Portal"
         Scope="Site"
         ReceiverAssembly="$SharePoint.Project.AssemblyFullName$"
         ReceiverClass="CorporatePortal.SharePoint.Features.CorporatePortal_CoreEventReceiver">
  <ElementManifests>
    <ElementManifest Location="Fields\Elements.xml" />
    <ElementManifest Location="ContentTypes\Elements.xml" />
  </ElementManifests>
</Feature>
