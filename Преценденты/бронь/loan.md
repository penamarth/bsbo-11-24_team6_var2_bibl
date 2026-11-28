![loan](../../images/loan.png)

```plantuml
@startuml
 title Бронирование книги (монолитная версия)
 actor "Reader" as Reader
 participant "Program" as Program
 participant "LibraryManager" as Manager
 participant "ReaderRegistry" as Readers
 participant "BookCatalog" as Catalog
 participant "CirculationManager" as Circulation
 participant "JsonLibraryRepository" as Repository
 participant "ConsoleNotificationAdapter" as Notification

 Reader -> Program : selectReserveBook()
 Program --> Reader : requestReaderAndBookId()
 Reader -> Program : submitReservation(readerId, bookId)
 Program -> Manager : ReserveBook(readerId, bookId)
 Manager -> Circulation : Reserve(readerId, bookId)
 Circulation -> Readers : Find(readerId)
 Readers --> Circulation : reader
 Circulation -> Catalog : FindBook(bookId)
 Catalog --> Circulation : book
 Circulation -> Catalog : CopiesForBook(bookId)
 Catalog --> Circulation : copyStatuses
 Circulation -> Circulation : checkDuplicateReservation()
 Circulation -> Circulation : AssignWaitingReservations(bookId)
 Circulation -> Catalog : CopiesForBook(bookId)
 Catalog --> Circulation : updatedCopyStatuses
 alt available copy exists
   Circulation -> Circulation : updateCopyFields(status, readerId, reservedUntil)
   Circulation -> Notification : Send(readerId, readyNotice)
 else no available copy
   Circulation -> Circulation : createWaitingReservation()
 end
 Circulation --> Manager : reservation
 Manager -> Repository : Save(state)
 Repository --> Manager : saved
 Manager --> Program : reservation
 Program --> Reader : showReservationStatus()
@enduml

```