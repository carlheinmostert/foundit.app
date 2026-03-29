# FoundIt — Class Diagram (Mermaid)

> Trial: UML class diagram representing the domain model as it would appear in C# code. The database schema is implied by the class structure, properties, and relationships.

```mermaid
classDiagram
    direction TB

    class Account {
        +Guid Id
        +string Email
        +string? PasswordHash
        +string DisplayName
        +AccountStatus Status
        +DateTime TermsAcceptedAt
        +DateTime PrivacyAcceptedAt
        +JsonDocument? NotificationPrefs
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +DateTime? DeletedAt
        +List~AuthProvider~ AuthProviders
        +List~FamilyMember~ FamilyMembers
        +List~Item~ Items
        +List~Category~ Categories
        +List~Order~ Orders
        +List~Tag~ Tags
        +List~Notification~ Notifications
    }

    class AuthProvider {
        +Guid Id
        +Guid AccountId
        +string Provider
        +string ProviderAccountId
        +DateTime CreatedAt
        +Account Account
    }

    class FamilyMember {
        +Guid Id
        +Guid AccountId
        +string Name
        +string DisplayName
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +Account Account
        +List~Item~ Items
    }

    class Item {
        +Guid Id
        +Guid AccountId
        +Guid? FamilyMemberId
        +string Name
        +string? Description
        +ItemStatus Status
        +bool IsPinned
        +decimal? RewardAmount
        +string? RewardCurrency
        +DateTime? LostAt
        +DateTime? FoundAt
        +DateTime? LockedAt
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +Account Account
        +FamilyMember? FamilyMember
        +Tag? Tag
        +List~ItemPhoto~ Photos
        +List~Category~ Categories
        +List~OrderItem~ OrderItems
    }

    class ItemPhoto {
        +Guid Id
        +Guid ItemId
        +string Url
        +string ThumbnailUrl
        +int SortOrder
        +DateTime CreatedAt
        +Item Item
    }

    class Category {
        +Guid Id
        +Guid AccountId
        +string Name
        +DateTime CreatedAt
        +Account Account
        +List~Item~ Items
    }

    class Tag {
        +Guid Id
        +string OpaqueId
        +Guid ItemId
        +Guid AccountId
        +TagStatus Status
        +string? QrCodeUrl
        +DateTime? TransferredAt
        +DateTime CreatedAt
        +Item Item
        +Account Account
        +List~ScanEvent~ ScanEvents
        +List~OrderItem~ OrderItems
        +List~PrintOrder~ PrintOrders
        +List~TagOrder~ TagOrders
    }

    class ScanEvent {
        +Guid Id
        +Guid TagId
        +ScanEventType Type
        +string? IpAddress
        +decimal? GeoLatitude
        +decimal? GeoLongitude
        +string? GeoCity
        +string? GeoCountry
        +string? LocationText
        +string? FinderName
        +string? FinderContact
        +string? FinderPhotoUrl
        +string? Message
        +DateTime CreatedAt
        +Tag Tag
    }

    class Order {
        +Guid Id
        +Guid AccountId
        +OrderStatus Status
        +decimal TotalAmount
        +string Currency
        +string? PaymentProvider
        +string? PaymentReference
        +DateTime CreatedAt
        +DateTime? PaidAt
        +Account Account
        +List~OrderItem~ OrderItems
    }

    class OrderItem {
        +Guid Id
        +Guid OrderId
        +OrderItemType Type
        +Guid? ItemId
        +Guid? TagId
        +string? PrintFormat
        +int Quantity
        +decimal UnitPrice
        +bool IsReprint
        +DateTime CreatedAt
        +Order Order
        +Item? Item
        +Tag? Tag
        +PrintOrder? PrintOrder
        +TagOrder? TagOrder
    }

    class PrintOrder {
        +Guid Id
        +Guid OrderItemId
        +Guid TagId
        +string Format
        +PrintOrderStatus Status
        +string? TrackingNumber
        +DateTime? DispatchedAt
        +DateTime? DeliveredAt
        +DateTime CreatedAt
        +OrderItem OrderItem
        +Tag Tag
    }

    class TagOrder {
        +Guid Id
        +Guid OrderItemId
        +Guid TagId
        +TagOrderStatus Status
        +DateTime? QrCodeGeneratedAt
        +DateTime CreatedAt
        +OrderItem OrderItem
        +Tag Tag
    }

    class Notification {
        +Guid Id
        +Guid AccountId
        +string Type
        +string Title
        +string Body
        +JsonDocument? Data
        +bool IsRead
        +DateTime CreatedAt
        +Account Account
    }

    class PriceCatalogue {
        +Guid Id
        +PriceCatalogueType Type
        +string Name
        +string? Description
        +decimal Price
        +string Currency
        +int? BundleSize
        +string? PrintFormat
        +bool IsActive
        +int SortOrder
        +DateTime CreatedAt
        +DateTime UpdatedAt
    }

    class AccountStatus {
        <<enumeration>>
        Active
        Deleted
    }

    class ItemStatus {
        <<enumeration>>
        Draft
        Active
        Lost
        Found
    }

    class TagStatus {
        <<enumeration>>
        Active
        Deactivated
    }

    class ScanEventType {
        <<enumeration>>
        Scan
        Report
    }

    class OrderStatus {
        <<enumeration>>
        Pending
        Paid
        Failed
        Refunded
    }

    class OrderItemType {
        <<enumeration>>
        Tag
        Print
    }

    class PrintOrderStatus {
        <<enumeration>>
        Queued
        Printing
        Shipped
        Delivered
    }

    class TagOrderStatus {
        <<enumeration>>
        Completed
        Failed
    }

    class PriceCatalogueType {
        <<enumeration>>
        Tag
        Print
        Bundle
        Reprint
    }

    Account "1" --> "*" AuthProvider : has
    Account "1" --> "*" FamilyMember : has
    Account "1" --> "*" Item : owns
    Account "1" --> "*" Category : creates
    Account "1" --> "*" Order : places
    Account "1" --> "*" Tag : holds
    Account "1" --> "*" Notification : receives

    FamilyMember "1" --> "*" Item : assigned to

    Item "1" --> "*" ItemPhoto : has
    Item "1" --> "0..1" Tag : activated by
    Item "*" --> "*" Category : labelled with

    Tag "1" --> "*" ScanEvent : scanned
    Tag "1" --> "*" PrintOrder : printed as
    Tag "1" --> "*" TagOrder : created via

    Order "1" --> "*" OrderItem : contains

    OrderItem "1" --> "0..1" PrintOrder : fulfilled by
    OrderItem "1" --> "0..1" TagOrder : fulfilled by
    OrderItem "*" --> "0..1" Item : purchases
    OrderItem "*" --> "0..1" Tag : references
```
