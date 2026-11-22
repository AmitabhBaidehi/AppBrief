# Milestone M1e Detailed Findings Diagnosis

Comprehensive inventory and spatial classification of all audit findings across fixtures and layout strategies.

## Findings Summary: At-Port vs. Mid-Path

| Check ID | At-Port (<= 12px from Port) | Mid-Path (> 12px) | Total Occurrences |
| :--- | :---: | :---: | :---: |
| A1a-LABEL-TOUCH-OWN | 20 | 12 | 32 |
| A1a-LABEL-TOUCH-OWN-PADDED | 0 | 6 | 6 |
| A1b-LABEL-TOUCH-OTHER | 5 | 4 | 9 |
| A1c-NODE-TEXT-TOUCH | 0 | 82 | 82 |
| A1d-GROUP-TITLE-TOUCH | 0 | 6 | 6 |
| A3-COLLINEAR-BORDER | 5 | 0 | 5 |
| A4-SHARED-TRACK | 35 | 0 | 35 |
| A6-TEXT-OVERFLOW | 0 | 18 | 18 |
| A7-DETOUR-RATIO | 0 | 3 | 3 |
| A8-ORTHOGONALITY | 0 | 76 | 76 |

## Detailed Findings Log

| Fixture | Strategy | Check ID | Connector | Other Element | Location | Penetration (px) | Coords / Details |
| :--- | :--- | :--- | :--- | :--- | :---: | :---: | :--- |
| ref-01-project-dependency | inhouse | A8-ORTHOGONALITY | prj_app->prj_diagrams | none | mid-path | 0.0 |  |
| ref-01-project-dependency | inhouse | A1c-NODE-TEXT-TOUCH | prj_documents->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | inhouse | A1c-NODE-TEXT-TOUCH | prj_ext_db->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | inhouse | A1c-NODE-TEXT-TOUCH | prj_factstore->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | inhouse | A1c-NODE-TEXT-TOUCH | prj_pipeline->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | inhouse | A1c-NODE-TEXT-TOUCH | prj_pipeline->prj_core | prj_core:AppBrief.Core | mid-path | 0.0 |  |
| ref-01-project-dependency | inhouse | A1c-NODE-TEXT-TOUCH | prj_security->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | inhouse | A4-SHARED-TRACK | prj_diagrams->prj_contracts | prj_ext_code->prj_contracts | at-port | 0.0 | conn1_len=5,conn2_len=5 |
| ref-01-project-dependency | msagl_hybrid | A1c-NODE-TEXT-TOUCH | prj_diagrams->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl_hybrid | A1c-NODE-TEXT-TOUCH | prj_documents->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl_hybrid | A1c-NODE-TEXT-TOUCH | prj_ext_db->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl_hybrid | A1c-NODE-TEXT-TOUCH | prj_pipeline->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl_hybrid | A1c-NODE-TEXT-TOUCH | prj_pipeline->prj_core | prj_core:AppBrief.Core | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl_hybrid | A1c-NODE-TEXT-TOUCH | prj_security->prj_contracts | prj_contracts:AppBrief.Contracts | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl_hybrid | A3-COLLINEAR-BORDER | prj_factstore->prj_contracts | prj_contracts | at-port | 0.0 | shape=(679.0,280.0,153.0,48.0) |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_app->prj_documents | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_core->prj_contracts | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_diagrams->prj_contracts | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_documents->prj_contracts | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_ext_code->prj_contracts | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_ext_code->prj_contracts | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_ext_db->prj_contracts | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_factstore->prj_contracts | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_factstore->prj_contracts | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_factstore->prj_core | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_pipeline->prj_core | none | mid-path | 0.0 |  |
| ref-01-project-dependency | msagl | A8-ORTHOGONALITY | prj_security->prj_contracts | none | mid-path | 0.0 |  |
| ref-02-technology-stack | inhouse | A1d-GROUP-TITLE-TOUCH | t_mvc->t_core_pipeline | group_BusinessAndServices:Business  | mid-path | 0.0 |  |
| ref-02-technology-stack | inhouse | A1d-GROUP-TITLE-TOUCH | t_mvc->t_core_pipeline | group_BusinessAndServices:Business  | mid-path | 0.0 |  |
| ref-02-technology-stack | inhouse | A3-COLLINEAR-BORDER | t_core_pipeline->t_sp | t_core_pipeline | at-port | 0.0 | shape=(64.0,272.0,127.0,38.0) |
| ref-02-technology-stack | inhouse | A4-SHARED-TRACK | t_core_pipeline->t_msagl | t_core_pipeline->t_roslyn | at-port | 0.0 | conn1_len=6,conn2_len=6 |
| ref-02-technology-stack | inhouse | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_wcf | at-port | 0.0 | conn1_len=9,conn2_len=7 |
| ref-02-technology-stack | inhouse | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_sp | at-port | 0.0 | conn1_len=9,conn2_len=10 |
| ref-02-technology-stack | inhouse | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_sqlite | at-port | 0.0 | conn1_len=9,conn2_len=7 |
| ref-02-technology-stack | inhouse | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_wcf | at-port | 0.0 | conn1_len=9,conn2_len=7 |
| ref-02-technology-stack | inhouse | A4-SHARED-TRACK | t_core_pipeline->t_sp | t_core_pipeline->t_wcf | at-port | 0.0 | conn1_len=10,conn2_len=7 |
| ref-02-technology-stack | inhouse | A4-SHARED-TRACK | t_dacfx->t_sql | t_roslyn->t_dacfx | at-port | 0.0 | conn1_len=2,conn2_len=7 |
| ref-02-technology-stack | inhouse | A7-DETOUR-RATIO | t_roslyn->t_dacfx | none | mid-path | 0.0 |  |
| ref-02-technology-stack | msagl_hybrid | A1d-GROUP-TITLE-TOUCH | t_mvc->t_core_pipeline | group_BusinessAndServices:Business  | mid-path | 0.0 |  |
| ref-02-technology-stack | msagl_hybrid | A1d-GROUP-TITLE-TOUCH | t_mvc->t_core_pipeline | group_BusinessAndServices:Business  | mid-path | 0.0 |  |
| ref-02-technology-stack | msagl_hybrid | A3-COLLINEAR-BORDER | t_core_pipeline->t_sp | t_core_pipeline | at-port | 0.0 | shape=(64.0,272.0,127.0,38.0) |
| ref-02-technology-stack | msagl_hybrid | A4-SHARED-TRACK | t_core_pipeline->t_msagl | t_core_pipeline->t_roslyn | at-port | 0.0 | conn1_len=6,conn2_len=6 |
| ref-02-technology-stack | msagl_hybrid | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_wcf | at-port | 0.0 | conn1_len=9,conn2_len=7 |
| ref-02-technology-stack | msagl_hybrid | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_sp | at-port | 0.0 | conn1_len=9,conn2_len=10 |
| ref-02-technology-stack | msagl_hybrid | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_sqlite | at-port | 0.0 | conn1_len=9,conn2_len=7 |
| ref-02-technology-stack | msagl_hybrid | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_wcf | at-port | 0.0 | conn1_len=9,conn2_len=7 |
| ref-02-technology-stack | msagl_hybrid | A4-SHARED-TRACK | t_core_pipeline->t_sp | t_core_pipeline->t_wcf | at-port | 0.0 | conn1_len=10,conn2_len=7 |
| ref-02-technology-stack | msagl_hybrid | A4-SHARED-TRACK | t_dacfx->t_sql | t_roslyn->t_dacfx | at-port | 0.0 | conn1_len=2,conn2_len=7 |
| ref-02-technology-stack | msagl_hybrid | A7-DETOUR-RATIO | t_roslyn->t_dacfx | none | mid-path | 0.0 |  |
| ref-02-technology-stack | msagl | A1d-GROUP-TITLE-TOUCH | t_mvc->t_core_pipeline | group_BusinessAndServices:Business  | mid-path | 0.0 |  |
| ref-02-technology-stack | msagl | A1d-GROUP-TITLE-TOUCH | t_mvc->t_core_pipeline | group_BusinessAndServices:Business  | mid-path | 0.0 |  |
| ref-02-technology-stack | msagl | A3-COLLINEAR-BORDER | t_core_pipeline->t_sp | t_core_pipeline | at-port | 0.0 | shape=(64.0,272.0,127.0,38.0) |
| ref-02-technology-stack | msagl | A4-SHARED-TRACK | t_core_pipeline->t_msagl | t_core_pipeline->t_roslyn | at-port | 0.0 | conn1_len=6,conn2_len=6 |
| ref-02-technology-stack | msagl | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_wcf | at-port | 0.0 | conn1_len=9,conn2_len=7 |
| ref-02-technology-stack | msagl | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_sp | at-port | 0.0 | conn1_len=9,conn2_len=10 |
| ref-02-technology-stack | msagl | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_sqlite | at-port | 0.0 | conn1_len=9,conn2_len=7 |
| ref-02-technology-stack | msagl | A4-SHARED-TRACK | t_core_pipeline->t_openxml | t_core_pipeline->t_wcf | at-port | 0.0 | conn1_len=9,conn2_len=7 |
| ref-02-technology-stack | msagl | A4-SHARED-TRACK | t_core_pipeline->t_sp | t_core_pipeline->t_wcf | at-port | 0.0 | conn1_len=10,conn2_len=7 |
| ref-02-technology-stack | msagl | A4-SHARED-TRACK | t_dacfx->t_sql | t_roslyn->t_dacfx | at-port | 0.0 | conn1_len=2,conn2_len=7 |
| ref-02-technology-stack | msagl | A7-DETOUR-RATIO | t_roslyn->t_dacfx | none | mid-path | 0.0 |  |
| ref-03-erd-overview | inhouse | A1c-NODE-TEXT-TOUCH | sa_auth->sa_audit | sa_audit:System Audit & Compliance  | mid-path | 0.0 |  |
| ref-03-erd-overview | inhouse | A1c-NODE-TEXT-TOUCH | sa_billing->sa_notifications | sa_notifications:Notification Dispa | mid-path | 0.0 |  |
| ref-03-erd-overview | inhouse | A1c-NODE-TEXT-TOUCH | sa_customers->sa_orders | sa_orders:Sales Order Fulfillment & | mid-path | 0.0 |  |
| ref-03-erd-overview | inhouse | A1a-LABEL-TOUCH-OWN-PADDED | sa_integrations->sa_orders | sa_integrations->sa_orders:Webhooks | mid-path | 57.0 | box=(494.2,159.3,57.0,10.6) |
| ref-03-erd-overview | inhouse | A1a-LABEL-TOUCH-OWN-PADDED | sa_orders->sa_billing | sa_orders->sa_billing:1:1 | mid-path | 10.62 | box=(293.5,262.9,11.0,10.6) |
| ref-03-erd-overview | inhouse | A1c-NODE-TEXT-TOUCH | sa_orders->sa_catalog | sa_catalog:Product Catalog & Pricin | mid-path | 0.0 |  |
| ref-03-erd-overview | inhouse | A1b-LABEL-TOUCH-OTHER | sa_orders->sa_customers | sa_integrations->sa_orders:Webhooks | at-port | 10.62 | box=(494.2,159.3,57.0,10.6) |
| ref-03-erd-overview | inhouse | A1c-NODE-TEXT-TOUCH | sa_orders->sa_inventory | sa_inventory:Warehouse Inventory &  | mid-path | 0.0 |  |
| ref-03-erd-overview | inhouse | A1c-NODE-TEXT-TOUCH | sa_orders->sa_inventory | sa_inventory:Control | mid-path | 0.0 |  |
| ref-03-erd-overview | inhouse | A4-SHARED-TRACK | sa_customers->sa_orders | sa_orders->sa_customers | at-port | 0.0 | conn1_len=3,conn2_len=4 |
| ref-03-erd-overview | msagl_hybrid | A1c-NODE-TEXT-TOUCH | sa_auth->sa_audit | sa_audit:System Audit & Compliance  | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl_hybrid | A1a-LABEL-TOUCH-OWN-PADDED | sa_billing->sa_notifications | sa_billing->sa_notifications:Emits | mid-path | 30.0 | box=(485.4,354.0,30.0,10.6) |
| ref-03-erd-overview | msagl_hybrid | A1b-LABEL-TOUCH-OTHER | sa_billing->sa_reports | sa_billing->sa_notifications:Emits | mid-path | 10.9 | box=(485.4,354.0,30.0,10.6) |
| ref-03-erd-overview | msagl_hybrid | A1c-NODE-TEXT-TOUCH | sa_billing->sa_reports | sa_reports:Analytics & Reporting Da | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl_hybrid | A1b-LABEL-TOUCH-OTHER | sa_billing->sa_reports | sa_billing->sa_notifications:Emits | mid-path | 10.9 | box=(485.4,354.0,30.0,10.6) |
| ref-03-erd-overview | msagl_hybrid | A1c-NODE-TEXT-TOUCH | sa_customers->sa_orders | sa_orders:Sales Order Fulfillment & | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl_hybrid | A1a-LABEL-TOUCH-OWN | sa_integrations->sa_orders | sa_integrations->sa_orders:Webhooks | mid-path | 0.0 | box=(204.0,148.9,57.0,10.6) |
| ref-03-erd-overview | msagl_hybrid | A1c-NODE-TEXT-TOUCH | sa_orders->sa_catalog | sa_catalog:Product Catalog & Pricin | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl_hybrid | A1c-NODE-TEXT-TOUCH | sa_orders->sa_inventory | sa_inventory:Warehouse Inventory &  | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl_hybrid | A3-COLLINEAR-BORDER | sa_orders->sa_inventory | sa_orders | at-port | 0.0 | shape=(167.5,192.9,248.0,48.0) |
| ref-03-erd-overview | msagl_hybrid | A4-SHARED-TRACK | sa_billing->sa_notifications | sa_billing->sa_reports | at-port | 0.0 | conn1_len=5,conn2_len=5 |
| ref-03-erd-overview | msagl_hybrid | A4-SHARED-TRACK | sa_customers->sa_orders | sa_orders->sa_customers | at-port | 0.0 | conn1_len=3,conn2_len=4 |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_billing->sa_notifications | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_billing->sa_reports | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_catalog->sa_inventory | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_customers->sa_orders | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_customers->sa_orders | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_integrations->sa_orders | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_orders->sa_billing | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_orders->sa_customers | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_orders->sa_customers | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A8-ORTHOGONALITY | sa_orders->sa_inventory | none | mid-path | 0.0 |  |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_auth->sa_audit | sa_auth->sa_audit:Logs | at-port | 10.62 | box=(1013.5,351.4,26.0,10.6) |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_billing->sa_notifications | sa_billing->sa_notifications:Emits | at-port | 7.5 | box=(640.6,374.4,32.5,10.6) |
| ref-03-erd-overview | msagl | A1b-LABEL-TOUCH-OTHER | sa_billing->sa_notifications | sa_billing->sa_reports:Feeds | at-port | 6.48 | box=(620.9,374.4,32.5,10.6) |
| ref-03-erd-overview | msagl | A1b-LABEL-TOUCH-OTHER | sa_billing->sa_reports | sa_billing->sa_notifications:Emits | at-port | 6.48 | box=(640.6,374.4,32.5,10.6) |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_billing->sa_reports | sa_billing->sa_reports:Feeds | at-port | 7.5 | box=(620.9,374.4,32.5,10.6) |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_catalog->sa_inventory | sa_catalog->sa_inventory:1:1 | at-port | 7.5 | box=(221.0,289.2,19.5,10.6) |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_customers->sa_orders | sa_orders->sa_customers:Refunds Cyc | at-port | 25.75 | box=(409.0,147.3,84.5,10.6) |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_integrations->sa_orders | sa_integrations->sa_orders:Webhooks | at-port | 7.5 | box=(144.0,181.1,52.0,10.6) |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_orders->sa_billing | sa_orders->sa_billing:1:1 | at-port | 7.5 | box=(635.8,196.5,19.5,10.6) |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_orders->sa_catalog | sa_orders->sa_catalog:N:M | at-port | 10.62 | box=(362.8,258.7,19.5,10.6) |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_orders->sa_customers | sa_orders->sa_customers:Refunds Cyc | at-port | 7.5 | box=(409.0,147.3,84.5,10.6) |
| ref-03-erd-overview | msagl | A1a-LABEL-TOUCH-OWN | sa_orders->sa_inventory | sa_orders->sa_inventory:Allocates | at-port | 21.75 | box=(185.0,204.4,58.5,10.6) |
| ref-04-erd-subject-area | inhouse | A1a-LABEL-TOUCH-OWN | tbl_categories->tbl_categories | tbl_categories->tbl_categories:Self | mid-path | 0.0 | box=(707.5,470.4,38.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1a-LABEL-TOUCH-OWN | tbl_categories->tbl_categories | tbl_categories->tbl_categories:Self | mid-path | 0.0 | box=(707.5,470.4,38.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1a-LABEL-TOUCH-OWN | tbl_categories->tbl_categories | tbl_categories->tbl_categories:Self | mid-path | 0.0 | box=(707.5,470.4,38.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_customers->tbl_addresses | tbl_addresses:PK AddressId (int, no | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_customers->tbl_addresses | tbl_addresses:   AddressLine1 (nvar | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_customers->tbl_addresses | tbl_addresses:   City (nvarchar(80) | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_customers->tbl_addresses | tbl_addresses:   City (nvarchar(80) | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_order_audit->tbl_orders | tbl_orders:PK OrderId (bigint, not  | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_order_audit->tbl_orders | tbl_orders:FK CustomerId (int, not  | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_order_audit->tbl_orders | tbl_orders:   OrderNumber (varchar( | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_order_audit->tbl_orders | tbl_orders:   OrderDate (datetime2, | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_order_audit->tbl_orders | tbl_orders:   OrderStatusId (int, n | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_order_audit->tbl_orders | tbl_orders:   TotalAmount (decimal( | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_order_audit->tbl_orders | tbl_orders:   TotalAmount (decimal( | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1b-LABEL-TOUCH-OTHER | tbl_order_items->tbl_orders | tbl_order_notes->tbl_orders:N:1 | at-port | 7.5 | box=(255.5,320.6,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1b-LABEL-TOUCH-OTHER | tbl_order_items->tbl_orders | tbl_order_notes->tbl_orders:N:1 | at-port | 7.5 | box=(255.5,320.6,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1a-LABEL-TOUCH-OWN | tbl_order_items->tbl_products | tbl_order_items->tbl_products:N:1 | mid-path | 0.0 | box=(800.8,316.4,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1a-LABEL-TOUCH-OWN-PADDED | tbl_order_notes->tbl_orders | tbl_order_notes->tbl_orders:N:1 | mid-path | 10.62 | box=(255.5,320.6,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_orders->tbl_customers | tbl_customers:Customers | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_orders->tbl_customers | tbl_customers:PK CustomerId (int, n | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_orders->tbl_customers | tbl_customers:   CustomerNumber (nv | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_orders->tbl_customers | tbl_customers:   CompanyName (nvarc | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1a-LABEL-TOUCH-OWN-PADDED | tbl_orders->tbl_order_status | tbl_orders->tbl_order_status:N:1 | mid-path | 10.62 | box=(264.5,501.4,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1a-LABEL-TOUCH-OWN | tbl_payments->tbl_orders | tbl_payments->tbl_orders:N:1 | mid-path | 0.0 | box=(392.5,227.3,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1b-LABEL-TOUCH-OTHER | tbl_payments->tbl_orders | tbl_shipments->tbl_orders:N:1 | mid-path | 15.0 | box=(516.2,235.3,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_payments->tbl_orders | tbl_orders:   OrderDate (datetime2, | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1c-NODE-TEXT-TOUCH | tbl_payments->tbl_orders | tbl_orders:   OrderDate (datetime2, | mid-path | 0.0 |  |
| ref-04-erd-subject-area | inhouse | A1a-LABEL-TOUCH-OWN | tbl_product_price_history->tbl_products | tbl_product_price_history->tbl_prod | mid-path | 0.0 | box=(879.2,399.6,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1b-LABEL-TOUCH-OTHER | tbl_shipments->tbl_orders | tbl_payments->tbl_orders:N:1 | mid-path | 0.0 | box=(392.5,227.3,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A1a-LABEL-TOUCH-OWN-PADDED | tbl_shipments->tbl_orders | tbl_shipments->tbl_orders:N:1 | mid-path | 15.0 | box=(516.2,235.3,15.0,10.6) |
| ref-04-erd-subject-area | inhouse | A4-SHARED-TRACK | tbl_order_items->tbl_orders | tbl_order_notes->tbl_orders | at-port | 0.0 | conn1_len=5,conn2_len=5 |
| ref-04-erd-subject-area | inhouse | A4-SHARED-TRACK | tbl_payments->tbl_orders | tbl_shipments->tbl_orders | at-port | 0.0 | conn1_len=5,conn2_len=5 |
| ref-04-erd-subject-area | msagl_hybrid | A1a-LABEL-TOUCH-OWN | tbl_categories->tbl_categories | tbl_categories->tbl_categories:Self | mid-path | 0.0 | box=(1186.5,463.4,38.0,10.6) |
| ref-04-erd-subject-area | msagl_hybrid | A1a-LABEL-TOUCH-OWN | tbl_categories->tbl_categories | tbl_categories->tbl_categories:Self | mid-path | 0.0 | box=(1186.5,463.4,38.0,10.6) |
| ref-04-erd-subject-area | msagl_hybrid | A1a-LABEL-TOUCH-OWN | tbl_categories->tbl_categories | tbl_categories->tbl_categories:Self | mid-path | 0.0 | box=(1186.5,463.4,38.0,10.6) |
| ref-04-erd-subject-area | msagl_hybrid | A1c-NODE-TEXT-TOUCH | tbl_customers->tbl_addresses | tbl_addresses:PK AddressId (int, no | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl_hybrid | A1c-NODE-TEXT-TOUCH | tbl_customers->tbl_addresses | tbl_addresses:   AddressLine1 (nvar | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl_hybrid | A1c-NODE-TEXT-TOUCH | tbl_customers->tbl_addresses | tbl_addresses:   City (nvarchar(80) | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl_hybrid | A1c-NODE-TEXT-TOUCH | tbl_customers->tbl_addresses | tbl_addresses:   City (nvarchar(80) | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl_hybrid | A1a-LABEL-TOUCH-OWN | tbl_order_items->tbl_orders | tbl_order_items->tbl_orders:N:1 | mid-path | 0.0 | box=(850.2,237.6,15.0,10.6) |
| ref-04-erd-subject-area | msagl_hybrid | A1c-NODE-TEXT-TOUCH | tbl_order_items->tbl_products | tbl_products:PK ProductId (int, not | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl_hybrid | A1a-LABEL-TOUCH-OWN | tbl_order_notes->tbl_orders | tbl_order_notes->tbl_orders:N:1 | mid-path | 0.0 | box=(305.0,404.1,15.0,10.6) |
| ref-04-erd-subject-area | msagl_hybrid | A1c-NODE-TEXT-TOUCH | tbl_products->tbl_categories | tbl_categories:PK CategoryId (int,  | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl_hybrid | A1c-NODE-TEXT-TOUCH | tbl_products->tbl_categories | tbl_categories:PK CategoryId (int,  | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl_hybrid | A1c-NODE-TEXT-TOUCH | tbl_shipments->tbl_orders | tbl_orders:PK OrderId (bigint, not  | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl_hybrid | A1c-NODE-TEXT-TOUCH | tbl_shipments->tbl_orders | tbl_orders:FK CustomerId (int, not  | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_categories->tbl_categories | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_categories->tbl_categories | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_order_audit->tbl_orders | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_order_items->tbl_orders | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_order_items->tbl_orders | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_order_items->tbl_products | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_order_items->tbl_products | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_order_notes->tbl_orders | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_orders->tbl_customers | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_payments->tbl_orders | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A8-ORTHOGONALITY | tbl_product_price_history->tbl_products | none | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_customers->tbl_addresses | tbl_customers->tbl_addresses:N:1 | at-port | 10.62 | box=(830.2,677.6,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_order_audit->tbl_orders | tbl_order_audit->tbl_orders:N:1 | at-port | 7.5 | box=(811.5,355.0,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A1c-NODE-TEXT-TOUCH | tbl_order_audit->tbl_orders | tbl_orders:   OrderDate (datetime2, | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_order_items->tbl_products | tbl_order_items->tbl_products:N:1 | at-port | 7.5 | box=(1071.2,264.2,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_order_notes->tbl_orders | tbl_order_notes->tbl_orders:N:1 | at-port | 7.5 | box=(125.8,371.5,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A1c-NODE-TEXT-TOUCH | tbl_orders->tbl_customers | tbl_orders:   OrderStatusId (int, n | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_orders->tbl_customers | tbl_orders->tbl_customers:N:1 | at-port | 7.5 | box=(835.5,379.0,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_orders->tbl_order_status | tbl_orders->tbl_order_status:N:1 | at-port | 10.62 | box=(589.2,510.4,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_payments->tbl_orders | tbl_payments->tbl_orders:N:1 | at-port | 7.5 | box=(354.8,355.0,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_product_price_history->tbl_products | tbl_product_price_history->tbl_prod | at-port | 7.5 | box=(1287.8,363.2,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_products->tbl_categories | tbl_products->tbl_categories:N:1 | at-port | 10.62 | box=(1078.2,510.4,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A1a-LABEL-TOUCH-OWN | tbl_shipments->tbl_orders | tbl_shipments->tbl_orders:N:1 | at-port | 10.62 | box=(581.0,281.6,19.5,10.6) |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_order_items | tbl_order_items:PK OrderItemId (big | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_payments | tbl_payments:PK PaymentId (bigint,  | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_shipments | tbl_shipments:PK ShipmentId (bigint | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_shipments | tbl_shipments:   TrackingNumber (va | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_order_audit | tbl_order_audit:PK AuditId (bigint, | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_order_audit | tbl_order_audit:FK OrderId (bigint, | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_order_notes | tbl_order_notes:PK NoteId (bigint,  | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_order_notes | tbl_order_notes:FK OrderId (bigint, | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_order_notes | tbl_order_notes:   NoteText (nvarch | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_product_price_history | tbl_product_price_history:PK PriceH | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_product_price_history | tbl_product_price_history:   Histor | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_orders | tbl_orders:   OrderDate (datetime2, | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_orders | tbl_orders:   OrderStatusId (int, n | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_products | tbl_products:   Sku (varchar(40), n | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_products | tbl_products:   ProductName (nvarch | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_order_status | tbl_order_status:   Description (nv | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_categories | tbl_categories:FK ParentCategoryId  | mid-path | 0.0 |  |
| ref-04-erd-subject-area | msagl | A6-TEXT-OVERFLOW | tbl_addresses | tbl_addresses:   AddressLine1 (nvar | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A8-ORTHOGONALITY | sp_ValidateUserRole->t_Users | none | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A8-ORTHOGONALITY | vw_ActiveCustomerOrders->t_Orders | none | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A1c-NODE-TEXT-TOUCH | sp_CreateShipment->t_Orders | sp_CreateShipment:usp_CreateShipmen | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A1c-NODE-TEXT-TOUCH | sp_ProcessPayment->t_Orders | t_Orders:tbl_Orders | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A1c-NODE-TEXT-TOUCH | vw_ActiveCustomerOrders->t_Customers | vw_ActiveCustomerOrders:vw_ActiveCu | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A1c-NODE-TEXT-TOUCH | vw_DailyRevenueSummary->t_Payments | vw_DailyRevenueSummary:vw_DailyReve | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A1c-NODE-TEXT-TOUCH | vw_DailyRevenueSummary->t_Payments | vw_DailyRevenueSummary:vw_DailyReve | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A1c-NODE-TEXT-TOUCH | vw_DailyRevenueSummary->t_Payments | t_Payments:tbl_Payments | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A1c-NODE-TEXT-TOUCH | vw_DailyRevenueSummary->t_Payments | t_Payments:tbl_Payments | mid-path | 0.0 |  |
| ref-05-object-dependency | inhouse | A4-SHARED-TRACK | sp_GenerateInvoice->t_Invoices | vw_DailyRevenueSummary->t_Invoices | at-port | 0.0 | conn1_len=5,conn2_len=5 |
| ref-05-object-dependency | msagl_hybrid | A1c-NODE-TEXT-TOUCH | sp_ProcessPayment->t_Orders | t_Orders:tbl_Orders | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl_hybrid | A1c-NODE-TEXT-TOUCH | sp_UpdateProductStock->t_Inventory | t_Inventory:tbl_Inventory | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl_hybrid | A1c-NODE-TEXT-TOUCH | vw_DailyRevenueSummary->t_Payments | t_Payments:tbl_Payments | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl_hybrid | A4-SHARED-TRACK | sp_ArchiveOldOrders->t_Orders | vw_ActiveCustomerOrders->t_Orders | at-port | 0.0 | conn1_len=3,conn2_len=5 |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | sp_CreateShipment->t_Orders | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | sp_CreateShipment->t_Orders | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | sp_GenerateInvoice->sp_CalculateTax | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | sp_ProcessPayment->t_Orders | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | sp_ProcessPayment->t_Orders | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | sp_ProcessPayment->t_Payments | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | sp_UpdateProductStock->t_Inventory | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | sp_ValidateUserRole->t_Users | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | sp_ValidateUserRole->t_Users | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | t_OrderItems->t_Products | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | vw_ActiveCustomerOrders->t_Orders | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | vw_ActiveCustomerOrders->t_Orders | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | vw_DailyRevenueSummary->t_Invoices | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | vw_DailyRevenueSummary->t_Invoices | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | vw_DailyRevenueSummary->t_Payments | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | vw_LowStockProducts->t_Inventory | none | mid-path | 0.0 |  |
| ref-05-object-dependency | msagl | A8-ORTHOGONALITY | vw_LowStockProducts->t_Inventory | none | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_3->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_3->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_4->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_4->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_5->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_5->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_6->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_6->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_7->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_7->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_8->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A1c-NODE-TEXT-TOUCH | n_src_8->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | inhouse | A4-SHARED-TRACK | n_cyc_1->n_cyc_2 | n_cyc_3->n_cyc_1 | at-port | 0.0 | conn1_len=2,conn2_len=6 |
| ref-06-stress | inhouse | A4-SHARED-TRACK | n_cyc_2->n_cyc_3 | n_cyc_3->n_cyc_1 | at-port | 0.0 | conn1_len=2,conn2_len=6 |
| ref-06-stress | msagl_hybrid | A1c-NODE-TEXT-TOUCH | n_cyc_1->n_cyc_2 | n_cyc_1:CyclicStateFeedbackLoop | mid-path | 0.0 |  |
| ref-06-stress | msagl_hybrid | A1c-NODE-TEXT-TOUCH | n_mid_c->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | msagl_hybrid | A1c-NODE-TEXT-TOUCH | n_mid_c->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | msagl_hybrid | A1c-NODE-TEXT-TOUCH | n_src_5->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | msagl_hybrid | A1c-NODE-TEXT-TOUCH | n_src_5->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | msagl_hybrid | A1c-NODE-TEXT-TOUCH | n_src_6->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | msagl_hybrid | A1c-NODE-TEXT-TOUCH | n_src_6->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | msagl_hybrid | A1c-NODE-TEXT-TOUCH | n_src_7->n_hub_in | n_hub_in:CentralizedEventDistributi | mid-path | 0.0 |  |
| ref-06-stress | msagl_hybrid | A1c-NODE-TEXT-TOUCH | n_src_7->n_hub_in | n_hub_in:ReceivingUpstreamNotificat | mid-path | 0.0 |  |
| ref-06-stress | msagl_hybrid | A4-SHARED-TRACK | n_cyc_2->n_cyc_3 | n_cyc_3->n_cyc_1 | at-port | 0.0 | conn1_len=3,conn2_len=2 |
| ref-06-stress | msagl_hybrid | A4-SHARED-TRACK | n_hub_in->n_mid_a | n_mid_c->n_hub_in | at-port | 0.0 | conn1_len=4,conn2_len=3 |
| ref-06-stress | msagl_hybrid | A4-SHARED-TRACK | n_mid_a->n_mid_c | n_mid_c->n_hub_in | at-port | 0.0 | conn1_len=3,conn2_len=3 |
| ref-06-stress | msagl_hybrid | A4-SHARED-TRACK | n_src_1->n_hub_in | n_src_2->n_hub_in | at-port | 0.0 | conn1_len=5,conn2_len=5 |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_cyc_1->n_cyc_2 | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_cyc_2->n_cyc_3 | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_hub_in->n_mid_a | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_hub_out->n_dst_1 | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_hub_out->n_dst_2 | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_hub_out->n_dst_3 | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_hub_out->n_dst_4 | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_hub_out->n_dst_6 | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_hub_out->n_dst_7 | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_hub_out->n_dst_8 | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_mid_a->n_mid_b | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_mid_a->n_mid_b | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_mid_a->n_mid_c | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_1->n_hub_in | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_2->n_hub_in | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_3->n_hub_in | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_4->n_hub_in | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_6->n_hub_in | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_6->n_hub_in | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_7->n_hub_in | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_7->n_hub_in | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_8->n_hub_in | none | mid-path | 0.0 |  |
| ref-06-stress | msagl | A8-ORTHOGONALITY | n_src_8->n_hub_in | none | mid-path | 0.0 |  |