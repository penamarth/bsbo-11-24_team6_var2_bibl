![class](images/class.png)

```plantuml
@startuml
skinparam classAttributeIconSize 0
skinparam packageStyle rectangle
skinparam shadowing false
hide empty members

package "Управление библиотечным каталогом" {
  class Book {
    +BookId: string
    +Title: string
    +Author: string
    +Year: int
    +Description: string
  }

  class BookCatalog {
    -state: LibraryState
    +SearchBooks(title, author): IEnumerable<Book>
    +FindBook(bookId): Book?
    +AddBook(book): void
    +AddCopy(bookId, inventoryNumber, location): void
    +FindCopy(inventoryNumber): Dictionary<string,string>?
    +WriteOffCopy(inventoryNumber): void
    +CopiesForBook(bookId): IEnumerable<KeyValuePair<string, Dictionary<string,string>>>
  }

  note right of BookCatalog
    Данные физических экземпляров
    хранятся в словаре по инвентарному
    номеру. Отдельного класса BookCopy нет.
    Поля записи: bookId, status, location,
    currentReaderId, dueDate, reservedUntil.
  end note
}

package "Реестр читателей" {
  class Mychennik {
    +Id: string
    +FullName: string
    +Phone: string
    +Email: string
    +Status: string
  }

  class ReaderRegistry {
    +Find(readerId): Mychennik?
    +Register(name, phone, email): Mychennik
  }
}

package "Обслуживание читателей" {
  class Reservation {
    +ReservationId: string
    +ReaderId: string
    +BookId: string
    +InventoryNumber: string
    +CreatedAt: DateTime
    +ReadyUntil: DateTime?
    +Status: string
  }

  class Loan {
    +LoanId: string
    +ReaderId: string
    +InventoryNumber: string
    +BookId: string
    +IssuedAt: DateTime
    +DueAt: DateTime
    +ReturnedAt: DateTime?
  }

  class CirculationManager {
    +Reserve(readerId, bookId): Reservation
    +Issue(readerId, inventoryNumber, days): Loan
    +Return(inventoryNumber): Loan
    +CancelReservation(reservationId): void
    +ExpireReservations(): void
    +AssignWaitingReservations(bookId): void
  }

  class ConsoleNotificationAdapter {
    +Send(readerId, message): void
  }
}

package "Координация приложения" {
  class LibraryManager {
    -catalog: BookCatalog
    -readers: ReaderRegistry
    -circulation: CirculationManager
    -repository: JsonLibraryRepository
    +SearchBooks(title, author): IEnumerable<Book>
    +RegisterReader(name, phone, email): Mychennik
    +AddBook(book): void
    +AddCopy(bookId, inventoryNumber, location): void
    +ReserveBook(readerId, bookId): Reservation
    +IssueBook(readerId, inventoryNumber, days): Loan
    +ReturnBook(inventoryNumber): Loan
    +WriteOffCopy(inventoryNumber): void
    +CancelReservation(reservationId): void
  }
}

package "Сохранение состояния" {
  class LibraryState {
    +Books: List<Book>
    +Readers: List<Mychennik>
    +Copies: Dictionary<string, Dictionary<string,string>>
    +Loans: List<Loan>
    +Reservations: List<Reservation>
  }

  class JsonLibraryRepository {
    +Load(): LibraryState
    +Save(state): void
  }
}

BookCatalog --> LibraryState
ReaderRegistry --> LibraryState
CirculationManager --> LibraryState
BookCatalog ..> Book
ReaderRegistry ..> Mychennik
CirculationManager ..> Loan
CirculationManager ..> Reservation
CirculationManager ..> ConsoleNotificationAdapter
LibraryManager --> BookCatalog
LibraryManager --> ReaderRegistry
LibraryManager --> CirculationManager
LibraryManager --> JsonLibraryRepository
JsonLibraryRepository ..> LibraryState
LibraryState o-- "0..*" Book
LibraryState o-- "0..*" Mychennik
LibraryState o-- "0..*" Loan
LibraryState o-- "0..*" Reservation
Loan ..> Mychennik : ReaderId
Loan ..> Book : BookId
Reservation ..> Mychennik : ReaderId
Reservation ..> Book : BookId
@enduml

```