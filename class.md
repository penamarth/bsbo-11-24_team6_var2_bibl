![class](images/class.png)

```@startuml
skinparam classAttributeIconSize 0
skinparam packageStyle rectangle
skinparam shadowing false
skinparam linetype ortho
skinparam nodesep 45
skinparam ranksep 45
hide empty members

title ABC Library System — архитектура и агрегаты

' =====================================
' 1. CATALOG CONTEXT
' =====================================

package "1. Catalog Context" {

    class Book <<Aggregate Root>> {
        +BookId: String
        +Title: String
        +Author: String
        +AddCopy()
        +WriteOffCopy()
    }

    class BookCopy <<Entity>> {
        +InventoryNumber: String
        +Status: CopyStatus
        +IsAvailable()
    }

    class Cabinet <<Entity>>
    class Shelf <<Entity>>
    class Slot <<Entity>>

    Book *-- "1..*" BookCopy : содержит

    Cabinet *-- Shelf
    Shelf *-- Slot
    Slot --> BookCopy : размещает

    note bottom of Book
      Агрегат книги:
      Book — корень агрегата
      BookCopy — физический экземпляр
    end note
}

' =====================================
' 2. READER CONTEXT
' =====================================

package "2. Reader Context" {

    class Mychennik <<Aggregate Root>> {
        +Id: String
        +FullName: String
        +Email: String
        +Status: MychennikStatus
        +Register()
        +Block()
    }

    note bottom of Mychennik
      Агрегат читателя:
      Mychennik — корень агрегата
    end note
}

' =====================================
' 3. CIRCULATION CONTEXT
' =====================================

package "3. Circulation Context" {

    class Loan <<Aggregate Root>> {
        +Id: String
        +DueDate: Date
        +ReturnDate: Date
        +Issue()
        +Return()
        +IsOverdue()
    }

    class Reservation <<Aggregate Root>> {
        +Id: String
        +Status: ReservationStatus
        +CreatedAt: Date
        +ExpiresAt: Date
        +Cancel()
        +Complete()
    }

    ' Паттерн State

    interface IReservationState <<State>> {
        +Handle()
    }

    class WaitingState
    class ReadyForPickupState
    class CompletedState
    class CancelledState
    class ExpiredState

    Reservation --> IReservationState : текущее состояние

    IReservationState <|.. WaitingState
    IReservationState <|.. ReadyForPickupState
    IReservationState <|.. CompletedState
    IReservationState <|.. CancelledState
    IReservationState <|.. ExpiredState

    note bottom of Reservation
      Агрегат бронирования:
      Reservation — корень агрегата
      IReservationState управляет
      переходами между состояниями
    end note
}

' =====================================
' 4. NOTIFICATION CONTEXT
' =====================================

package "4. Notification Context" {

    interface INotificationAdapter <<Target>> {
        +Send(message)
    }

    class ConsoleNotificationAdapter <<Adapter>> {
        +Send(message)
    }

    class EmailNotificationAdapter <<Adapter>> {
        +Send(message)
    }

    INotificationAdapter <|.. ConsoleNotificationAdapter
    INotificationAdapter <|.. EmailNotificationAdapter
}

' =====================================
' 5. APPLICATION
' =====================================

package "Application Layer" {

    class LibrarySystem <<Facade>> {
        +AddBook()
        +AddCopy()
        +RegisterMychennik()
        +SearchBooks()
        +IssueBook()
        +ReturnBook()
        +ReserveBook()
        +WriteOffCopy()
    }

    ' Паттерн Factory Method

    abstract class BookFactory <<Creator>> {
        +CreateBook(): Book
    }

    class StandardBookFactory <<Concrete Creator>> {
        +CreateBook(): Book
    }

    BookFactory <|-- StandardBookFactory
    BookFactory ..> Book : создаёт
}

' =====================================
' RELATIONSHIPS BETWEEN CONTEXTS
' =====================================

LibrarySystem --> BookFactory
LibrarySystem --> Book
LibrarySystem --> Mychennik
LibrarySystem --> Loan
LibrarySystem --> Reservation
LibrarySystem --> INotificationAdapter

Loan ..> Mychennik : MychennikId
Loan ..> BookCopy : InventoryNumber

Reservation ..> Mychennik : MychennikId
Reservation ..> Book : BookId
@enduml
```