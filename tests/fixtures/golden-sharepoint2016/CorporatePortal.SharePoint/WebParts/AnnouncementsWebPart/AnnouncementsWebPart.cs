using System;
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
