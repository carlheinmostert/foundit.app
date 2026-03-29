# FoundIt — ERD Sample (Mermaid)

This is a trial to see how Mermaid renders in GitHub. Below is a subset of the data model — just the core entities.

```mermaid
erDiagram
    accounts ||--o{ auth_providers : "has"
    accounts ||--o{ family_members : "has"
    accounts ||--o{ items : "owns"
    accounts ||--o{ categories : "creates"
    accounts ||--o{ orders : "places"
    accounts ||--o{ notifications : "receives"
    accounts ||--o{ tags : "holds"

    family_members ||--o{ items : "assigned"

    items ||--o{ item_photos : "has"
    items ||--o{ item_categories : "labelled"
    items ||--|| tags : "activated by"

    categories ||--o{ item_categories : "applied"

    tags ||--o{ scan_events : "scanned"

    orders ||--o{ order_items : "contains"

    order_items ||--o| print_orders : "fulfilled by"
    order_items ||--o| tag_orders : "fulfilled by"

    accounts {
        uuid id PK
        varchar email
        varchar password_hash
        varchar display_name
        enum status
        timestamp created_at
    }

    auth_providers {
        uuid id PK
        uuid account_id FK
        varchar provider
        varchar provider_account_id
    }

    family_members {
        uuid id PK
        uuid account_id FK
        varchar name
        varchar display_name
    }

    items {
        uuid id PK
        uuid account_id FK
        uuid family_member_id FK
        varchar name
        text description
        enum status
        boolean is_pinned
        decimal reward_amount
        timestamp locked_at
    }

    item_photos {
        uuid id PK
        uuid item_id FK
        varchar url
        varchar thumbnail_url
        integer sort_order
    }

    categories {
        uuid id PK
        uuid account_id FK
        varchar name
    }

    item_categories {
        uuid item_id FK
        uuid category_id FK
    }

    tags {
        uuid id PK
        varchar opaque_id
        uuid item_id FK
        uuid account_id FK
        enum status
        varchar qr_code_url
    }

    scan_events {
        uuid id PK
        uuid tag_id FK
        enum type
        inet ip_address
        varchar geo_city
        text location_text
        varchar finder_name
        varchar finder_contact
    }

    orders {
        uuid id PK
        uuid account_id FK
        enum status
        decimal total_amount
        varchar currency
        varchar payment_reference
    }

    order_items {
        uuid id PK
        uuid order_id FK
        enum type
        uuid item_id FK
        uuid tag_id FK
        varchar print_format
        decimal unit_price
        boolean is_reprint
    }

    print_orders {
        uuid id PK
        uuid order_item_id FK
        uuid tag_id FK
        varchar format
        enum status
        varchar tracking_number
    }

    tag_orders {
        uuid id PK
        uuid order_item_id FK
        uuid tag_id FK
        enum status
        timestamp qr_code_generated_at
    }

    notifications {
        uuid id PK
        uuid account_id FK
        varchar type
        varchar title
        text body
        jsonb data
        boolean is_read
    }

    price_catalogue {
        uuid id PK
        enum type
        varchar name
        decimal price
        varchar currency
        integer bundle_size
        boolean is_active
    }
```
