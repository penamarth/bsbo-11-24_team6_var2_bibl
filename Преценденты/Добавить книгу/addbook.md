![bookadd](../../images/bookadd.png)



```plantuml
@startuml
 title Добавление книги в фонд (монолитная версия)
 actor "Administrator" as Admin
 participant "Program" as Program
 participant "LibraryManager" as Manager
 participant "BookCatalog" as Catalog
 participant "JsonLibraryRepository" as Repository

 Admin -> Program : selectAddBook()
 Program -> Program : readBookFields()
 Program -> Manager : AddBook(book)
 Manager -> Catalog : AddBook(book)
 Catalog -> Catalog : validateRequiredFields()
 Catalog -> Catalog : checkUniqueBookId()
 Catalog --> Manager : bookAdded
 Manager -> Repository : Save(state)
 Repository -> Repository : writeJsonAtomically()
 Repository --> Manager : saved
 Manager --> Program : success
 Program --> Admin : showBookAdded()

 opt add physical copies
   loop each copy
     Admin -> Program : enterInventoryAndLocation()
     Program -> Manager : AddCopy(bookId, inventory, location)
     Manager -> Catalog : AddCopy(...)
     Catalog -> Catalog : checkBookAndUniqueInventory()
     Catalog --> Manager : copyAdded
     Manager -> Repository : Save(state)
     Repository --> Manager : saved
   end
 end
@enduml


```
