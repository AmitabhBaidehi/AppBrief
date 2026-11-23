using System;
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
